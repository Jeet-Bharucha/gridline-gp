-- Gridline GP core schema: player profiles, clans and best lap times.
-- Every table has Row Level Security: anyone may read, players may only change their own rows.

create table public.clans (
  id uuid primary key default gen_random_uuid(),
  name text not null check (char_length(name) between 3 and 24),
  tag text not null check (tag ~ '^[A-Z0-9]{2,4}$'),
  owner uuid not null references auth.users (id) on delete cascade,
  created_at timestamptz not null default now()
);
create unique index clans_name_key on public.clans (lower(name));
create unique index clans_tag_key on public.clans (tag);

create table public.profiles (
  id uuid primary key references auth.users (id) on delete cascade,
  username text not null check (username ~ '^[A-Za-z0-9_]{3,20}$'),
  clan_id uuid references public.clans (id) on delete set null,
  created_at timestamptz not null default now()
);
create unique index profiles_username_key on public.profiles (lower(username));
create index profiles_clan_idx on public.profiles (clan_id);

create table public.lap_times (
  user_id uuid not null references public.profiles (id) on delete cascade,
  track text not null check (char_length(track) between 2 and 12),
  ms integer not null check (ms between 20000 and 900000),
  updated_at timestamptz not null default now(),
  primary key (user_id, track)
);
create index lap_times_track_ms_idx on public.lap_times (track, ms);

alter table public.clans enable row level security;
alter table public.profiles enable row level security;
alter table public.lap_times enable row level security;

create policy "clans are public" on public.clans for select using (true);
create policy "signed-in players create clans they own" on public.clans for insert to authenticated with check ((select auth.uid()) = owner);
create policy "owners edit their clan" on public.clans for update to authenticated using ((select auth.uid()) = owner) with check ((select auth.uid()) = owner);
create policy "owners delete their clan" on public.clans for delete to authenticated using ((select auth.uid()) = owner);

create policy "profiles are public" on public.profiles for select using (true);
create policy "players create their profile" on public.profiles for insert to authenticated with check ((select auth.uid()) = id);
create policy "players edit their profile" on public.profiles for update to authenticated using ((select auth.uid()) = id) with check ((select auth.uid()) = id);

create policy "lap times are public" on public.lap_times for select using (true);
create policy "players add their lap times" on public.lap_times for insert to authenticated with check ((select auth.uid()) = user_id);
create policy "players improve their lap times" on public.lap_times for update to authenticated using ((select auth.uid()) = user_id) with check ((select auth.uid()) = user_id);

-- Only accept a lap time that beats the stored one.
create function public.keep_best_lap() returns trigger language plpgsql set search_path = '' as $$
begin
  if new.ms >= old.ms then return old; end if;
  new.updated_at := now();
  return new;
end $$;
create trigger lap_times_keep_best before update on public.lap_times for each row execute function public.keep_best_lap();
