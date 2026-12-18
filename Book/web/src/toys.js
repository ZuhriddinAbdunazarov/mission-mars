/* The eight small activities (HTML). Only photos, realistic pictures and the paintings: nothing is drawn here.
   What they do is in src/app.js. The pictures in assets/toys are made by tools/toy_photos.js. */
const C = require('../content');
const esc = v => String(v).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const slider = (id, label, max = 100, value = 0) => `<label class="slide" for="${id}"><span>${label}</span><input type="range" id="${id}" min="0" max="${max}" value="${value}"></label>`;
const img = (file, alt, cls = '') => `<img src="assets/${file}.webp" alt="${esc(alt)}"${cls ? ` class="${cls}"` : ''} loading="lazy" decoding="async" draggable="false">`;
const from = words => `<p class="from">${esc(words)}</p>`;
const lock = [1, 1, 2, 2].map((n, i) => (n * 7 + i * 3 + 4) % 10); // checked one clue at a time, never shown
const toys = {
  storm: () => `<div class="toy door"><div class="pic keys"><div class="pad">${img('storm-4', 'A gloved hand reaches for four buttons beside the door')}${[[61, 29.5], [77.3, 28.6], [61, 56], [77.3, 56]].map(([x, y]) => `<b aria-hidden="true" style="left:${x}%;top:${y}%"></b>`).join('')}</div>${img('storm-5', 'The astronaut rests inside the shelter', 'next')}</div>
    <ol class="clues">${C.clues.map((q, i) => `<li><label for="clue${i}">${esc(q)}</label><input id="clue${i}" data-k="${lock[i]}" data-i="${i}" inputmode="numeric" maxlength="1" autocomplete="off" aria-describedby="clue-help"><i class="lamp" aria-hidden="true"></i></li>`).join('')}</ol></div>`,
  power: () => `<div class="toy brush"><div class="pic three rub" tabindex="0" role="button" aria-label="Brush the panel. Press space to brush.">${img('power', 'The astronaut brushes red dust off a blue solar panel', 'under')}<canvas width="1100" height="733"></canvas>${img('power-5', 'The astronaut pulls a red switch and the lamps light up', 'next')}<p class="tag"><b class="read">0%</b><span>Clean</span></p></div></div>`,
  air: () => `<div class="toy maker"><div class="pic">${img('toys/moxie', 'The real MOXIE machine: a gold box with white and silver pipes', 'under')}<p class="tag"><b class="read">0.0</b><span>grams of oxygen</span></p><i class="fill" aria-hidden="true"></i></div><button type="button" class="hold">Hold to make oxygen</button>${from('The real MOXIE. Photo: NASA/JPL-Caltech')}</div>`,
  ice: () => `<div class="toy drill"><div class="pic wide">${img('toys/ice', 'Red ground on Mars with a thick layer of blue ice under it', 'under')}<p class="tag"><span class="read">Red soil</span></p></div>${slider('drill', 'Go down')}${from('Artist’s picture')}</div>`,
  food: () => `<div class="toy lamps"><div class="pic three">${img('food', 'The astronaut picks potatoes in the greenhouse')}<i class="light" aria-hidden="true"></i></div><div class="pair">${slider('lampr', 'Red lamp')}${slider('lampb', 'Blue lamp')}</div></div>`,
  canyon: () => `<div class="toy descend"><div class="pic"><div class="deep">${img('toys/canyon', 'Valles Marineris, the giant canyon of Mars, seen from space')}${img('toys/canyon-near', '', 'near-pic')}</div><p class="tag"><b class="read">0.0</b><span>km deep</span></p><p class="pass">You passed the bottom of the Grand Canyon</p></div>${slider('depth', 'Go down', 70)}${from('Real photo: NASA/JPL-Caltech/USGS')}</div>`,
  crater: () => `<div class="toy torch"><div class="pic three dark">${img('crater', 'A dark crater. Search it with your lamp.')}<div class="shade"></div><button type="button" style="left:36%;top:38%" aria-label="Something is here: the first eye"></button><button type="button" style="left:64%;top:38%" aria-label="Something is here: the second eye"></button><button type="button" class="wide" style="left:49%;top:58%" aria-label="Something is here: the smile"></button></div><p class="read">Found 0 of 3</p></div>`,
  rocket: () => `<div class="toy window"><div class="pic wide">${img('toys/rocket', 'The astronaut waves. The rocket stands ready on Mars', 'under')}${img('toys/launch', 'The rocket lifts off from Mars', 'next')}<p class="tag"><b class="read">0</b><span>months</span></p></div>${slider('months', 'Turn the calendar', 26)}<button type="button" class="go" disabled>Wait for month 26</button>${from('Artist’s pictures')}</div>`
};

/* What each painting shows, for people who cannot see it. */
const altText = {
  storm: ['The astronaut runs to a striped steel door in a hill under an orange sky', 'The astronaut looks up in surprise', 'A yellow shelter door set into a hill of red soil', 'A gloved hand reaches for four buttons beside the door', 'The astronaut rests inside the shelter'],
  power: ['The astronaut brushes red dust off a blue solar panel', 'Rows of solar panels covered with dust', 'A glove wipes dust from a panel', 'The astronaut connects long cables that lead to white domes', 'The astronaut pulls a red switch and lamps light up'],
  air: ['The astronaut sets up a golden machine inside the shelter', 'A big six-wheeled rover with a trailer', 'A golden box called MOXIE', 'The water maker with filters and a tank', 'The astronaut fits a machine into the shelter wall'],
  ice: ['The astronaut drills into glowing blue ice in a cave', 'The astronaut fixes a chain on the winch', 'Riding down in a yellow lift beside blue ice', 'An automatic drill breaks the ice', 'Clean water pours into a glass'],
  food: ['The astronaut picks potatoes under pink lights', 'A glove plants a seed and waters it', 'A basket of potatoes and red peppers', 'The child eats warm puree', 'The child sleeps beside a frosty window'],
  canyon: ['The astronaut and the rover at the edge of a huge canyon', 'The rover drives down a steep slope', 'Stripes of red, orange and cream rock', 'The astronaut holds up a sample tube', 'The rover climbs back to the rim'],
  crater: ['A wide crater with two hills and a curved ridge, like a smiling face', 'The rover drives to the crater', 'The astronaut looks up at the crater wall', 'The astronaut seals a sample tube', 'The rover carries six tubes home'],
  rocket: ['A rocket lifts off as the astronaut watches', 'The rover drives to a light beam', 'A crane lifts the last rocket part', 'The rocket flies over Mars', 'The astronaut sees Earth through a round window']
};

module.exports = { toys, altText };
