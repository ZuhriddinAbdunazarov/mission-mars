/* Makes the pictures used by the activities and by the flight map.
   node Book/web/tools/toy_photos.js
   It only reads the original pictures. Everything is written to Book/web/assets/toys. */
const path = require('node:path'), fs = require('node:fs');
const sharp = require('../../../Site/tools/node_modules/sharp');
const repo = path.resolve(__dirname, '../../..'), res = path.join(repo, 'MissionMars/Assets/_Project/Resources'), out = path.resolve(__dirname, '../assets/toys');
const big = { limitInputPixels: false };
const cut = (file, [left, top, width, height], w, name, q = 86) => sharp(path.join(repo, file), big).extract({ left, top, width, height }).resize({ width: w, withoutEnlargement: true }).webp({ quality: q, effort: 5 }).toFile(path.join(out, name + '.webp')).then(r => console.log(name, r.width + 'x' + r.height, Math.round(r.size / 1024) + ' KB'));
const disc = n => Buffer.from(`<svg width="${n}" height="${n}"><circle cx="${n / 2}" cy="${n / 2}" r="${n / 2 - 1}" fill="#fff"/></svg>`);

/* NASA's flat map of Earth, wrapped on a ball and seen from above (lat, lon). */
async function earth(n, lat0, lon0) {
  const { data, info } = await sharp(path.join(res, 'Tex/Earth_HD.jpg')).removeAlpha().raw().toBuffer({ resolveWithObject: true });
  const px = Buffer.alloc(n * n * 3), r = n / 2, a = lat0 * Math.PI / 180;
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
    const x = (i + .5 - r) / r, y = (r - j - .5) / r, d = x * x + y * y; if (d > 1) continue;
    const z = Math.sqrt(1 - d), lat = Math.asin(y * Math.cos(a) + z * Math.sin(a)), lon = lon0 * Math.PI / 180 + Math.atan2(x, z * Math.cos(a) - y * Math.sin(a));
    const u = ((Math.floor((lon / Math.PI / 2 + .5) * info.width) % info.width) + info.width) % info.width, v = Math.min(info.height - 1, Math.floor((.5 - lat / Math.PI) * info.height));
    const light = Math.min(1.25, .28 + 1.1 * Math.max(0, z * .75 - x * .45 + y * .35));
    for (let c = 0; c < 3; c++) px[(j * n + i) * 3 + c] = Math.min(255, data[(v * info.width + u) * info.channels + c] * light);
  }
  return sharp(px, { raw: { width: n, height: n, channels: 3 } }).png().toBuffer();
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  // real photos (NASA)
  await cut('Book/img/PIA24203.jpg', [120, 60, 1600, 1000], 1600, 'moxie');
  await cut('MissionMars/Assets/_Project/Resources/Atlas/PIA00422.jpg', [1500, 0, 5114, 3196], 2000, 'canyon');
  await cut('MissionMars/Assets/_Project/Resources/Atlas/PIA00422.jpg', [3600, 640, 1600, 1000], 1600, 'canyon-near');
  // realistic pictures made by the team with AI
  await cut('Site/img/data_ice.jpg', [0, 0, 1600, 900], 1600, 'ice', 90);
  await cut('Site/img/hero.jpg', [840, 40, 1080, 675], 1080, 'rocket', 92);
  await cut('Site/img/home.jpg', [0, 20, 1200, 750], 1200, 'launch', 92);
  // a photo of red rock: the dust on the panel
  await cut('MissionMars/Assets/_Project/Resources/Tex/mars_rock_diff.jpg', [0, 0, 2048, 1365], 1100, 'dust', 80);
  // balls for the flight map
  const ball = async (buf, n, name) => { await sharp(await sharp(buf).resize(n, n).png().toBuffer()).composite([{ input: disc(n), blend: 'dest-in' }]).webp({ quality: 90 }).toFile(path.join(out, name + '.webp')); console.log(name); };
  await ball(await earth(900, 22, 62), 220, 'earth');
  const m = await sharp(path.join(repo, 'Book/img/PIA00407.jpg')).trim({ threshold: 24 }).png().toBuffer(); await ball(m, 200, 'mars');
  const sun = await sharp(path.join(repo, 'Site/img/data_donki.jpg')).extract({ left: 1120, top: 180, width: 470, height: 470 }).resize(300).composite([{ input: Buffer.from('<svg width="300" height="300"><defs><radialGradient id="g"><stop offset=".55" stop-color="#fff"/><stop offset="1" stop-color="#b54a10"/></radialGradient></defs><rect width="300" height="300" fill="url(#g)"/></svg>'), blend: 'multiply' }]).png().toBuffer(); await ball(sun, 300, 'sun');
})();
