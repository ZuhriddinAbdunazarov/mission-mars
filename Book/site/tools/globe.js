/* Makes the pictures and numbers for the turning Mars: node Book/site/tools/globe.js
   photo  = NASA Viking picture PIA00407 (sharp, but only one side of Mars)
   map    = a map of all of Mars made from the same Viking pictures (less sharp)
   This finds from where the photo was made, so that both fit together, and matches their colours.
   stars  = the brightest stars of the Hipparcos star map, with their real places in the sky. */
const path = require('node:path'), fs = require('node:fs'), root = path.resolve(__dirname, '../../..'), sharp = require('../../../Site/tools/node_modules/sharp');
const out = path.resolve(__dirname, '../assets/globe'), tex = f => path.join(root, 'MissionMars/Assets/_Project/Resources/Tex', f);
const raw = async s => { const { data, info } = await s.removeAlpha().raw().toBuffer({ resolveWithObject: true }); return { d: data, w: info.width, h: info.height, c: info.channels }; };
const rad = Math.PI / 180;
// the place of a point of Mars (lon, lat) in the photo, from -1 to 1. v = [lon, lat, roll, distance]
const frame = ([lon, lat, roll]) => {
  const a = lon * rad, b = lat * rad, r = roll * rad, c = [Math.cos(b) * Math.cos(a), Math.cos(b) * Math.sin(a), Math.sin(b)], e = [-Math.sin(a), Math.cos(a), 0], n = [-Math.sin(b) * Math.cos(a), -Math.sin(b) * Math.sin(a), Math.cos(b)];
  return { c, x: e.map((v, i) => v * Math.cos(r) + n[i] * Math.sin(r)), y: n.map((v, i) => v * Math.cos(r) - e[i] * Math.sin(r)) };
};
(async () => {
  fs.mkdirSync(out, { recursive: true });
  // cut the photo exactly around the planet
  const src = path.join(root, 'Book/img/PIA00407.jpg'), g = await raw(sharp(src).greyscale()), on = (x, y) => g.d[(y * g.w + x) * g.c] > 26;
  let L = 0, R = g.w - 1, T = 0, B = g.h - 1; const col = x => { let n = 0; for (let y = 0; y < g.h; y++) n += on(x, y); return n; }, row = y => { let n = 0; for (let x = 0; x < g.w; x++) n += on(x, y); return n; };
  while (col(L) < 8) L++; while (col(R) < 8) R--; while (row(T) < 8) T++; while (row(B) < 8) B--;
  const r = Math.max(R - L, B - T) / 2 + .5, cx = (L + R) / 2, cy = (T + B) / 2; console.log('disc', L, R, T, B, 'radius', r);
  const S = 300, small = await raw(sharp(src).greyscale().resize(S, S).blur(1.2)), k = S / g.w, map = await raw(sharp(tex('Mars.jpg')).greyscale().resize(720, 360).blur(1));
  const pts = []; for (let i = -80; i < 80; i += 1.5) for (let j = -180; j < 180; j += 1.5 / Math.cos(i * rad)) pts.push([j, i, [Math.cos(i * rad) * Math.cos(j * rad), Math.cos(i * rad) * Math.sin(j * rad), Math.sin(i * rad)]]);
  const score = v => { // how alike are the photo and the map? 1 = the same
    const f = frame(v), D = v[3], q = Math.sqrt(D * D - 1); let n = 0, a = 0, b = 0, aa = 0, bb = 0, ab = 0;
    for (const [lo, la, p] of pts) { const z = p[0] * f.c[0] + p[1] * f.c[1] + p[2] * f.c[2]; if (z < 1 / D + .12) continue; const x = (p[0] * f.x[0] + p[1] * f.x[1] + p[2] * f.x[2]) / (D - z) * q, y = (p[0] * f.y[0] + p[1] * f.y[1] + p[2] * f.y[2]) / (D - z) * q; if (x * x + y * y > .93) continue;
      const u = small.d[(Math.round((cy - y * r) * k) * S + Math.round((cx + x * r) * k)) * small.c], w = map.d[(Math.min(359, Math.round((90 - la) * 2)) * 720 + (Math.round((lo + 180) * 2) % 720)) * map.c]; n++; a += u; b += w; aa += u * u; bb += w * w; ab += u * w; }
    return (n * ab - a * b) / Math.sqrt((n * aa - a * a) * (n * bb - b * b));
  };
  let best = [0, 0, 0, 4], top = -1; for (let lo = -180; lo < 180; lo += 10) for (let la = -10; la <= 50; la += 10) for (const D of [2, 4, 12]) { const s = score([lo, la, 0, D]); if (s > top) { top = s; best = [lo, la, 0, D]; } }
  for (let step = [5, 5, 4, 1]; step[0] > .02; step = step.map(s => s * .6)) for (let again = 0; again < 4; again++) for (let i = 0; i < 4; i++) for (const d of [-1, 1]) { const t = [...best]; t[i] += d * (i === 3 ? step[3] * t[3] * .3 : step[i]); if (t[3] < 1.1 || t[3] > 400) continue; const s = score(t); if (s > top) { top = s; best = t; } }
  console.log('photo was made from: lon, lat, roll, distance', best.map(v => +v.toFixed(3)), 'fit', top.toFixed(4));
  // colours of the map -> colours of the photo
  const P = await raw(sharp(src).resize(S, S).blur(1)), M = await raw(sharp(tex('Mars.jpg')).resize(720, 360).blur(1)), f = frame(best), D = best[3], q = Math.sqrt(D * D - 1), st = [0, 1, 2].map(() => [0, 0, 0, 0, 0]);
  for (const [lo, la, p] of pts) { if (la > 68) continue; const z = p[0] * f.c[0] + p[1] * f.c[1] + p[2] * f.c[2]; if (z < 1 / D + .2) continue; const x = (p[0] * f.x[0] + p[1] * f.x[1] + p[2] * f.x[2]) / (D - z) * q, y = (p[0] * f.y[0] + p[1] * f.y[1] + p[2] * f.y[2]) / (D - z) * q; const i = (Math.round((cy - y * r) * k) * S + Math.round((cx + x * r) * k)) * P.c, j = (Math.min(359, Math.round((90 - la) * 2)) * 720 + (Math.round((lo + 180) * 2) % 720)) * M.c; for (let c = 0; c < 3; c++) { const u = P.d[i + c], w = M.d[j + c], t = st[c]; t[0]++; t[1] += u; t[2] += w; t[3] += u * u; t[4] += w * w; } }
  const gain = [], add = []; st.forEach(t => { const a = t[1] / t[0], b = t[2] / t[0], g = Math.sqrt((t[3] / t[0] - a * a) / (t[4] / t[0] - b * b)); gain.push(g); add.push(a - g * b); }); console.log('colour', gain.map(v => +v.toFixed(2)), add.map(v => +v.toFixed(1)));
  const a = await sharp(src).extract({ left: Math.round(cx - r), top: Math.round(cy - r), width: Math.round(2 * r), height: Math.round(2 * r) }).webp({ quality: 88, effort: 6 }).toFile(path.join(out, 'photo.webp'));
  const b = await sharp(tex('Mars.jpg')).linear(gain, add).webp({ quality: 86, effort: 6 }).toFile(path.join(out, 'map.webp')); console.log('photo', a.width, Math.round(a.size / 1024), 'KB, map', b.width, Math.round(b.size / 1024), 'KB');
  // small copies: they show Mars at once on slow internet
  await sharp(path.join(out, 'photo.webp')).resize(640).webp({ quality: 72, effort: 6 }).toFile(path.join(out, 'photo-small.webp')); await sharp(path.join(out, 'map.webp')).resize(512, 256).webp({ quality: 70, effort: 6 }).toFile(path.join(out, 'map-small.webp'));
  // real stars: the brightest points of the star map -> direction and brightness
  const s = await raw(sharp(tex('Hipparcos_Star_Map.jpg')).greyscale()), found = []; const at = (x, y) => s.d[(y * s.w + (x + s.w) % s.w) * s.c];
  for (let y = 4; y < s.h - 4; y++) for (let x = 0; x < s.w; x++) { const v = at(x, y); if (v < 120) continue; let peak = true, sum = 0; for (let j = -3; j <= 3 && peak; j++) for (let i = -3; i <= 3; i++) { const u = at(x + i, y + j); sum += u; if (u > v || (u === v && (j < 0 || (j === 0 && i < 0)))) { peak = false; break; } } if (peak) found.push([x / s.w * 2 * Math.PI, Math.PI / 2 - y / s.h * Math.PI, sum]); }
  found.sort((p, q) => q[2] - p[2]); const stars = found.slice(0, 1800), big = stars[0][2]; console.log('stars', found.length);
  fs.writeFileSync(path.join(out, 'stars.js'), `/* made by tools/globe.js */\nwindow.mmGlobe={view:${JSON.stringify(best.map(v => +v.toFixed(4)))},stars:[${stars.map(([l, t, v]) => [Math.round(l * 1000), Math.round(t * 1000), Math.round(v / big * 100)].join()).join()}]};\n`);
})();
