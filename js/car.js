// Gridline GP car model: a detailed modern open-wheel race car built from code.
// Shapes are lofted cross-sections and extruded profiles; static parts are merged per material
// so each car costs only a handful of draw calls.
(function () {
const V3 = (x, y, z) => new THREE.Vector3(x, y, z);

/* ---------- geometry helpers ---------- */
// Loft a tube through superellipse cross-sections ordered front (high z) to rear.
function loft(secs, seg) {
  seg = seg || 28;
  const pos = [], uv = [], idx = [], R = secs.length;
  for (let i = 0; i < R; i++) {
    const s = secs[i], ex = 2 / (s.n || 2.6);
    for (let j = 0; j <= seg; j++) {
      const t = -Math.PI / 2 + j / seg * Math.PI * 2, c = Math.cos(t), sn = Math.sin(t);
      const x = (s.x || 0) + s.w / 2 * Math.sign(c) * Math.pow(Math.abs(c), ex);
      const sy = sn < 0 && s.flat ? sn * s.flat : sn;
      const y = s.y + s.h / 2 * Math.sign(sy) * Math.pow(Math.abs(sy), ex);
      pos.push(x, y, s.z); uv.push(j / seg, i / (R - 1));
    }
  }
  for (let i = 0; i < R - 1; i++) for (let j = 0; j < seg; j++) {
    const a = i * (seg + 1) + j, b = a + seg + 1;
    idx.push(a, b, a + 1, b, b + 1, a + 1);
  }
  const cap = (ring, front) => {
    const s = secs[ring], ci = pos.length / 3;
    pos.push(s.x || 0, s.y, s.z); uv.push(0.5, ring / (R - 1));
    for (let j = 0; j < seg; j++) { const a = ring * (seg + 1) + j; front ? idx.push(ci, a, a + 1) : idx.push(ci, a + 1, a); }
  };
  cap(0, true); cap(R - 1, false);
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.setIndex(idx); g.computeVertexNormals();
  return g;
}
// Airfoil spanning the x axis, leading edge at z=0, chord running toward -z.
function wing(chord, thick, span) {
  const s = new THREE.Shape();
  s.moveTo(0, 0);
  s.quadraticCurveTo(chord * 0.22, thick, chord, thick * 0.2);
  s.lineTo(chord, -thick * 0.05);
  s.quadraticCurveTo(chord * 0.3, -thick * 0.35, 0, 0);
  const g = new THREE.ExtrudeGeometry(s, { depth: span, bevelEnabled: false, curveSegments: 10 });
  g.rotateY(Math.PI / 2); g.translate(-span / 2, 0, 0);
  return g;
}
// Flat plate in the side (z,y) plane, thickness along x. pts are [z, y].
function plate(pts, d) {
  const s = new THREE.Shape(pts.map(p => new THREE.Vector2(-p[0], p[1])));
  const g = new THREE.ExtrudeGeometry(s, { depth: d, bevelEnabled: false, curveSegments: 8 });
  g.rotateY(Math.PI / 2); g.translate(-d / 2, 0, 0);
  return g;
}
// Flat plate in the top (x,z) plane, thickness along y. pts are [x, z].
function slab(pts, d) {
  const s = new THREE.Shape(pts.map(p => new THREE.Vector2(p[0], -p[1])));
  const g = new THREE.ExtrudeGeometry(s, { depth: d, bevelEnabled: false });
  g.rotateX(-Math.PI / 2);
  return g;
}
const UP = V3(0, 1, 0);
function rod(a, b, r) {
  const d = new THREE.Vector3().subVectors(b, a), L = d.length();
  const g = new THREE.CylinderGeometry(r, r, L, 6);
  const m = new THREE.Matrix4().compose(a.clone().add(b).multiplyScalar(0.5), new THREE.Quaternion().setFromUnitVectors(UP, d.normalize()), V3(1, 1, 1));
  g.applyMatrix4(m); return g;
}
const at = (g, x, y, z, rx, ry, rz) => { const m = new THREE.Matrix4().compose(V3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx || 0, ry || 0, rz || 0)), V3(1, 1, 1)); g.applyMatrix4(m); return g; };
const mirrorX = g => { const c = g.clone(); c.applyMatrix4(new THREE.Matrix4().makeScale(-1, 1, 1)); flip(c); return c; };
function flip(g) { // fix winding after a mirror
  if (g.index) { const a = g.index.array; for (let i = 0; i < a.length; i += 3) { const t = a[i + 1]; a[i + 1] = a[i + 2]; a[i + 2] = t; } }
  else { const p = g.attributes.position.array, n = g.attributes.normal && g.attributes.normal.array, u = g.attributes.uv && g.attributes.uv.array;
    for (let i = 0; i < p.length / 3; i += 3) { [p, n].forEach(A => { if (!A) return; for (let k = 0; k < 3; k++) { const t = A[(i + 1) * 3 + k]; A[(i + 1) * 3 + k] = A[(i + 2) * 3 + k]; A[(i + 2) * 3 + k] = t; } });
      if (u) for (let k = 0; k < 2; k++) { const t = u[(i + 1) * 2 + k]; u[(i + 1) * 2 + k] = u[(i + 2) * 2 + k]; u[(i + 2) * 2 + k] = t; } } }
  g.computeVertexNormals();
}
function merge(list) {
  const P = [], N = [], U = [];
  list.forEach(g0 => {
    const g = g0.index ? g0.toNonIndexed() : g0;
    if (!g.attributes.normal) g.computeVertexNormals();
    P.push(...g.attributes.position.array); N.push(...g.attributes.normal.array);
    if (g.attributes.uv) U.push(...g.attributes.uv.array); else for (let i = 0; i < g.attributes.position.count; i++) U.push(0, 0);
  });
  const m = new THREE.BufferGeometry();
  m.setAttribute('position', new THREE.Float32BufferAttribute(P, 3));
  m.setAttribute('normal', new THREE.Float32BufferAttribute(N, 3));
  m.setAttribute('uv', new THREE.Float32BufferAttribute(U, 2));
  m.computeBoundingSphere();
  return m;
}

