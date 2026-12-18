/* The words of the website. Chapter titles and speech lines come from Book/build/missions.js. */
module.exports = {
  links: {
    play: 'https://missionmars.space/game/',
    home: 'https://missionmars.space/',
    pdf: 'Mission_Mars_Handbook.pdf'
  },
  // [short menu word] for each chapter
  menu: { storm: 'Storm', power: 'Power', air: 'Air', ice: 'Ice', food: 'Food', canyon: 'Canyon', crater: 'Happy Face', rocket: 'Rocket' },
  // [what people called Mars, where, meaning]
  names: [
    ['Her Desher', 'Ancient Egypt', 'The red one'],
    ['Ares', 'Greece', 'A god of war'],
    ['Mars', 'Rome', 'The name that stayed'],
    ['Mirrikh', 'Samarkand', 'In Arabic and in Uzbek']
  ],
  // NASA Science, Mars facts
  table: [
    ['Width', '6,779 km, about half of Earth'],
    ['One day', '24 hours 37 minutes'],
    ['One year', '687 Earth days'],
    ['Gravity', '38% of Earth. You jump higher!'],
    ['Air', 'Mostly carbon dioxide']
  ],
  flight: [
    ['Wait for the window', 'Earth and I race around the Sun. The road between us opens only about every 26 months.'],
    ['Leave Earth', 'Your rocket does not aim at me. It aims at the place where I am going to be.'],
    ['The long, quiet road', 'For about 7 months you float. You exercise, you fix things, and Earth becomes a dot.'],
    ['Land on me', 'My thin air slows you down. A heat shield keeps you safe. Then: red dust under your boots.']
  ],
  // Mars speaks at the start of each chapter: [voice file id, line]
  mars: {
    storm: ['s21', 'The Sun can be dangerous here. When a solar storm comes, run!'],
    power: ['s22', 'My sunlight is weak, and my dust covers everything.'],
    air: ['s23a', 'You cannot breathe my air. So make your own.'],
    ice: ['s23b', 'My water hides as ice under the ground. Come down and find it.'],
    food: ['s24', 'My nights are colder than any you have known. Grow your garden inside.'],
    canyon: ['s25a', 'My walls remember everything. Come down and read them.'],
    crater: ['s25b', 'From above, I can smile.'],
    rocket: ['s28', 'Find your rocket parts and answer my questions. Then you can go home.']
  },
  // The same facts as the printed book, in shorter words: [words after the number, text]
  facts: {
    storm: ['mSv per day', 'Space is full of radiation. Curiosity measured about this much on Mars each day. “mSv” tells how strongly it acts on your body.'],
    power: ['watt-hours a day', 'Dust covered the InSight lander. Its solar energy fell from about 5,000 in 2018 to about 500 in spring 2022.'],
    air: ['grams of oxygen', 'A machine called MOXIE made this much in all its runs on Mars. At its best, it made 12 grams in one hour.'],
    ice: ['whole Lake Superior', 'Ice is buried in a place called Utopia Planitia. It may hold as much water as Lake Superior on Earth.'],
    food: ['°C at night', 'InSight felt nights about this cold. The weather on Mars changes with the place, the season and the hour.'],
    canyon: ['km long', 'Valles Marineris is about as long as the United States is wide. At its deepest, it is almost four Grand Canyons deep.'],
    crater: ['km across', 'This is about how wide Galle crater is. From inside, you cannot see the whole smile.'],
    rocket: ['months', 'A good time to fly between Earth and Mars comes about this often.']
  },
  inGame: {
    storm: 'Storm warnings use real solar flares from NASA.',
    power: 'Dust on your panels cuts your power. You brush it off.',
    air: 'You bring an oxygen maker like MOXIE to the shelter.',
    ice: 'You go down into a mine and drill the ice yourself.',
    food: 'The weather uses InSight’s real measurements.',
    canyon: 'You drill rock and seal 3 samples, like Perseverance.',
    crater: 'You drive to the Happy Face and see it from above.',
    rocket: 'NASA’s Horizons data tells where Earth and Mars are.'
  },
  // Pictures beside the numbers: [file, what it shows, credit]. Made by tools/photos.js.
  photos: {
    storm: ['data/storm.webp', 'NASA’s Curiosity rover, which measures radiation on Mars', 'Photo: NASA/JPL-Caltech/MSSS'],
    power: ['data/power.webp', 'Mars under dust, June 2018. Black parts were not photographed', 'Photo: NASA/JPL-Caltech/MSSS, PIA22329'],
    air: ['data/air.webp', 'The real MOXIE', 'Photo: NASA/JPL-Caltech, PIA24203'],
    ice: ['data/ice.webp', 'A spacecraft looks for buried ice with radar', 'Artist’s picture, not a photo'],
    food: ['data/food.webp', 'A real sunset on Mars, seen by Curiosity', 'Photo: NASA/JPL-Caltech/MSSS/Texas A&M'],
    canyon: ['data/canyon.webp', 'Valles Marineris, the giant canyon', 'Photo: NASA/JPL-Caltech/USGS, PIA00422'],
    crater: ['data/crater.webp', 'The real Happy Face: Galle crater', 'Photo: NASA/JPL/MSSS, PIA04520'],
    rocket: ['data/rocket.webp', 'A real Moon rocket leaves Earth: Artemis I, 2022', 'Photo: NASA/Joel Kowsky']
  },
  tasks: {
    storm: ['Open the shelter door', 'Answer each clue with one number.'],
    power: ['Brush the panel', 'Rub all the red dust away.'],
    air: ['Run the oxygen maker', 'Hold the button down.'],
    ice: ['Look for ice', 'Move the slider. Go down under the red soil.'],
    food: ['Mix the garden light', 'Turn up the two lamps plants love most.'],
    canyon: ['Go to the bottom', 'Move the slider. Go down into the biggest canyon on Mars.'],
    crater: ['Find the face', 'Move your lamp over the crater. Find two eyes and a smile.'],
    rocket: ['Wait for the window', 'Turn the calendar until the road to Earth opens.']
  },
  clues: ['How many Suns shine on Mars?', 'On how many planets do people live today?', 'How many moons does Mars have?', 'How many shields protect Earth? (Its magnetic field, and its thick air.)'],
  /* Full-screen pictures: which side the words stand on, and what the picture shows.
     The files are made by tools/photos.js. */
  shots: {
    hero: ['centre', 'Mars, photographed by NASA’s Viking spacecraft'],
    storm: ['left part', 'The Sun throws out a solar storm', 'Artist’s picture'],
    power: ['right', 'An astronaut beside the solar panels of the Mars base'],
    air: ['left part', 'The Perseverance rover on the red ground of Mars', 'Artist’s picture'],
    ice: ['left part', 'An astronaut in a blue ice cave, with sunlight falling through a hole', 'Artist’s picture'],
    food: ['left', 'Green plants under pink lights in the Mars greenhouse'],
    canyon: ['right', 'Valles Marineris, the giant canyon of Mars, seen from space', 'Real photo: NASA/JPL-Caltech/USGS'],
    crater: ['left', 'A crater that looks like a smiling face from above'],
    rocket: ['left part', 'The rocket lifts off beside the Mars base', 'Artist’s picture'],
    home: ['left', 'An astronaut waves to you from Mars', 'Artist’s picture']
  }
};
