/* Makes the pictures of the scroll book.   node Book/scroll/tools/pictures.js
   It only reads the originals. Everything is written to Book/scroll/assets. */
const path = require('node:path'), fs = require('node:fs');
const sharp = require('../../../Site/tools/node_modules/sharp');
const repo = path.resolve(__dirname, '../../..'), tex = path.join(repo, 'MissionMars/Assets/_Project/Resources/Tex'), out = path.resolve(__dirname, '../assets');
const raw = async (f, s) => (await sharp(path.join(tex, f)).resize(s, s).removeAlpha().raw().toBuffer());
(async () => {
  fs.mkdirSync(out, { recursive: true });
  /* the ground under the book: a photo of red soil with stones, lit by a low Sun from the upper left */
  const W = 2560, H = 1500, S = 1500, d = await raw('red_laterite_soil_stones_diff.jpg', S), n = await raw('red_laterite_soil_stones_nor.jpg', S), big = await raw('mars_rock_diff.jpg', 2600), px = Buffer.alloc(W * H * 3);
  const L = [-.74, .5, .45], len = Math.hypot(...L); L.forEach((v, i) => L[i] = v / len);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = ((y % S) * S + (x % S)) * 3, o = (y * W + x) * 3, b = ((y + 300) * 2600 + x) * 3;
    const nx = (n[i] / 127.5 - 1) * 1.9, ny = (n[i + 1] / 127.5 - 1) * 1.9, nz = n[i + 2] / 127.5 - 1, q = Math.hypot(nx, ny, nz);
    const lit = Math.max(0, (nx * L[0] + ny * L[1] + nz * L[2]) / q), wide = (big[b] + big[b + 1] + big[b + 2]) / 3 / 120;
    const light = (.16 + lit * 2.1) * (.45 + .55 * wide), warm = [1.28, .86, .7];
    for (let c = 0; c < 3; c++) px[o + c] = Math.max(0, Math.min(255, d[i + c] * light * warm[c]));
  }
  const g = await sharp(px, { raw: { width: W, height: H, channels: 3 } }).webp({ quality: 66 }).toFile(path.join(out, 'ground.webp')); console.log('ground', Math.round(g.size / 1024) + ' KB');
  /* clouds of dust that the first scroll blows away */
  const hash = (x, y, s) => { const v = Math.sin(x * 127.1 + y * 311.7 + s * 74.7) * 43758.5453; return v - Math.floor(v); }, ss = t => t * t * (3 - 2 * t);
  const noise = (x, y, s) => { const i = Math.floor(x), j = Math.floor(y), u = ss(x - i), v = ss(y - j); return (hash(i, j, s) * (1 - u) + hash(i + 1, j, s) * u) * (1 - v) + (hash(i, j + 1, s) * (1 - u) + hash(i + 1, j + 1, s) * u) * v; };
  for (const [name, seed, lo, hi] of [['dust-a', 3, .3, .62], ['dust-b', 19, .42, .74]]) {
    const w = 1280, h = 800, b2 = Buffer.alloc(w * h * 4);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { let f = 0, a = .5, k = 1 / 260; const bendx = noise(x / 190, y / 150, seed + 9) * 70; for (let o = 0; o < 6; o++) { f += a * noise((x + bendx) * k, y * k * 1.5, seed + o); a *= .5; k *= 2.05; } const t = Math.min(1, Math.max(0, (f - lo) / (hi - lo))), o = (y * w + x) * 4, l = .62 + f * .75; b2[o] = Math.min(255, 196 * l); b2[o + 1] = 108 * l; b2[o + 2] = 66 * l; b2[o + 3] = 250 * ss(t); }
    const r = await sharp(b2, { raw: { width: w, height: h, channels: 4 } }).webp({ quality: 70, alphaQuality: 80 }).toFile(path.join(out, name + '.webp')); console.log(name, Math.round(r.size / 1024) + ' KB');
  }
  // the cover painting and the end papers
  await sharp(path.join(repo, 'Book/img/field/cover.jpg')).webp({ quality: 92 }).toFile(path.join(out, 'cover.webp'));
})();
