# Gridline GP

A 3D open-wheel racing game for the browser, built with [three.js](https://threejs.org/) and plain JavaScript (no build step).

- **Modes:** quick race against AI, time trial with a ghost car, and a full championship season.
- **Circuits:** ten layouts inspired by venues in Italy, Monaco, Britain, Japan, Belgium, Brazil, the USA, Australia, Singapore (night) and Bahrain (dusk).
- **Garage:** team and driver name, car number, livery colours and patterns, and setup (downforce, gearing, steering).
- **Controls:** keyboard (arrows/WASD, C camera, R reset, P pause, M sound), gamepad, or on-screen touch buttons.

All teams, drivers and sponsors are fictional.

## Run it locally

Any static file server works:

```sh
npx serve .
# or
python3 -m http.server 8080
```

Then open http://localhost:8080.

The live game is at https://jeet-bharucha.github.io/gridline-gp/ (GitHub Pages, from `main`).

## Project layout

| Path | What it is |
| --- | --- |
| `index.html` | Page shell, HUD and script tags |
| `css/style.css` | Menus and HUD styling |
| `js/tracks.js` | Circuit definitions |
| `js/game.js` | Rendering, physics, AI, modes and menus |
| `js/config.js` | Public Supabase URL and publishable key |
| `js/online.js` | Accounts, clans, leaderboards and live races |
| `supabase/` | Database migration and Supabase CLI settings |

## Online play (Supabase)

Online features use a Supabase project for logins (email and password), clans, time-trial leaderboards, and Realtime channels for live races of up to 8 players.

1. Run `supabase/migrations/20261220012000_gridline_core.sql` once against the project, either in the Supabase SQL Editor or with `npx supabase db push`. It creates the `profiles`, `clans` and `lap_times` tables with Row Level Security.
2. `js/config.js` holds the project URL and publishable key. Both are public by design. Never commit the secret key.
3. Host the folder on any static host (Netlify, Vercel, Cloudflare Pages or GitHub Pages) and add the site's address under Supabase Auth, URL Configuration, so confirmation emails link back to the game.
