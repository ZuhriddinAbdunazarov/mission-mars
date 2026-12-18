/* All words of the game website. Short words, for children aged 7 to 12 and for the adults who help them.
   Facts, sources and activities are shared with the book (../build and ../web). */
module.exports = {
  links: {
    play: 'https://missionmars.space/game/',
    home: 'https://missionmars.space/',
    book: 'https://mission-mars-storybook.vercel.app/',
    pdf: 'Mission_Mars_Handbook.pdf',
    code: 'https://github.com/ZuhriddinAbdunazarov/mission-mars'
  },
  // One day on Mars, told by the turning planet: [time of day, title, words]
  day: [
    ['Noon', 'A day on Mars', 'It lasts 24 hours and 37 minutes. Almost like at home.'],
    ['Evening', 'The sunset is blue', 'Fine dust hangs in the air. It makes the sky around the Sun look blue.', ['data/food.webp', 'A real sunset on Mars, seen by NASA’s Curiosity rover']],
    ['Night', '−97 °C', 'NASA’s InSight lander felt nights this cold. Your base must stay warm.'],
    ['Morning', 'Wake up, astronaut', 'A new day on Mars. Your base needs you.']
  ],
  about: [
    ['For', 'Children aged 7 to 12'],
    ['You play', '8 missions, then the flight home'],
    ['Price', 'Free. No account'],
    ['Works in', 'A web browser, on a computer'],
    ['Languages', 'English and Russian'],
    ['Made by', 'Team Noven, Uzbekistan']
  ],
  figures: [['8', 'missions on Mars'], ['3', 'rocket parts to find'], ['6', 'rock samples to bring home']],
  how: [
    ['First', 'Listen', 'NOVA, your robot, tells you what is wrong and why.'],
    ['Then', 'Do', 'Run, clean, drive, drill. You do the work with your own hands.'],
    ['Next', 'Answer', 'One question about what you just did. You can try again.'],
    ['Last', 'Collect', 'Win stars and cards with real NASA photos.']
  ],
  // Pictures taken inside the game: [file, who speaks or where, words, what the picture shows]
  look: [
    ['landed', 'Day 1', 'You land beside your base on Mars.', 'The lander stands on red ground near a rocket tower. NOVA says: Touchdown! Welcome to Mars!'],
    ['card', 'Learn', 'You win cards with real NASA photos.', 'A game card with a NASA photo of Phobos, a moon of Mars, and a question'],
    ['drill', 'Explore', 'You drill the rock yourself.', 'First person view: a drill cuts into bright rock'],
    ['crane', 'Build', 'The crane puts your rocket together.', 'A tall rocket on the launch pad beside a crane'],
    ['leave', 'Launch', 'One lap around Mars. Then you go.', 'A small rocket flies away above the red curve of Mars'],
    ['earth', '7 months later', 'Earth! You are home.', 'The whole Earth fills the screen']
  ],
  flight: [
    ['Wait for the window', 'Earth and Mars race around the Sun. The road between them opens only about every 26 months.'],
    ['Leave Earth', 'Your rocket does not aim at Mars. It aims at the place where Mars is going to be.'],
    ['The long, quiet road', 'For about 7 months you float. Earth becomes a dot.'],
    ['Land on Mars', 'The thin air slows you down. A heat shield keeps you safe. Now your missions begin.']
  ],
  // The missions, in the same order as the game. pic = a picture taken inside the game.
  missions: [
    { key: 'storm', title: 'Solar storm', line: 'A storm from the Sun is coming. Run to the shelter!', steps: ['Run to the shelter.', 'Solve four clues to open the door.', 'Wait under the soil until the storm is over.'], keys: ['W A S D', 'walk', 'Shift', 'run', 'E', 'open'], win: 'Up to 3 stars', pic: 'storm', show: 'The astronaut runs to the storm shelter in a red hill' },
    { key: 'power', title: 'Bring the lights back', line: 'Dust covers the solar panels. Your base is dark.', steps: ['Brush the solar panels clean.', 'Find 5 cable rolls.', 'Connect the shelter, the garden, the ice mine and the rover charger.', 'Hold the main switch. Light!'], keys: ['Mouse', 'brush', 'E', 'use'], win: '2 stars', pic: 'power', show: 'The astronaut stands beside rows of solar panels' },
    { key: 'air', title: 'Make air and water', line: 'Mars air has almost no oxygen. Bring two machines home.', steps: ['Get in the rover.', 'Pick up the oxygen maker and the water maker.', 'Drive back and put both in the shelter.'], keys: ['W A S D', 'drive', 'E', 'pick up'], win: '2 stars', pic: 'air', show: 'The astronaut stands in front of the big rover' },
    { key: 'ice', title: 'Ice under the ground', line: 'There is water on Mars. It is frozen, and it is deep.', steps: ['Find 3 pieces of chain and fix the lift.', 'Ride down into the ice mine.', 'Drill the ice.', 'Melt it, clean it and drink it.'], keys: ['E', 'use', 'H', 'ask NOVA'], win: '3 stars', pic: 'ice', show: 'The astronaut stands in the blue ice mine under a beam of light' },
    { key: 'food', title: 'Food and the night', line: 'Grow your dinner. Then keep the base warm until morning.', steps: ['Turn on the lamps, plant seeds and water them.', 'Pick the food and cook it.', 'Eat.', 'Choose what gets power at night. Then sleep.'], keys: ['E', 'work', 'F', 'eat'], win: '3 stars', pic: 'food', show: 'The astronaut walks between long beds of plants under pink lamps' },
    { key: 'rocket', title: 'Build a rocket', line: 'Your way home lies on Mars, in three pieces.', steps: ['Drive to the 3 beams of light.', 'Answer a question to load each rocket part.', 'Bring the parts to the crane. It builds the rocket.'], keys: ['W A S D', 'drive', 'E', 'use'], win: 'Up to 6 stars', pic: 'rocket', show: 'The astronaut looks at the rocket on its launch pad' },
    { key: 'canyon', title: 'Canyon samples', line: 'While you wait for launch day, scientists need rocks.', steps: ['Drive down the ramp into the canyon.', 'Find the right rock with your scanner.', 'Drill 3 samples and seal them in tubes.'], keys: ['W A S D', 'drive', 'E', 'scan and drill'], win: '3 stars', pic: 'canyon', show: 'The rover drives down between high red canyon walls' },
    { key: 'crater', title: 'Happy Face crater', line: 'From above, this crater smiles.', steps: ['Drive to the Happy Face.', 'Collect 3 more samples.', 'Drive home. Your rocket is ready!'], keys: ['W A S D', 'drive', 'E', 'collect'], win: '3 stars', pic: 'crater', show: 'The rover drives into the crater toward the beams of light' }
  ],
  // Where the game's numbers come from: [NASA source, what it knows, how the game uses it, key in ../build/sources.js]
  nasa: [
    ['DONKI', 'A diary of storms from the Sun. It lists 112 big clouds of hot gas for the 30 days before December 15, 2026.', 'The storm alarm uses real solar flares.', 'donki'],
    ['Curiosity RAD', 'A meter on the Curiosity rover. It measured about 0.7 mSv of radiation a day.', 'Your radiation meter uses this number.', 'rad'],
    ['MOXIE', 'A machine that made 122 grams of oxygen from Mars air.', 'You carry a machine like it into your shelter.', 'moxie'],
    ['SHARAD radar', 'It looks under the ground of Mars, and it found buried ice.', 'You go down and drill that ice.', 'ice'],
    ['InSight', 'A lander that measured the weather. Nights were about −97 °C.', 'The weather on your screen is InSight’s.', 'weather'],
    ['JPL Horizons', 'It knows where the planets are. On December 15, 2026, Mars was 157 million km from Earth.', 'The distance to Earth on your screen is real.', 'horizons']
  ],
  controls: [
    ['W A S D', 'Walk and drive'], ['Mouse', 'Look around'], ['Shift', 'Run'], ['Space', 'Jump. On Mars you jump higher!'], ['E', 'Use, pick up, drive'], ['F', 'Eat'],
    ['H', 'Ask NOVA for help'], ['V', 'See your astronaut'], ['C', 'Your NASA cards'], ['1 to 6', 'Your backpack'], ['Right mouse', 'Look all around you'], ['Esc', 'Pause and settings']
  ]
};
