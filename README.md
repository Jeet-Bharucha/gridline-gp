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

## Project layout

| Path | What it is |
| --- | --- |
| `index.html` | Page shell, HUD and script tags |
| `css/style.css` | Menus and HUD styling |
| `js/tracks.js` | Circuit definitions |
| `js/game.js` | Rendering, physics, AI, modes and menus |
