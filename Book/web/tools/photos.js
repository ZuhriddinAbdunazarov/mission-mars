/* Makes the full-screen pictures from 4K game pictures and NASA photos.
   node Book/web/tools/photos.js <folder with the 4K game pictures>
   Every picture gets a wide version (2560) and a tall one for phones (1200 x 1800, cut around "x"). */
const path = require('node:path'), fs = require('node:fs');
const sharp = require('../../../Site/tools/node_modules/sharp');
const game = process.argv[2], nasa = path.resolve(__dirname, '../../img'), out = path.resolve(__dirname, '../assets/shots');
// name: [file, where the main thing is from left to right (0 to 1), extra changes]
const list = require('./photos.json');
(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const [name, [file, x, o = {}]] of Object.entries(list)) {
    const src = file.startsWith('nasa:') ? path.join(nasa, file.slice(5)) : file.startsWith('repo:') ? path.resolve(__dirname, '../../..', file.slice(5)) : fs.existsSync(path.join(game + '2', file)) ? path.join(game + '2', file) : path.join(game, file);
    if (!fs.existsSync(src)) { console.log('no file, kept the old picture:', name, src); continue; }
    let img = sharp(src); const m = await img.metadata();
    if (o.crop) img = sharp(await img.extract({ left: Math.round(o.crop[0] * m.width), top: Math.round(o.crop[1] * m.height), width: Math.round(o.crop[2] * m.width), height: Math.round(o.crop[3] * m.height) }).toBuffer());
    if (o.flop) img = sharp(await img.flop().toBuffer());
    if (o.mod) img = sharp(await img.modulate(o.mod).toBuffer());
    if (o.lin) img = sharp(await img.linear(...o.lin).toBuffer());
    // heal: cover a small speck with the clean sky just above it [x, y, size]
    if (o.heal) { const b = await img.png({ compressionLevel: 1 }).toBuffer(), q = await sharp(b).metadata(), n = Math.round(o.heal[2] * q.width), l = Math.round(o.heal[0] * q.width - n / 2), t = Math.round(o.heal[1] * q.height - n / 2); const mask = Buffer.from(`<svg width="${n}" height="${n}"><defs><radialGradient id="g"><stop offset=".6" stop-color="#fff"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs><rect width="${n}" height="${n}" fill="url(#g)"/></svg>`); const bit = await sharp(b).extract({ left: l, top: t - n, width: n, height: n }).ensureAlpha().composite([{ input: mask, blend: 'dest-in' }]).png().toBuffer(); img = sharp(b).composite([{ input: bit, left: l, top: t }]); }
    if (o.data) { const d = path.resolve(out, '../data'); fs.mkdirSync(d, { recursive: true }); const r = await img.resize({ width: 1500, withoutEnlargement: true }).webp({ quality: 84, effort: 5 }).toFile(path.join(d, name.slice(5) + '.webp')); console.log(name, `${r.width}x${r.height} ${(r.size / 1024).toFixed(0)} KB`); continue; }
    const buf = await img.png({ compressionLevel: 1 }).toBuffer(), b = await sharp(buf).metadata();
    const wide = await sharp(buf).resize({ width: 2560, withoutEnlargement: true }).webp({ quality: 91, effort: 5 }).toFile(path.join(out, name + '.webp'));
    // Phones: the picture fills the top part and fades to black, so the words never cover the astronaut.
    const part = o.full ? 1 : 0.7, w = Math.min(b.width, Math.round(b.height * 2 / 3 / part)), left = Math.round(Math.max(0, Math.min(b.width - w, (o.tallx ?? x) * b.width - w / 2)));
    const tall = await sharp(buf).extract({ left, top: 0, width: w, height: b.height }).resize(1200, Math.round(1800 * part)).extend({ bottom: 1800 - Math.round(1800 * part), background: '#000' }).composite(o.full ? [] : [{ input: Buffer.from('<svg width="1200" height="1800"><defs><linearGradient id="g" x2="0" y2="1"><stop offset=".52" stop-opacity="0"/><stop offset=".695"/></linearGradient></defs><rect width="1200" height="1800" fill="url(#g)"/></svg>') }]).webp({ quality: 86, effort: 5 }).toFile(path.join(out, name + '-tall.webp'));
    console.log(name, `${wide.width}x${wide.height} ${(wide.size / 1024).toFixed(0)} KB, tall ${(tall.size / 1024).toFixed(0)} KB`);
  }
})();