/* ---------- shared geometry (built once) ---------- */
const WB = { fz: 1.78, rz: -1.82, fx: 0.80, rx: 0.78, R: 0.36, rim: 0.235, fw: 0.36, rw: 0.42 };
let GEO = null;
function build() {
  const paint = [], paint2 = [], carbon = [], dark = [], accent = [], yellow = [];
  // monocoque and nose
  paint.push(loft([
    { z: 2.78, w: 0.16, h: 0.10, y: 0.27, n: 2.2 },
    { z: 2.45, w: 0.27, h: 0.17, y: 0.31 },
    { z: 1.95, w: 0.36, h: 0.25, y: 0.38 },
    { z: 1.40, w: 0.48, h: 0.36, y: 0.45 },
    { z: 0.90, w: 0.62, h: 0.46, y: 0.50, flat: 0.8 },
    { z: 0.40, w: 0.76, h: 0.52, y: 0.52, flat: 0.8 },
    { z: -0.20, w: 0.80, h: 0.54, y: 0.52, flat: 0.8 },
    { z: -0.45, w: 0.70, h: 0.50, y: 0.52 }
  ]));
  // engine cover with airbox, tapering into the coke-bottle rear
  paint.push(loft([
    { z: -0.05, w: 0.34, h: 0.36, y: 0.92, n: 2.2 },
    { z: -0.30, w: 0.46, h: 0.62, y: 0.80 },
    { z: -0.80, w: 0.58, h: 0.66, y: 0.64 },
    { z: -1.40, w: 0.48, h: 0.50, y: 0.52 },
    { z: -1.95, w: 0.30, h: 0.36, y: 0.44 },
    { z: -2.30, w: 0.16, h: 0.22, y: 0.40 }
  ]));
  // sidepods with undercut
  const pod = loft([
    { z: 0.62, x: 0.55, w: 0.40, h: 0.36, y: 0.47, n: 3, flat: 0.6 },
    { z: 0.35, x: 0.60, w: 0.50, h: 0.42, y: 0.46, n: 3, flat: 0.6 },
    { z: -0.30, x: 0.58, w: 0.50, h: 0.40, y: 0.44, n: 3, flat: 0.5 },
    { z: -1.00, x: 0.48, w: 0.40, h: 0.32, y: 0.40, n: 2.6, flat: 0.5 },
    { z: -1.60, x: 0.34, w: 0.24, h: 0.22, y: 0.34 },
    { z: -1.95, x: 0.26, w: 0.12, h: 0.14, y: 0.31 }
  ]);
  paint.push(pod, mirrorX(pod));
  [-1, 1].forEach(s => dark.push(at(new THREE.PlaneGeometry(0.34, 0.26), s * 0.56, 0.48, 0.625, 0, 0, 0))); // radiator inlets
  // cockpit opening and headrest
  dark.push(at(loft([{ z: 0.62, w: 0.44, h: 0.06, y: 0.78, n: 3 }, { z: -0.10, w: 0.50, h: 0.06, y: 0.79, n: 3 }], 16), 0, 0, 0));
  carbon.push(at(new THREE.BoxGeometry(0.56, 0.14, 0.18), 0, 0.80, -0.10));
  // airbox intake and camera pod
  dark.push(at(loft([{ z: 0.0, w: 0.22, h: 0.20, y: 0.98, n: 2 }, { z: -0.03, w: 0.22, h: 0.20, y: 0.98, n: 2 }], 16), 0, 0, 0));
  yellow.push(at(new THREE.BoxGeometry(0.11, 0.07, 0.16), 0, 1.15, -0.12));
  carbon.push(at(new THREE.CylinderGeometry(0.012, 0.012, 0.06, 6), 0, 1.09, -0.12));
  // shark fin
  paint2.push(plate([[-0.35, 1.08], [-0.6, 1.12], [-2.05, 0.92], [-2.15, 0.6], [-1.4, 0.7]], 0.018));
  // floor, plank and edge wings
  dark.push(at(slab([[-0.42, 1.55], [0.42, 1.55], [0.78, 0.9], [0.82, -0.6], [0.70, -1.55], [0.52, -2.2], [-0.52, -2.2], [-0.70, -1.55], [-0.82, -0.6], [-0.78, 0.9]], 0.035), 0, 0.05, 0));
  dark.push(at(new THREE.BoxGeometry(0.30, 0.02, 3.2), 0, 0.035, -0.3));
  // diffuser and strakes
  carbon.push(at(new THREE.BoxGeometry(1.0, 0.02, 0.6), 0, 0.17, -2.36, 0.32, 0, 0));
  [-0.45, -0.15, 0.15, 0.45].forEach(x => carbon.push(plate([[-2.1, 0.07], [-2.66, 0.07], [-2.66, 0.30], [-2.1, 0.12]], 0.015).translate(x, 0, 0)));
  // front wing: three elements, endplates, nose pillars
  const fw = [[wing(0.42, 0.045, 1.96), 0.09, 3.05, -0.04], [wing(0.26, 0.035, 1.80), 0.15, 2.72, -0.32], [wing(0.20, 0.03, 1.70), 0.22, 2.50, -0.55]];
  fw.forEach(([g, y, z, rx]) => paint2.push(at(g, 0, y, z, rx, 0, 0)));
  [-1, 1].forEach(s => { carbon.push(plate([[3.08, 0.05], [2.35, 0.05], [2.35, 0.33], [2.75, 0.30], [3.08, 0.12]], 0.02).translate(s * 0.98, 0, 0)); carbon.push(at(new THREE.BoxGeometry(0.02, 0.18, 0.30), s * 0.12, 0.17, 2.72)); });
  // rear wing: main plane, DRS flap, endplates, swan-neck pylon, beam wing
  paint2.push(at(wing(0.34, 0.05, 1.04), 0, 0.92, -2.18, -0.10, 0, 0));
  // Movable flap is mounted separately below.
  carbon.push(at(wing(0.22, 0.03, 0.9), 0, 0.40, -2.30, -0.15, 0, 0));
  [-1, 1].forEach(s => paint.push(plate([[-2.12, 0.42], [-2.80, 0.42], [-2.80, 1.12], [-2.25, 1.15], [-2.12, 0.85]], 0.025).translate(s * 0.53, 0, 0)));
  carbon.push(plate([[-2.0, 0.42], [-2.15, 0.42], [-2.32, 0.95], [-2.22, 0.95]], 0.03));
  // halo
  const halo = new THREE.CatmullRomCurve3([V3(-0.36, 0.74, 0.02), V3(-0.35, 0.88, 0.35), V3(-0.22, 0.94, 0.64), V3(0, 0.95, 0.72), V3(0.22, 0.94, 0.64), V3(0.35, 0.88, 0.35), V3(0.36, 0.74, 0.02)]);
  carbon.push(new THREE.TubeGeometry(halo, 40, 0.026, 8, false));
  carbon.push(rod(V3(0, 0.95, 0.72), V3(0, 0.74, 0.98), 0.024));
  // mirrors
  [-1, 1].forEach(s => { carbon.push(rod(V3(s * 0.34, 0.74, 0.42), V3(s * 0.52, 0.80, 0.42), 0.012)); paint.push(at(new THREE.BoxGeometry(0.16, 0.07, 0.05), s * 0.58, 0.81, 0.42)); });
  // suspension: wishbones and pushrods
  const sus = [];
  [[WB.fz, WB.fx, 0.95, 0.30], [WB.rz, WB.rx, 0.55, 0.22]].forEach(([z, x, span, ix]) => {
    [-1, 1].forEach(s => {
      const hubU = V3(s * (x - 0.17), 0.50, z), hubL = V3(s * (x - 0.17), 0.22, z);
      sus.push(rod(V3(s * ix, 0.50, z + 0.25), hubU, 0.018), rod(V3(s * ix, 0.50, z - 0.25), hubU, 0.018));
      sus.push(rod(V3(s * (ix - 0.04), 0.24, z + 0.28), hubL, 0.018), rod(V3(s * (ix - 0.04), 0.24, z - 0.28), hubL, 0.018));
      sus.push(rod(hubL, V3(s * (ix - 0.1), 0.60, z - 0.18 * Math.sign(z)), 0.014));
      sus.push(rod(V3(s * ix, 0.38, z + 0.05), V3(s * (x - 0.17), 0.38, z + 0.05), 0.012));
    });
  });
  carbon.push(...sus);
  // gearbox
  carbon.push(at(new THREE.BoxGeometry(0.26, 0.24, 0.6), 0, 0.30, -1.95));
  const helmet = new THREE.SphereGeometry(0.15, 18, 14); helmet.scale(1, 1, 1.12); helmet.translate(0, 0.90, 0.30);
  const visor = new THREE.SphereGeometry(0.152, 18, 8, -0.9, 1.8, 1.25, 0.45); visor.scale(1, 1, 1.12); visor.rotateY(0); visor.translate(0, 0.90, 0.30);
  GEO = {
    paint: merge(paint), paint2: merge(paint2), carbon: merge(carbon), dark: merge(dark), accent: merge(accent), yellow: merge(yellow),
    helmet, visor,
    flap:wing(.24,.04,1.04), fin:wing(.17,.03,.95),
    shoulders:new THREE.SphereGeometry(1,16,10).scale(.29,.14,.17).translate(0,.725,.29),
    glove:new THREE.SphereGeometry(.054,10,8),
    sleeve:new THREE.CylinderGeometry(.052,.064,.27,10).rotateX(Math.PI/2),
    wheel:new THREE.BoxGeometry(.32,.13,.044), light: new THREE.BoxGeometry(0.16, 0.08, 0.03).translate(0, 0.50, -2.38),
    num: new THREE.PlaneGeometry(0.32, 0.32)
  };
  // wheels
  const tyre = (w) => {
    const R = WB.R, r = WB.rim, h = w / 2, p = [];
    p.push(new THREE.Vector2(r, -h * 0.86), new THREE.Vector2(r + 0.03, -h * 0.97), new THREE.Vector2(R - 0.05, -h), new THREE.Vector2(R - 0.012, -h * 0.9), new THREE.Vector2(R, -h * 0.7));
    p.push(new THREE.Vector2(R, h * 0.7), new THREE.Vector2(R - 0.012, h * 0.9), new THREE.Vector2(R - 0.05, h), new THREE.Vector2(r + 0.03, h * 0.97), new THREE.Vector2(r, h * 0.86));
    const g = new THREE.LatheGeometry(p, 40); g.rotateZ(Math.PI / 2); return g;
  };
  GEO.tyreF = tyre(WB.fw); GEO.tyreR = tyre(WB.rw);
  const cover = (w) => { const a = new THREE.CircleGeometry(WB.rim + 0.01, 32); a.rotateY(Math.PI / 2); a.translate(w * 0.43, 0, 0); const b = a.clone(); b.rotateY(Math.PI); return merge([a, b]); };
  GEO.coverF = cover(WB.fw); GEO.coverR = cover(WB.rw);
  GEO.duct = merge([new THREE.BoxGeometry(0.12, 0.22, 0.22)]);
}

