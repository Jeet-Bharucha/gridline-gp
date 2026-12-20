// Gridline GP online layer: accounts, clans, leaderboards and live races over Supabase.
{
const G = window.__gp, CFG = window.GP_CONFIG || {};
if (!G || !window.supabase || !CFG.supabaseUrl || !CFG.supabaseKey) {
  console.warn('Online features off: Supabase library or config missing.');
} else {
const esc = G.esc, fmt = G.fmt, TRACKS = G.TRACKS;
const sb = window.supabase.createClient(CFG.supabaseUrl, CFG.supabaseKey, { realtime: { params: { eventsPerSecond: 20 } } });
const trackName = id => (TRACKS.find(t => t.id === id) || { name: id }).name;
let user = null, profile = null, lastErr = '';

/* ---------- account ---------- */
async function loadProfile() {
  profile = null;
  if (!user) return;
  const { data, error } = await sb.from('profiles').select('id,username,clan_id,clans(id,name,tag,owner)').eq('id', user.id).maybeSingle();
  if (error) { lastErr = error.message; return; }
  profile = data;
}
sb.auth.onAuthStateChange((_e, session) => {
  const was = user && user.id;
  user = session ? session.user : null;
  if ((user && user.id) !== was) loadProfile().then(() => { if (G.screen === 'menu') G.menu(); if (G.screen.startsWith('online')) A.online(); });
});
const who = () => profile ? profile.username + (profile.clans ? ' [' + profile.clans.tag + ']' : '') : '';

window.GPNet = {
  status: () => profile ? 'Signed in as ' + who() : user ? 'Pick a username' : 'Log in to race people, join clans and set records',
  async submitLap(track, sec) {
    if (!profile) return;
    const ms = Math.round(sec * 1000);
    const { error } = await sb.from('lap_times').upsert({ user_id: user.id, track: track+"-v2", ms }, { onConflict: 'user_id,track' });
    if (error) console.warn('lap upload failed', error.message);
  },
  leaveRace() { if (room) room.racing = false; }
};

/* ---------- screens ---------- */
const panel = (title, sub, body, back) => '<div class="panel" style="max-width:820px"><div class="top"><div><h2>' + title + '</h2>' + (sub ? '<p class="sub">' + sub + '</p>' : '') + '</div><button class="back" data-act="' + (back || 'online') + '">Back</button></div>' + body + '</div>';
const field = (id, label, type, extra) => '<label class="f">' + label + '<input type="' + (type || 'text') + '" id="' + id + '" ' + (extra || '') + '></label>';
const note = t => '<p class="note" id="oMsg" role="status">' + esc(t || '') + '</p>';
const say = t => { const n = document.getElementById('oMsg'); if (n) n.textContent = t; };
const val = id => (document.getElementById(id) || {}).value || '';

const A = {
  async online() {
    if (!user) {
      G.show(panel('Online', 'Log in or create an account to race other players, join a clan and post lap records.',
        '<form id="oAuth" class="opts">' + field('oEmail', 'Email', 'email', 'autocomplete="email" required') + field('oPass', 'Password (8+ characters)', 'password', 'autocomplete="current-password" minlength="8" required') + '</form>' +
        '<div class="row"><button class="go" data-act="oSignIn">Log in</button><button class="sec" data-act="oSignUp">Create account</button></div>' + note(lastErr), 'menu'), 'online');
      lastErr = '';
      document.getElementById('oAuth').addEventListener('submit', e => { e.preventDefault(); A.oSignIn(); });
      return;
    }
    if (!profile) {
      await loadProfile();
      if (!profile) {
        G.show(panel('Pick a username', 'This is the name other players see. Letters, numbers and _ only.', '<div class="opts">' + field('oUser', 'Username', 'text', 'maxlength="20" autocomplete="nickname"') + '</div><div class="row"><button class="go" data-act="oSaveUser">Save</button><button class="sec" data-act="oSignOut">Log out</button></div>' + note(lastErr), 'menu'), 'online');
        lastErr = ''; return;
      }
    }
    G.show(panel('Online', 'Signed in as ' + esc(who()) + '.',
      '<nav class="mbtns">' +
      '<button data-act="oRace"><span>Race online</span><small>Create a room or join friends with a code</small></button>' +
      '<button data-act="oClans"><span>Clans</span><small>' + (profile.clans ? esc(profile.clans.name) + ' [' + esc(profile.clans.tag) + ']' : 'Create or join a clan') + '</small></button>' +
      '<button data-act="oBoards"><span>Leaderboards</span><small>Best time-trial laps on every circuit</small></button>' +
      '</nav><div class="row"><button class="sec" data-act="oSignOut">Log out</button></div>', 'menu'), 'online');
  },
  async oSignIn() {
    say('Logging in…');
    const { error } = await sb.auth.signInWithPassword({ email: val('oEmail').trim(), password: val('oPass') });
    if (error) say(error.message);
  },
  async oSignUp() {
    const email = val('oEmail').trim(), password = val('oPass');
    if (password.length < 8) return say('Use a password of at least 8 characters.');
    say('Creating your account…');
    const { data, error } = await sb.auth.signUp({ email, password, options: { emailRedirectTo: location.origin + location.pathname } });
    if (error) return say(error.message);
    if (!data.session) say('Check your email and open the confirmation link, then log in here.');
  },
  async oSignOut() { await sb.auth.signOut(); profile = null; user = null; A.online(); },
  async oSaveUser() {
    const name = val('oUser').trim();
    if (!/^[A-Za-z0-9_]{3,20}$/.test(name)) return say('Use 3 to 20 letters, numbers or _.');
    const { error } = await sb.from('profiles').insert({ id: user.id, username: name });
    if (error) return say(error.code === '23505' ? 'That username is taken.' : error.message);
    await loadProfile(); A.online();
  },

  /* ----- clans ----- */
  async oClans() {
    G.show(panel('Clans', 'Loading…', '', 'online'), 'online-clans');
    await loadProfile();
    if (profile.clans) {
      const c = profile.clans;
      const { data: mem } = await sb.from('profiles').select('id,username').eq('clan_id', c.id).order('username');
      const ids = (mem || []).map(m => m.id);
      const { data: laps } = ids.length ? await sb.from('lap_times').select('user_id,track,ms').in('user_id', ids) : { data: [] };
      const recs = {}; (laps || []).forEach(l => { if(!l.track.endsWith("-v2"))return; l.track=l.track.slice(0,-3); if (!recs[l.track] || l.ms < recs[l.track].ms) recs[l.track] = l; });
      const nameOf = id => ((mem || []).find(m => m.id === id) || {}).username || '?';
      G.show(panel(esc(c.name) + ' [' + esc(c.tag) + ']', (mem || []).length + ' member' + ((mem || []).length === 1 ? '' : 's') + (c.owner === user.id ? ' · you lead this clan' : ''),
        '<div class="cols"><div><h3>Members</h3><table><tbody>' + (mem || []).map(m => '<tr class="' + (m.id === user.id ? 'me' : '') + '"><td>' + esc(m.username) + (m.id === c.owner ? ' (leader)' : '') + '</td></tr>').join('') + '</tbody></table></div>' +
        '<div><h3>Clan records</h3><table><tbody>' + (Object.keys(recs).length ? Object.values(recs).map(r => '<tr><td>' + esc(trackName(r.track)) + '</td><td>' + esc(nameOf(r.user_id)) + '</td><td class="n">' + fmt(r.ms / 1000) + '</td></tr>').join('') : '<tr><td>No laps yet. Set some in time trial.</td></tr>') + '</tbody></table></div></div>' +
        '<div class="row"><button class="sec" data-act="oLeaveClan">' + (c.owner === user.id ? 'Disband clan' : 'Leave clan') + '</button></div>' + note(''), 'online'), 'online-clans');
      return;
    }
    const { data: list, error } = await sb.from('clans').select('id,name,tag,profiles(count)').order('created_at', { ascending: false }).limit(40);
    G.show(panel('Clans', 'Join a clan or start your own. Clan tags show next to your name.',
      '<h3>Start a clan</h3><div class="opts">' + field('oCName', 'Clan name', 'text', 'maxlength="24"') + field('oCTag', 'Tag (2 to 4 letters or numbers)', 'text', 'maxlength="4" style="text-transform:uppercase"') + '</div><div class="row"><button class="go" data-act="oMakeClan">Create clan</button></div>' + note(error ? error.message : '') +
      '<h3>Open clans</h3><div class="scroll"><table><thead><tr><th>Tag</th><th>Name</th><th class="n">Members</th><th></th></tr></thead><tbody>' +
      ((list || []).map(c => '<tr><td>' + esc(c.tag) + '</td><td>' + esc(c.name) + '</td><td class="n">' + ((c.profiles && c.profiles[0] && c.profiles[0].count) || 0) + '</td><td class="n"><button class="sec" style="min-height:40px;padding:6px 14px" data-act="oJoinClan" data-arg="' + esc(c.id) + '">Join</button></td></tr>').join('') || '<tr><td colspan="4">No clans yet. Be the first.</td></tr>') +
      '</tbody></table></div>', 'online'), 'online-clans');
  },
  async oMakeClan() {
    const name = val('oCName').trim(), tag = val('oCTag').trim().toUpperCase();
    if (name.length < 3) return say('Give the clan a name of at least 3 characters.');
    if (!/^[A-Z0-9]{2,4}$/.test(tag)) return say('Tags are 2 to 4 letters or numbers.');
    const { data, error } = await sb.from('clans').insert({ name, tag, owner: user.id }).select('id').single();
    if (error) return say(error.code === '23505' ? 'That clan name or tag is taken.' : error.message);
    await sb.from('profiles').update({ clan_id: data.id }).eq('id', user.id);
    A.oClans();
  },
  async oJoinClan(id) {
    const { error } = await sb.from('profiles').update({ clan_id: id }).eq('id', user.id);
    if (error) return say(error.message);
    A.oClans();
  },
  async oLeaveClan() {
    const c = profile.clans;
    if (c.owner === user.id) { const { error } = await sb.from('clans').delete().eq('id', c.id); if (error) return say(error.message); }
    else await sb.from('profiles').update({ clan_id: null }).eq('id', user.id);
    A.oClans();
  },

  /* ----- leaderboards ----- */
  async oBoards(track) {
    track = track || G.S.set.ttTrack || TRACKS[0].id;
    G.show(panel('Leaderboards', 'Best time-trial laps. Your laps upload when you set a personal best while logged in.', G.trackCards(track, 'oBoards') + '<div id="oBoard" style="margin-top:14px"><p class="sub">Loading…</p></div>', 'online'), 'online-boards');
    const { data, error } = await sb.from('lap_times').select('ms,user_id,profiles(username,clans(tag))').eq('track', track+'-v2').order('ms').limit(25);
    const box = document.getElementById('oBoard'); if (!box) return;
    if (error) { box.innerHTML = '<p class="sub">' + esc(error.message) + '</p>'; return; }
    box.innerHTML = '<h3>' + esc(trackName(track)) + '</h3><div class="scroll"><table><thead><tr><th>Pos</th><th>Driver</th><th>Clan</th><th class="n">Lap</th></tr></thead><tbody>' +
      ((data || []).map((r, k) => '<tr class="' + (user && r.user_id === user.id ? 'me' : '') + '"><td>' + (k + 1) + '</td><td>' + esc(r.profiles ? r.profiles.username : '?') + '</td><td>' + esc(r.profiles && r.profiles.clans ? r.profiles.clans.tag : '') + '</td><td class="n">' + fmt(r.ms / 1000) + '</td></tr>').join('') || '<tr><td colspan="4">No laps on this circuit yet.</td></tr>') + '</tbody></table></div>';
  },

  /* ----- live races ----- */
  oRace() {
    G.show(panel('Race online', 'Start a room and share its code, or type a friend\'s code. Rooms hold up to 8 players.',
      '<div class="cols"><div><h3>New room</h3><div class="row" style="margin-top:0"><button class="go" data-act="oHost">Create room</button></div></div>' +
      '<div><h3>Join a room</h3><div class="opts">' + field('oCode', 'Room code', 'text', 'maxlength="5" autocomplete="off" style="text-transform:uppercase"') + '</div><div class="row"><button class="sec" data-act="oJoin">Join</button></div></div></div>' +
      '<h3>Open rooms</h3><div id="oRooms"><p class="sub">Looking for rooms…</p></div>' + note(''), 'online'), 'online-race');
    watchLobby();
  },
  oHost() { const c = Array.from({ length: 5 }, () => 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789'[Math.floor(Math.random() * 32)]).join(''); joinRoom(c); },
  oJoin(code) { code = (code || val('oCode')).trim().toUpperCase(); if (!/^[A-Z0-9]{5}$/.test(code)) return say('Room codes are 5 letters or numbers.'); joinRoom(code); },
  oLeaveRoom() { leaveRoom(); A.oRace(); },
  oRoomTrack(id) { if (!room || !room.host) return; room.track = id; pushRoomCfg(); renderRoom(); },
  oStart() { startRoomRace(); },
  onlineLobby() { G.endRace(); if (room) { room.racing = false; renderRoom(); } else A.oRace(); }
};
Object.assign(G.ACT, A);

/* ---------- lobby list (rooms announce themselves here) ---------- */
let lobby = null;
function watchLobby() {
  if (lobby) { renderRooms(); return; }
  lobby = sb.channel('gp-v2-lobby', { config: { presence: { key: user.id } } });
  lobby.on('presence', { event: 'sync' }, renderRooms).subscribe(st => { if (st === 'SUBSCRIBED') announce(); });
}
function renderRooms() {
  const box = document.getElementById('oRooms'); if (!box || !lobby) return;
  const rooms = Object.values(lobby.presenceState()).flat().filter(r => r.code && !r.racing);
  box.innerHTML = rooms.length ? '<table><tbody>' + rooms.map(r => '<tr><td>' + esc(r.code) + '</td><td>' + esc(trackName(r.track)) + '</td><td>' + esc(r.host) + '</td><td class="n">' + (+r.n || 1) + '/8</td><td class="n"><button class="sec" style="min-height:40px;padding:6px 14px" data-act="oJoin" data-arg="' + esc(r.code) + '">Join</button></td></tr>').join('') + '</tbody></table>' : '<p class="sub">No open rooms right now. Create one and share the code.</p>';
}
function announce() {
  if (!lobby) return;
  if (room && room.host) lobby.track({ code: room.code, track: room.track, laps: room.laps, host: profile.username, n: room.players.length, racing: room.racing });
  else lobby.untrack();
}

/* ---------- room ---------- */
let room = null;
function myCard() { const t = GPCareer.look(G.S.career,G.S.team); return { id: user.id, name: profile.username, clan: profile.clans ? profile.clans.tag : '', c1: t.c1, c2: t.c2, c3: t.c3, pattern: t.pattern, model:t.model, suit:t.suit, number: t.number, at: Date.now() }; }
function joinRoom(code) {
  leaveRoom();
  room = { code, players: [], host: false, track: G.S.set.track || 'ita', laps: 3, racing: false, joined: Date.now() };
  const ch = sb.channel('gp-v2-room-' + code, { config: { broadcast: { self: false }, presence: { key: user.id } } });
  room.ch = ch;
  ch.on('presence', { event: 'sync' }, () => {
    const st = ch.presenceState();
    room.players = Object.values(st).map(a => a[0]).filter(Boolean).sort((a, b) => a.at - b.at || (a.id < b.id ? -1 : 1));
    const wasHost = room.host;
    room.host = room.players.length > 0 && room.players[0].id === user.id;
    if (room.host && !wasHost) pushRoomCfg();
    announce();
    if (!room.racing) renderRoom();
  });
  ch.on('presence', { event: 'leave' }, ({ leftPresences }) => { (leftPresences || []).forEach(p => G.netLeave(p.id)); });
  ch.on('broadcast', { event: 'cfg' }, ({ payload }) => { if (room.host) return; room.track = payload.track; room.laps = payload.laps; if (!room.racing) renderRoom(); });
  ch.on('broadcast', { event: 'start' }, ({ payload }) => beginRace(payload));
  ch.on('broadcast', { event: 'st' }, ({ payload }) => { if (payload && payload.id) G.netIn(payload.id, payload); });
  ch.subscribe(st => {
    if (st === 'SUBSCRIBED') ch.track(myCard());
    if (st === 'CHANNEL_ERROR' || st === 'TIMED_OUT') say('Could not reach the race server. Check your connection and try again.');
  });
  renderRoom();
}
function leaveRoom() {
  if (!room) return;
  try { room.ch.untrack(); sb.removeChannel(room.ch); } catch (e) {}
  room = null; announce();
}
function pushRoomCfg() { if (room && room.host) room.ch.send({ type: 'broadcast', event: 'cfg', payload: { track: room.track, laps: room.laps } }); announce(); }
function renderRoom() {
  if (!room) return;
  const laps = [1, 2, 3, 5, 10];
  G.show(panel('Room ' + esc(room.code), room.host ? 'You are the host. Share the code, pick a circuit and start when everyone is in.' : 'Waiting for the host to start the race.',
    '<div class="cols"><div><h3>Players (' + room.players.length + '/8)</h3><table><tbody>' + room.players.map((p, k) => '<tr class="' + (p.id === user.id ? 'me' : '') + '"><td><span class="sw" style="background:' + esc(/^#[0-9a-f]{6}$/i.test(p.c1) ? p.c1 : '#888') + '"></span>' + esc(p.name) + (p.clan ? ' [' + esc(p.clan) + ']' : '') + (k === 0 ? ' (host)' : '') + '</td><td class="n">#' + esc(p.number) + '</td></tr>').join('') + '</tbody></table></div>' +
    '<div><h3>Race</h3><p class="sub">' + esc(trackName(room.track)) + ' · ' + room.laps + ' lap' + (room.laps > 1 ? 's' : '') + '</p>' +
    (room.host ? '<label class="f">Laps<select id="oLaps">' + laps.map(l => '<option value="' + l + '"' + (l === room.laps ? ' selected' : '') + '>' + l + '</option>').join('') + '</select></label>' : '') + '</div></div>' +
    (room.host ? '<h3>Circuit</h3>' + G.trackCards(room.track, 'oRoomTrack') : '') +
    '<div class="row">' + (room.host ? '<button class="go" data-act="oStart"' + (room.players.length > 8 ? ' disabled' : '') + '>Start race</button>' : '') + '<button class="sec" data-act="oLeaveRoom">Leave room</button></div>' + note(''), 'oLeaveRoom'), 'online-room');
  const l = document.getElementById('oLaps'); if (l) l.addEventListener('change', () => { room.laps = +l.value; pushRoomCfg(); renderRoom(); });
}
function startRoomRace() {
  if (!room || !room.host) return;
  const payload = { track: room.track, laps: room.laps, delay: 6000, order: room.players.slice(0, 8).map(p => p.id) };
  room.ch.send({ type: 'broadcast', event: 'start', payload });
  beginRace(payload);
}
function beginRace(p) {
  if (!room) return;
  const players = p.order.map(id => room.players.find(x => x.id === id)).filter(Boolean);
  if (!players.find(x => x.id === user.id)) { say('This race started without you. Wait for the next one.'); return; }
  room.racing = true; announce();
  G.hideUI();
  // Lights go out `delay` ms after the start message; each client counts from when it heard it.
  G.startRace({ mode: 'online', track: p.track, laps: p.laps, net: { me: user.id, players, startAt: Date.now() + p.delay - 5000, send: st => { st.id = user.id; room && room.ch.send({ type: 'broadcast', event: 'st', payload: st }); } } });
}
addEventListener('beforeunload', leaveRoom);

sb.auth.getSession().then(({ data }) => { user = data.session ? data.session.user : null; return loadProfile(); }).then(() => { if (G.screen === 'menu') G.menu(); });
if (G.screen === 'menu') G.menu();
}
}
