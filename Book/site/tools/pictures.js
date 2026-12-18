/* Makes the pictures taken inside the game: node Book/site/tools/pictures.js [wide picture of the book] [tall picture of the book]
   It only reads pictures that already exist. It never opens the game. */
const path = require('node:path'), fs = require('node:fs'), root = path.resolve(__dirname, '../../..'), sharp = require('../../../Site/tools/node_modules/sharp'), out = path.resolve(__dirname, '../assets/game');
const b = { brightness: 1.16, saturation: 1.1 };
const list = { // name: [file, crop [left, top, width, height] from 0 to 1, changes]
  storm: ['Build/BookShotsOut/b0_storm_run.jpg', [.08, .08, .84, .84], b], power: ['Build/BookShotsOut/c1_panels_110.jpg', [0, 0, 1, 1], b], air: ['Build/BookShotsOut/d0_rover_front.jpg', [.14, .14, .78, .78], b],
  ice: ['Build/BookShotsOut/k1_cave_man.jpg', [.1, .1, .9, .9], b], food: ['Build/BookShotsOut/j2_farm_man.jpg', [0, 0, 1, 1], b], rocket: ['Build/BookShotsOut/g1_rocket_60.jpg', [.1, 0, .9, .95], b],
  canyon: ['Book/img/game/canyon_rover.jpg'], crater: ['Book/img/game/crater_drive.jpg'],
  landed: ['Book/img/game/landed.jpg'], card: ['Book/img/game/fact_card.jpg'], drill: ['Book/img/game/sample_drilling.jpg'], crane: ['Book/img/game/pad_crane.jpg'], leave: ['Book/img/game/leave_mars.jpg'], earth: ['Book/img/game/earth_home.jpg']
};
(async () => {
  for (const [name, [file, c, mod]] of Object.entries(list)) {
    let p = sharp(path.join(root, file)); const m = await p.metadata();
    if (c) p = p.extract({ left: Math.round(c[0] * m.width), top: Math.round(c[1] * m.height), width: Math.floor(c[2] * m.width), height: Math.floor(c[3] * m.height) });
    if (mod) p = p.modulate(mod);
    const r = await p.resize({ width: 1920, withoutEnlargement: true }).webp({ quality: 86, effort: 5 }).toFile(path.join(out, name + '.webp')); console.log(name, r.width + 'x' + r.height, Math.round(r.size / 1024) + ' KB');
  }
  await sharp(path.join(root, 'Site/img/land.jpg')).resize({ width: 1600, withoutEnlargement: true }).webp({ quality: 86, effort: 5 }).toFile(path.resolve(out, '../cockpit.webp'));
  const book = process.argv[2]; if (book) {
    await sharp(book).webp({ quality: 88, effort: 5 }).toFile(path.join(out, 'book.webp'));
    await sharp(process.argv[3]).webp({ quality: 86, effort: 5 }).toFile(path.join(out, 'book-tall.webp')); console.log('book');
  }
})();