/* ---------- textures ---------- */
const texCache = {};
function canvasTex(w, h, draw, srgb) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); if (srgb !== false) t.encoding = THREE.sRGBEncoding; t.anisotropy = 8; return t;
}
function carbonTex() {
  return texCache.carbon || (texCache.carbon = (() => { const t = canvasTex(64, 64, (g, w, h) => {
    g.fillStyle = '#101113'; g.fillRect(0, 0, w, h);
    for (let y = 0; y < h; y += 8) for (let x = 0; x < w; x += 8) { const on = ((x + y) / 8) % 2 === 0; const gr = g.createLinearGradient(x, y, on ? x + 8 : x, on ? y : y + 8); gr.addColorStop(0, '#1d1f23'); gr.addColorStop(0.5, '#2c2f35'); gr.addColorStop(1, '#16181b'); g.fillStyle = gr; g.fillRect(x, y, 8, 8); }
  }); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(10, 10); return t; })());
}
const SPONSORS = ['NIMBUS OIL', 'KITE AIR', 'HELIX', 'VOLTA', 'ORBIT', 'PEAK', 'RAVEN'];
function textColor(hex) { const c = new THREE.Color(hex); return (c.r * 0.3 + c.g * 0.59 + c.b * 0.11) > 0.6 ? '#111111' : '#ffffff'; }
function liveryTex(L) {
  const key = 'L' + [L.c1, L.c2, L.c3, L.pattern, L.number, L.sponsor].join('|');
  if (texCache[key]) return texCache[key];
  const sp = L.sponsor || SPONSORS[(L.number || 0) % SPONSORS.length];
  const t = canvasTex(1024, 512, (g, W, H) => {
    // u (x) runs around the body: 0 bottom, .25 left side, .5 top, .75 right side. v (y) runs front (bottom of canvas) to rear (top).
    g.fillStyle = L.c1; g.fillRect(0, 0, W, H);
    const p = L.pattern || 'stripe';
    if (p === 'stripe') { g.fillStyle = L.c2; g.fillRect(W * 0.455, 0, W * 0.09, H); g.fillStyle = L.c3; g.fillRect(W * 0.445, 0, W * 0.01, H); g.fillRect(W * 0.545, 0, W * 0.01, H); }
    if (p === 'split') { g.fillStyle = L.c2; g.fillRect(0, 0, W * 0.2, H); g.fillRect(W * 0.8, 0, W * 0.2, H); g.fillStyle = L.c3; g.fillRect(W * 0.2, 0, W * 0.012, H); g.fillRect(W * 0.788, 0, W * 0.012, H); }
    if (p === 'chevron') { g.fillStyle = L.c2; for (let k = 0; k < 4; k++) { g.beginPath(); const y = H * (0.2 + k * 0.17); g.moveTo(0, y); g.lineTo(W * 0.5, y - H * 0.12); g.lineTo(W, y); g.lineTo(W, y + H * 0.05); g.lineTo(W * 0.5, y - H * 0.07); g.lineTo(0, y + H * 0.05); g.fill(); } }
    if (p === 'solid') { g.fillStyle = L.c3; g.fillRect(0, H * 0.5, W, H * 0.012); }
    // sponsor along both sides
    const side = (u, dir) => { g.save(); g.setTransform(0, -dir, -dir, 0, W * u, H * 0.55); g.font = 'italic 900 58px "Titillium Web", Arial, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle';
      g.fillStyle = textColor(p === 'split' ? L.c1 : L.c1); g.fillText(sp, 0, 0); g.restore(); };
    side(0.27, 1); side(0.73, -1);
    // number on the nose top
    g.save(); g.setTransform(-1, 0, 0, 1, W * 0.5, H * 0.86); g.font = 'italic 900 70px "Titillium Web", Arial, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle';
    g.fillStyle = p === 'stripe' ? textColor(L.c2) : textColor(L.c1); g.fillText(String(L.number || ''), 0, 0); g.restore();
  });
  texCache[key] = t; return t;
}
function tyreTex(comp) {
  return texCache['ty' + comp] || (texCache['ty' + comp] = canvasTex(1024, 64, (g, W, H) => {
    g.fillStyle = '#18191b'; g.fillRect(0, 0, W, H);
    g.fillStyle = '#202124'; g.fillRect(0, H * 0.35, W, H * 0.3);
    g.fillStyle = comp; [0.13, 0.82].forEach(v => g.fillRect(0, H * v, W, H * 0.05));
    g.fillStyle = '#d9dade'; g.font = 'bold 9px Arial, sans-serif'; g.textBaseline = 'middle';
    for (let k = 0; k < 4; k++) { g.fillText('GRIDLINE  RACING', k * W / 4 + 20, H * 0.075); g.fillText('GRIDLINE  RACING', k * W / 4 + 140, H * 0.925); }
  }));
}
function coverTex(c3) {
  return texCache['cv' + c3] || (texCache['cv' + c3] = canvasTex(256, 256, (g, W, H) => {
    const cx = W / 2; const gr = g.createRadialGradient(cx, cx, 10, cx, cx, cx); gr.addColorStop(0, '#3a3d42'); gr.addColorStop(1, '#141518'); g.fillStyle = gr; g.fillRect(0, 0, W, H);
    g.strokeStyle = c3; g.lineWidth = 10; g.beginPath(); g.arc(cx, cx, cx - 14, 0, 7); g.stroke();
    g.fillStyle = 'rgba(255,255,255,.14)'; for (let k = 0; k < 5; k++) { g.save(); g.translate(cx, cx); g.rotate(k * Math.PI * 2 / 5); g.fillRect(-6, 26, 12, cx - 44); g.restore(); }
    g.fillStyle = '#d4d6da'; g.beginPath(); g.arc(cx, cx, 20, 0, 7); g.fill(); g.fillStyle = c3; g.beginPath(); g.arc(cx, cx, 9, 0, 7); g.fill();
  }));
}
function numTex(n, fg, bg) {
  return canvasTex(128, 128, (g, w, h) => { g.fillStyle = bg; g.fillRect(0, 0, w, h); g.font = 'italic 900 88px "Titillium Web", Arial, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillStyle = fg; g.fillText(String(n), w / 2, h / 2 + 5); });
}
// A small cube map of a bright sky over ground, so paint and carbon have something to reflect.
let ENV = null;
function envMap() {
  if (ENV) return ENV;
  const face = (top, bot, sun) => { const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d'); const gr = g.createLinearGradient(0, 0, 0, 128); gr.addColorStop(0, top); gr.addColorStop(0.5, '#e8eef5'); gr.addColorStop(0.52, '#7d8590'); gr.addColorStop(1, bot); g.fillStyle = gr; g.fillRect(0, 0, 128, 128);
    if (sun) { const s = g.createRadialGradient(80, 34, 2, 80, 34, 40); s.addColorStop(0, 'rgba(255,255,255,1)'); s.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = s; g.fillRect(0, 0, 128, 128); }
    g.fillStyle = 'rgba(255,255,255,.55)'; g.fillRect(10, 40, 108, 6); return c; };
  const solid = col => { const c = document.createElement('canvas'); c.width = c.height = 128; const g = c.getContext('2d'); g.fillStyle = col; g.fillRect(0, 0, 128, 128); if (col !== '#4d535b') { g.fillStyle = 'rgba(255,255,255,.8)'; g.fillRect(24, 50, 80, 28); } return c; };
  ENV = new THREE.CubeTexture([face('#5b8fd6', '#4d535b', true), face('#5b8fd6', '#4d535b'), solid('#9fc3ee'), solid('#4d535b'), face('#5b8fd6', '#4d535b'), face('#5b8fd6', '#4d535b', true)]);
  ENV.encoding = THREE.sRGBEncoding; ENV.needsUpdate = true;
  return ENV;
}

/* ---------- car ---------- */
function make(L, ghost) {
  if (!GEO) build();
  const env = envMap();
  const car = new THREE.Group(), body = new THREE.Group(); car.add(body);
  const mats = [];
  const M = (o, phys) => { if (ghost) { o = { color: o.color || 0xffffff, transparent: true, opacity: 0.32, depthWrite: false, roughness: 0.5 }; phys = false; } else { o.envMap = env; } const m = phys ? new THREE.MeshPhysicalMaterial(o) : new THREE.MeshStandardMaterial(o); mats.push(m); return m; };
  const paint = M(ghost ? { color: L.c1 } : { map: liveryTex(L), metalness: 0.25, roughness: 0.34, clearcoat: 1, clearcoatRoughness: 0.08, envMapIntensity: 0.55 }, true);
  const paint2 = M({ color: L.c2, metalness: 0.2, roughness: 0.32, clearcoat: 1, clearcoatRoughness: 0.1, envMapIntensity: 0.5 }, true);
  const carbon = M({ map: carbonTex(), color: 0xffffff, metalness: 0.3, roughness: 0.4, clearcoat: 0.6, clearcoatRoughness: 0.25, envMapIntensity: 0.35 }, true);
  const dark = M({ color: 0x0b0c0e, roughness: 0.85, metalness: 0.1, envMapIntensity: 0.2 });
  const accent = M({ color: L.c3, metalness: 0.5, roughness: 0.3, envMapIntensity: 1 });
  const yellow = M({ color: 0xffd400, roughness: 0.4 });
  const helmetM = M({ color: L.suit || L.c3, metalness: 0.1, roughness: 0.25, clearcoat: 1, envMapIntensity: 0.4 }, true);
  const visorM = M({ color: 0x0a0d14, metalness: 0.9, roughness: 0.05, envMapIntensity: 1.5 });
  const add = (g, m, par) => { const mesh = new THREE.Mesh(g, m); mesh.castShadow = !ghost; mesh.receiveShadow = !ghost; (par || body).add(mesh); return mesh; };
  add(GEO.paint, paint); add(GEO.paint2, paint2); add(GEO.carbon, carbon); add(GEO.dark, dark); add(GEO.accent, accent); add(GEO.yellow, yellow);
  const head=new THREE.Group();head.position.set(0,.9,.30);body.add(head);
  for(const mesh of [add(GEO.helmet, helmetM,head),add(GEO.visor,visorM,head)])mesh.position.copy(head.position).multiplyScalar(-1);
  const flap=add(GEO.flap,paint2);
  flap.position.set(0,1.02,-2.46);flap.rotation.x=-.55;
  if(L.model==='velo')flap.scale.z=.72;
  if(L.model==='orion'){
    add(GEO.fin,accent).position.set(0,.82,-2.3);
    for(const side of [-1,1]){
      const blade=add(GEO.fin,paint2);blade.scale.x=.55;
      blade.position.set(.55*side,.265,2.43);blade.rotation.x=-.48;
    }
  }
  add(GEO.shoulders,helmetM);
  const steering=new THREE.Group();body.add(steering);steering.position.set(0,.765,.62);
  add(GEO.wheel,carbon,steering);
  for(const side of [-1,1]){
    add(GEO.glove,helmetM,steering).position.x=side*.15;
    const arm=add(GEO.sleeve,helmetM,steering);arm.position.set(side*.17,-.02,-.14);
  }
  const lightM = new THREE.MeshStandardMaterial({ color: 0x330000, emissive: 0xff1020, emissiveIntensity: 1.2 }); mats.push(lightM);
  add(GEO.light, lightM);
  if (!ghost) { // numbers on the rear wing endplates
    const nt = numTex(L.number, textColor(L.c1), L.c1); const nm = new THREE.MeshStandardMaterial({ map: nt, roughness: 0.35 }); mats.push(nm);
    [-1, 1].forEach(s => { const p = add(GEO.num, nm); p.position.set(s * 0.545, 0.78, -2.45); p.rotation.y = s * Math.PI / 2; p.castShadow = false; });
  }
  // wheels
  const tyreM = M({ map: tyreTex(L.compound || '#e8202a'), roughness: 0.82, metalness: 0, envMapIntensity: 0.3 });
  const coverM = M({ map: coverTex(L.c3), metalness: 0.6, roughness: 0.3 });
  const ductM = carbon;
  const wheels = [], fronts = [];
  [[1, WB.fz, WB.fx, 'F'], [-1, WB.fz, WB.fx, 'F'], [1, WB.rz, WB.rx, 'R'], [-1, WB.rz, WB.rx, 'R']].forEach(([s, z, x, k], i) => {
    const piv = new THREE.Group(); piv.position.set(s * x, WB.R, z); car.add(piv);
    const w = new THREE.Group(); piv.add(w);
    add(k === 'F' ? GEO.tyreF : GEO.tyreR, tyreM, w); add(k === 'F' ? GEO.coverF : GEO.coverR, coverM, w);
    const d = add(GEO.duct, ductM, piv); d.position.x = -s * 0.2;
    wheels.push(w); if (i < 2) fronts.push(piv);
  });
  car.userData = { head, flap, steering, wheels, fronts, lightM, body, mats };
  return car;
}
window.GPCar = { make, envMap };
})();
