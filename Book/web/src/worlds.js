/* Paper-cut landscapes. Each world is a list of SVG layers from far to near.
   `pan` says how far a layer slides while the book moves: 0 stays still, 1 is nearest.
   Everything is vector art, so it stays sharp on any screen. */
const W = 2400, H = 900;

function rng(seed) { let s = seed * 7919 % 2147483647; return () => (s = s * 16807 % 2147483647) / 2147483647; }
const f = n => n.toFixed(1);

/* Rounded dunes */
function dunes(seed, y, amp, count = 7) {
  const r = rng(seed), step = W / count, pts = [];
  for (let i = -1; i <= count + 1; i++) pts.push([i * step + (r() - .5) * step * .4, y + (r() - .5) * 2 * amp]);
  let d = `M${f(pts[0][0])} ${f(pts[0][1])}`;
  for (let i = 1; i < pts.length - 1; i++) {
    const [x, v] = pts[i], [nx, nv] = pts[i + 1];
    d += `Q${f(x)} ${f(v)} ${f((x + nx) / 2)} ${f((v + nv) / 2)}`;
  }
  return d;
}
/* Flat-topped Mars mesas with slightly broken edges */
function mesas(seed, y, amp, wide = 260) {
  const r = rng(seed); let x = -60, level = y, d = `M-60 ${f(level)}`;
  while (x < W + 60) {
    const run = wide * (.45 + r()), next = y - amp + r() * amp * 2, slope = 26 + r() * 50;
    const bits = 3;
    for (let i = 1; i <= bits; i++) d += `L${f(x + run * i / bits)} ${f(level + (r() - .5) * 9)}`;
    x += run;
    const mid = level + (next - level) * .55;
    d += `L${f(x + slope * .35)} ${f(mid)}L${f(x + slope * .6)} ${f(mid + 5)}L${f(x + slope)} ${f(next)}`;
    x += slope; level = next;
  }
  return d;
}
const close = (d, h = H) => `${d}L${W + 80} ${h + 20}L-80 ${h + 20}Z`;
const land = (d, fill, h) => `<path d="${close(d, h)}" fill="${fill}"/><path d="${d}" fill="none" stroke="#fff" stroke-opacity=".16" stroke-width="3"/>`;
const c = (x, y, r, fill, more = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" ${more}/>`;
const rect = (x, y, w, h, fill, rx = 0, more = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${rx}" fill="${fill}" ${more}/>`;
const p = (d, fill, more = '') => `<path d="${d}" fill="${fill}" ${more}/>`;
const line = (d, stroke, w = 3, more = '') => `<path d="${d}" fill="none" stroke="${stroke}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${more}/>`;
const g = (x, y, s, inside, more = '') => `<g transform="translate(${x} ${y}) scale(${s})" ${more}>${inside}</g>`;
function stars(seed, n, h = 560) { const r = rng(seed); let o = ''; for (let i = 0; i < n; i++) o += c(f(r() * W), f(r() * h), f(.8 + r() * 2), '#fff', `opacity="${f(.35 + r() * .6)}"`); return o; }
function pebbles(seed, n, y, spread, fill) { const r = rng(seed); let o = ''; for (let i = 0; i < n; i++) { const s = 5 + r() * 16, x = r() * W, v = y + r() * spread; o += p(`M${f(x - s)} ${f(v)}Q${f(x - s * .8)} ${f(v - s * .9)} ${f(x)} ${f(v - s)}Q${f(x + s)} ${f(v - s * .7)} ${f(x + s * 1.1)} ${f(v)}Z`, fill); } return o; }

/* ---------- things that stand in the landscapes ---------- */
const rover = (body = '#fff1dc', trim = '#e8622c') => `
  ${p('M-92 -34h116l34 -44h44l26 44v30h-220z', body)}${p('M66 -70h30l18 32h-58z', '#2b4a66')}${rect(-92, -22, 222, 8, trim)}
  ${[-62, 2, 88].map(x => c(x, 0, 25, '#2c2130') + c(x, 0, 10, '#8a7a80')).join('')}${line('M-70 -34v-40', body, 5)}${c(-70, -78, 6, '#ffd073')}`;
const dome = (w, fill, glow, rib) => `${p(`M${-w} 0A${w} ${w * .86} 0 0 1 ${w} 0Z`, fill)}${p(`M${-w * .62} 0A${w * .62} ${w * .6} 0 0 1 ${w * .62} 0Z`, glow)}
  ${line(`M${-w * .55} ${-w * .6}L0 0L${w * .55} ${-w * .6}M0 ${-w * .86}V0M${-w * .88} ${-w * .36}H${w * .88}`, rib, 3, 'opacity=".5"')}${rect(-w * 1.06, -12, w * 2.12, 14, rib, 4)}`;
const panel = () => `${line('M0 0V-52M-34 0H34', '#4a3140', 9)}${p('M-92 -38L-52 -122H104L64 -38Z', '#f9e7c5')}${p('M-82 -44L-47 -116H93L58 -44Z', '#2e5f9e')}${line('M-64 -80H76M-35 -44L0 -116M12 -44L47 -116', '#8db9e6', 2.5)}`;
const door = () => `
  ${p('M-190 60C-150 -120 -60 -186 20 -186C130 -186 210 -80 260 60Z', '#7d2420')}${p('M-190 60C-150 -120 -60 -186 20 -186C130 -186 210 -80 260 60', 'none', 'stroke="#fff" stroke-opacity=".2" stroke-width="3"')}
  ${p('M-64 60V-52L-36 -84H76L104 -52V60Z', '#e9d7bd')}${p('M-46 60V-42L-24 -66H64L86 -42V60Z', '#f2b632')}
  <clipPath id="doorclip"><path d="M-46 60V-42L-24 -66H64L86 -42V60Z"/></clipPath>
  <g clip-path="url(#doorclip)">${[-80, -34, 12, 58].map(x => p(`M${x} 70L${x + 70} -80H${x + 94}L${x + 24} 70Z`, '#3a1c2b')).join('')}</g>
  ${line('M20 -66V60', '#3a1c2b', 4)}${c(-55, -70, 8, '#ffe38a')}${c(95, -70, 8, '#ffe38a')}${line('M150 -100V-170M150 -170L176 -186M150 -156L126 -172', '#4a1b2b', 5)}`;
const plant = (s, a, b) => g(0, 0, s, `${line('M0 0C-4 -40 4 -70 0 -112', a, 6)}${[[-1, -30], [1, -48], [-1, -70], [1, -86], [0, -112]].map(([k, y]) => k ? p(`M0 ${y}C${k * 16} ${y - 26} ${k * 48} ${y - 24} ${k * 56} ${y - 2}C${k * 36} ${y + 12} ${k * 14} ${y + 10} 0 ${y}Z`, b) : c(0, y, 9, '#f6d6ff')).join('')}`);
const rocket = () => `${p('M0 -230C40 -190 46 -130 46 -70V40H-46V-70C-46 -130 -40 -190 0 -230Z', '#fff3df')}${p('M0 -230C18 -212 30 -190 37 -164H-37C-30 -190 -18 -212 0 -230Z', '#ea5a2d')}
  ${rect(-46, -20, 92, 16, '#ea5a2d')}${c(0, -100, 19, '#31506f')}${c(0, -100, 19, 'none', 'stroke="#d9b98f" stroke-width="6"')}${p('M-46 -6L-88 62V80L-46 44Z', '#c8421f')}${p('M46 -6L88 62V80L46 44Z', '#c8421f')}${p('M-26 40H26L36 64H-36Z', '#4a3140')}`;
const crystal = (x, y, s, a, b) => g(x, y, s, `${p('M-40 0L-22 -120L6 -150L30 -96L42 0Z', a)}${p('M6 -150L30 -96L42 0H4Z', b)}${line('M6 -150L4 0', '#fff', 2, 'opacity=".5"')}`);
const cloud = (x, y, s, fill) => g(x, y, s, `${c(-90, 0, 52, fill)}${c(-34, -28, 66, fill)}${c(36, -18, 60, fill)}${c(92, 4, 46, fill)}${rect(-128, 0, 256, 50, fill, 25)}`);

/* ---------- the eight worlds ---------- */
const worlds = {
  storm: {
    ink: 'light', sky: 'linear-gradient(#4a0f2c, #a81f24 38%, #ee6a28 70%, #ffb44d)', ground: '#2b1027',
    layers: [
      { pan: .05, svg: `${c(1480, 560, 150, '#ffd36a')}${c(1480, 560, 205, '#ffc04d', 'opacity=".28"')}
        ${['M-60 300C300 170 520 360 880 240S1480 60 1780 190S2240 260 2460 110', 'M-60 400C260 320 560 470 900 350S1420 220 1760 320S2200 400 2460 260', 'M-60 180C240 90 560 220 820 120S1500 -10 1840 90S2260 130 2460 20'].map((d, i) => line(d, ['#ff9a3c', '#ffcf6b', '#f2552c'][i], [34, 16, 46][i], `opacity="${[.55, .75, .5][i]}" class="ribbon r${i}"`)).join('')}` },
      { pan: .18, svg: land(mesas(3, 610, 60, 240), '#c43a25') },
      { pan: .36, svg: land(dunes(5, 690, 34), '#96241f') + g(1700, 690, 1.15, rover('#f7d9bb', '#e8622c')) },
      { pan: .6, svg: land(dunes(8, 752, 22), '#6d1b23') + g(1290, 742, 1.35, door()) },
      { pan: 1, svg: land(dunes(13, 838, 26, 9), '#2b1027') + pebbles(4, 26, 850, 40, '#4a1b34') }
    ]
  },
  power: {
    ink: 'dark', sky: 'linear-gradient(#f3a94a, #f9cd73 45%, #ffe9b5)', ground: '#5b2a30',
    layers: [
      { pan: .05, svg: `${c(1650, 250, 62, '#fffdf0')}${c(1650, 250, 104, '#fff7d6', 'opacity=".5"')}${[[300, 330, 1500], [900, 400, 1200], [100, 470, 2000]].map(([x, y, w], i) => line(`M${x} ${y}q${w / 4} ${-30 + i * 16} ${w / 2} 0t${w / 2} 0`, '#e98f3c', 12, 'opacity=".35" class="ribbon"')).join('')}` },
      { pan: .16, svg: land(mesas(21, 560, 56, 300), '#eda055') },
      { pan: .32, svg: land(dunes(24, 640, 28), '#da7a3c') + [1100, 1290, 1480, 1670, 1860].map((x, i) => g(x, 654 + i % 2 * 8, .72, panel())).join('') },
      { pan: .58, svg: land(dunes(27, 728, 20), '#b4532f') + [960, 1250, 1540, 1830, 2120].map((x, i) => g(x, 752 - i % 2 * 12, 1.2, panel())).join('') },
      { pan: 1, svg: land(dunes(31, 834, 24, 8), '#5b2a30') + line('M-40 866C420 830 700 900 1180 862S1960 880 2440 846', '#ffb03a', 9) + pebbles(9, 22, 850, 40, '#7d3d38') }
    ]
  },
  air: {
    ink: 'dark', sky: 'linear-gradient(#58b9bd, #9fdcd2 48%, #f9e9d2)', ground: '#4d2440',
    layers: [
      { pan: .05, svg: `${cloud(1500, 250, .9, '#c9efe6')}${cloud(700, 380, .6, '#bce8df')}${cloud(2100, 330, .7, '#d8f3ea')}` },
      { pan: .16, svg: land(mesas(41, 590, 64, 250), '#f0b194') },
      { pan: .34, svg: land(dunes(44, 670, 22), '#e08465') + g(1260, 672, .98, dome(150, '#fff6e6', '#ffd98a', '#8f6f70')) + g(1580, 676, .8, dome(110, '#fff6e6', '#9ee3d8', '#8f6f70')) + line('M1410 660H1494', '#8f6f70', 14) + line('M1790 676V560M1762 586L1790 560L1818 586', '#8f6f70', 6) },
      { pan: .6, svg: land(dunes(47, 752, 20), '#bb5547') + g(1080, 748, 1.35, rover()) + g(868, 742, 1.35, `${rect(-70, -40, 110, 34, '#fff1dc', 5)}${rect(-58, -86, 42, 46, '#e7b33f', 5)}${rect(-8, -78, 40, 38, '#74cfd2', 5)}${c(-36, 0, 21, '#2c2130')}${c(14, 0, 21, '#2c2130')}${line('M40 -20H76', '#2c2130', 6)}`) + [[1300, 560, 30], [1380, 480, 20], [1330, 400, 13], [1450, 530, 12], [1220, 470, 16]].map(([x, y, r], i) => c(x, y, r, 'none', `stroke="#fff" stroke-width="5" class="bubble b${i}"`)).join('') },
      { pan: 1, svg: land(dunes(52, 842, 24, 8), '#4d2440') + pebbles(12, 24, 852, 40, '#73355a') }
    ]
  },
  ice: {
    ink: 'light', tall: true, sky: 'linear-gradient(#173a63, #3f6d92 22%, #d98f78 41%, #17294d 46%, #071531)', ground: '#050d22',
    layers: [
      { pan: .06, svg: stars(61, 60, 420) + land(mesas(62, 640, 50, 280), '#b8604c', 900) },
      { pan: .2, svg: `${p(`${dunes(63, 1180, 60, 6)}L2480 1840L-80 1840Z`, '#12346a')}${[...Array(11)].map((_, i) => crystal(90 + i * 225, 1800, 1.5 + (i * 37 % 10) / 7, '#2a73b8', '#3f96d3')).join('')}` },
      { pan: .42, svg: `${p(`${dunes(66, 742, 22, 8)}L2480 1120C2200 1190 1960 1050 1700 1130S1200 1230 900 1120S320 1060 -80 1170Z`, '#8e3a2e')}
        ${p('M-80 900C400 860 800 950 1300 890S2100 880 2480 920V1010C2100 960 1700 1030 1300 980S500 940 -80 1010Z', '#a9492f')}${p('M-80 1040C400 1000 900 1090 1300 1040S2000 1010 2480 1060V1120C2200 1190 1960 1050 1700 1130S1200 1230 900 1120S320 1060 -80 1170Z', '#5f2730')}
        ${rect(1392, 735, 76, 420, '#0a1a3a')}${line('M1430 560V1500', '#e8b24a', 5)}${g(1430, 742, 1.15, `${line('M-70 0L-18 -190H18L70 0M-52 -66H52M-36 -124H36M-52 -66L36 -124M52 -66L-36 -124', '#f0c35c', 9)}${c(0, -196, 22, 'none', 'stroke="#f0c35c" stroke-width="9"')}`)}
        ${g(1430, 1480, 1.1, `${rect(-56, -120, 112, 130, '#f0b53c', 6)}${rect(-42, -104, 84, 66, '#16345f', 4)}${c(0, -72, 20, '#fff4dd')}${c(0, -72, 12, '#d98a2c')}${line('M-42 -30H42M-42 -12H42', '#8c5a1f', 5)}`)}` },
      { pan: .62, svg: [...Array(9)].map((_, i) => crystal(40 + i * 290, 1815, 1.1 + (i * 53 % 10) / 6, '#5fc6ea', '#a6ecff')).join('') },
      { pan: 1, svg: `${p('M-80 1180C40 1250 20 1500 150 1620S520 1700 760 1730S1500 1770 1800 1720S2260 1640 2320 1480S2400 1240 2480 1180V1840H-80Z', '#050d22')}` }
    ]
  },
  food: {
    ink: 'light', sky: 'linear-gradient(#131540, #2b2566 45%, #6b3f8f 78%, #b9609a)', ground: '#150f33',
    layers: [
      { pan: .05, svg: stars(71, 110) + c(1960, 190, 44, '#e9dcc9') + c(1944, 180, 9, '#cdbca9') + c(1972, 204, 6, '#cdbca9') + c(1760, 120, 18, '#d9cbbb') },
      { pan: .16, svg: land(mesas(72, 600, 58, 270), '#4a3580') },
      { pan: .36, svg: land(dunes(74, 688, 22), '#352763') + g(1560, 700, 1, `${p('M-420 0V-110C-420 -300 -240 -380 0 -380S420 -300 420 -110V0Z', '#ff9ad0')}${p('M-420 0V-110C-420 -300 -240 -380 0 -380S420 -300 420 -110V0Z', '#ffd7ee', 'opacity=".35"')}
        ${[-280, 0, 280].map(x => rect(x - 70, -286 + Math.abs(x) * .2, 140, 18, '#ff4fa8', 9) + p(`M${x - 62} ${-268 + Math.abs(x) * .2}h124l50 220h-224z`, '#fff', 'opacity=".28"')).join('')}
        ${[-350, -250, -150, -50, 50, 150, 250, 350].map((x, i) => g(x, -34, 1.2 + i % 3 * .16, plant(1, '#1f6b4a', i % 2 ? '#2f9a62' : '#3bb274'))).join('')}${rect(-404, -40, 808, 40, '#6b2c4d', 6)}
        ${line('M-420 0V-110C-420 -300 -240 -380 0 -380S420 -300 420 -110V0M-210 0V-346M210 0V-346M0 0V-380M-420 -120H420', '#fff0f8', 8)}${[-404, 404].map(x => c(x, -126, 10, '#dff6ff')).join('')}`) },
      { pan: .62, svg: land(dunes(77, 776, 20), '#231a4d') },
      { pan: 1, svg: land(dunes(79, 846, 22, 9), '#150f33') + pebbles(15, 22, 856, 36, '#2d2460') }
    ]
  },
  canyon: {
    ink: 'dark', tall: true, sky: 'linear-gradient(#f5b08d, #fbd8b4 24%, #f4b295 42%, #7a3a58 70%, #3a1b40)', ground: '#24102c',
    layers: [
      { pan: .05, svg: c(1500, 300, 78, '#fff3d8') + land(mesas(81, 620, 40, 320), '#eda27c', 1800) },
      { pan: .16, svg: strata(83, 760, 70, '#d97a55', ['#e58e66', '#c96a4b', '#eda27c'], 1800, 'a') },
      { pan: .32, svg: strata(86, 1010, 80, '#b5543f', ['#c5634b', '#9c4439', '#d77b5c'], 1800, 'b') },
      { pan: .54, svg: strata(89, 1290, 80, '#863648', ['#964350', '#742c43', '#a8525a'], 1800, 'c') },
      { pan: .72, svg: strata(92, 1570, 46, '#55234a', ['#642c54', '#481c41'], 1800, 'd') + g(1380, 1590, 1.2, rover()) },
      { pan: 1, svg: land(dunes(95, 1728, 24, 8), '#24102c', 1800) + pebbles(18, 26, 1740, 46, '#43204a') }
    ]
  },
  crater: {
    ink: 'dark', sky: 'linear-gradient(#c9b4e6, #e6cfe6 46%, #f8d9c4)', ground: '#3d2757',
    layers: [
      { pan: .05, svg: cloud(600, 240, .6, '#e9dcf3') + cloud(1900, 200, .8, '#eadcf2') },
      { pan: .16, svg: land(mesas(101, 400, 40, 330), '#c795c4') },
      { pan: .3, svg: `${land(dunes(103, 470, 20), '#b27ab0')}<g transform="translate(1400 690)"><ellipse rx="560" ry="232" fill="#8f5a97"/><ellipse rx="540" ry="212" cy="-4" fill="#e0a08f"/><ellipse rx="486" ry="176" cy="12" fill="#a9658f"/><ellipse rx="462" ry="158" cy="20" fill="#d58c88"/>
        ${[[-168, -34], [168, -34]].map(([x, y]) => `<g transform="translate(${x} ${y})">${p('M-74 34C-50 -30 -20 -52 6 -52S56 -26 76 34Z', '#8a4f80')}${p('M6 -52C34 -52 56 -26 76 34H18Z', '#6f3d70')}</g>`).join('')}
        ${line('M-250 62C-190 138 -90 160 0 160S190 138 250 62', '#6f3d70', 30)}${line('M-250 54C-190 130 -90 152 0 152S190 130 250 54', '#9a5a86', 20)}</g>` },
      { pan: .62, svg: land(dunes(107, 806, 14), '#6b4381') + g(760, 800, 1.1, rover()) },
      { pan: 1, svg: land(dunes(109, 862, 18, 9), '#3d2757') + pebbles(21, 24, 866, 30, '#5b3c78') }
    ]
  },
  rocket: {
    ink: 'light', sky: 'linear-gradient(#0c1238, #233070 40%, #b4506f 72%, #ff9d6a)', ground: '#1d0f2c',
    layers: [
      { pan: .04, svg: stars(111, 120, 520) + c(520, 170, 6, '#8fd0ff') + c(520, 170, 14, '#8fd0ff', 'opacity=".25"') },
      { pan: .16, svg: land(mesas(112, 640, 50, 280), '#8a3b5a') },
      { pan: .34, svg: land(dunes(114, 712, 20), '#652a4c') + g(1830, 716, .9, dome(150, '#f3d6c4', '#ffce7a', '#5b3048')) + line('M1690 706H1620', '#f3d6c4', 12) },
      { pan: .5, cls: 'liftoff', svg: `<g class="ship"><g transform="translate(1330 676) scale(1.35)"><g class="flame">${p('M-30 60C-44 130 -18 190 0 260C18 190 44 130 30 60Z', '#ffb13d')}${p('M-16 60C-22 108 -8 146 0 186C8 146 22 108 16 60Z', '#fff3c4')}</g>${rocket()}</g></g>` },
      { pan: .5, svg: `${land(dunes(116, 786, 14), '#451d3c')}${rect(1190, 762, 280, 34, '#2a1430', 6)}${line('M1510 780V360M1550 780V360M1510 360H1290M1510 780L1550 700L1510 620L1550 540L1510 460L1550 380M1300 360V404', '#f0b53c', 9)}<g class="smoke">${cloud(1190, 800, 1.1, '#f7d9c4')}${cloud(1480, 806, 1.2, '#f0c8b4')}${cloud(1330, 830, 1.5, '#fff0e0')}</g>` },
      { pan: 1, svg: land(dunes(119, 850, 20, 9), '#1d0f2c') + pebbles(24, 24, 858, 34, '#3a2048') }
    ]
  }
};
function strata(seed, y, amp, base, bands, h, id) {
  const top = mesas(seed, y, amp, 230), r = rng(seed + 1); let o = '';
  for (let i = 0, v = y - amp + 34; i < 9; i++) { const t = 12 + r() * 20; o += `<path d="${dunes(seed + i + 2, v, 7, 9)}" fill="none" stroke="${bands[i % bands.length]}" stroke-width="${f(t)}"/>`; v += 30 + r() * 22; }
  return `<clipPath id="st${id}"><path d="${close(top, h)}"/></clipPath><path d="${close(top, h)}" fill="${base}"/><g clip-path="url(#st${id})">${o}</g><path d="${top}" fill="none" stroke="#fff" stroke-opacity=".22" stroke-width="4"/>`;
}

/* Skylines for the names of Mars, 1600 x 340 */
const sky = (inside) => `<svg viewBox="0 0 1600 340" preserveAspectRatio="xMidYMax slice" aria-hidden="true">${inside}</svg>`;
const col = (x, y, h, fill) => rect(x, y, 16, h, fill) + rect(x - 5, y - 8, 26, 9, fill) + rect(x - 5, y + h - 4, 26, 9, fill);
const arch = (x, n, y, h, w, fill, hole) => rect(x, y, n * w + 14, h, fill) + [...Array(n)].map((_, i) => p(`M${x + 14 + i * w} ${y + h}V${y + w * .6}A${(w - 14) / 2} ${(w - 14) / 2} 0 0 1 ${x + i * w + w} ${y + w * .6}V${y + h}Z`, hole)).join('');
const sDome = (x, y, w, turq) => `${rect(x - w * .62, y, w * 1.24, 150, '#163a5f')}${rect(x - w * .5, y - 42, w, 46, '#1e5277')}${p(`M${x - w * .56} ${y - 40}C${x - w * .72} ${y - 40 - w * .7} ${x - w * .2} ${y - 60 - w * .95} ${x} ${y - 78 - w * 1.05}C${x + w * .2} ${y - 60 - w * .95} ${x + w * .72} ${y - 40 - w * .7} ${x + w * .56} ${y - 40}Z`, turq)}${[-.32, -.11, .11, .32].map(k => line(`M${x + w * k * 1.4} ${y - 44}C${x + w * k * 1.8} ${y - 44 - w * .6} ${x + w * k * .6} ${y - 60 - w * .85} ${x} ${y - 76 - w}`, '#0e6f86', 3)).join('')}`;
const skylines = [
  sky(`${p('M760 340L1010 70L1260 340Z', '#3b2350')}${p('M1010 70L1260 340H1060Z', '#2a1840')}${p('M1110 340L1290 150L1470 340Z', '#4a2c5e')}${p('M1290 150L1470 340H1330Z', '#35204a')}${p('M560 340L690 210L820 340Z', '#4a2c5e')}${p('M690 210L820 340H724Z', '#35204a')}${rect(0, 322, 1600, 30, '#20102f')}${[[180, 1], [250, .8], [1500, .9]].map(([x, s]) => g(x, 326, s, `${line('M0 0C8 -50 4 -90 12 -130', '#20102f', 9)}${[-70, -35, 0, 35, 70].map(a => `<path d="M12 -130q34 -22 62 14q-34 -14 -62 -14z" fill="#20102f" transform="rotate(${a * 2.1} 12 -130)"/>`).join('')}`)).join('')}`),
  sky(`${p('M0 340V290C260 250 420 230 620 236H1080C1260 236 1400 270 1600 290V340Z', '#20214a')}${p('M610 128L850 52L1090 128Z', '#4b4f86')}${rect(622, 128, 456, 18, '#5b5f98')}${[...Array(9)].map((_, i) => col(638 + i * 51, 152, 70, '#5b5f98')).join('')}${rect(606, 222, 488, 16, '#4b4f86')}${[[250, 300, 1], [300, 306, .8], [1340, 300, 1.1]].map(([x, y, s]) => g(x, y, s, p('M0 0C-20 -40 -16 -110 0 -150C16 -110 20 -40 0 0Z', '#15163a'))).join('')}`),
  sky(`${arch(420, 12, 150, 70, 64, '#5a3050', '#1b1440')}${arch(420, 12, 226, 114, 64, '#4a2646', '#171038')}${arch(60, 4, 236, 104, 72, '#3a1d3b', '#120c30')}${rect(0, 326, 1600, 20, '#1d0f2a')}${[1310, 1370, 1440].map((x, i) => g(x, 328, 1 - i * .12, `${line('M0 0V-110', '#1d0f2a', 8)}<ellipse cx="0" cy="-124" rx="50" ry="20" fill="#1d0f2a"/><ellipse cx="0" cy="-140" rx="32" ry="14" fill="#1d0f2a"/>`)).join('')}`),
  sky(`${rect(0, 300, 1600, 50, '#0b1d38')}${rect(800, 110, 190, 200, '#1a4468')}${p('M826 310V190C826 150 862 134 895 120C928 134 964 150 964 190V310Z', '#0c2442')}${line('M814 122H976V300M814 300V122', '#2aa3b5', 5)}${rect(764, 70, 28, 240, '#163a5f')}${rect(758, 60, 40, 14, '#2aa3b5')}${rect(998, 70, 28, 240, '#163a5f')}${rect(992, 60, 40, 14, '#2aa3b5')}${sDome(660, 190, 110, '#1fa5b4')}${sDome(1160, 176, 130, '#2bb7c0')}${sDome(470, 226, 70, '#1b8fa4')}${rect(1300, 236, 180, 80, '#143455')}${p('M1318 300A170 170 0 0 1 1470 190L1470 206A154 154 0 0 0 1334 300Z', '#e8c37a')}${line('M1340 300L1420 196M1318 300H1480', '#e8c37a', 3)}`)
];

function layer(l, tall, i) {
  return `<div class="layer${l.cls ? ' ' + l.cls : ''}" data-pan="${l.pan}" style="z-index:${i}"><svg viewBox="0 0 ${W} ${tall ? 1800 : H}" preserveAspectRatio="xMidYMax slice" aria-hidden="true">${l.svg}</svg></div>`;
}
module.exports = {
  worlds, skylines, rover, panel, plant, rocket, door, crystal,
  world(key) { const w = worlds[key]; return `<div class="world${w.tall ? ' tall' : ''}" aria-hidden="true"><div class="sky" style="background:${w.sky}"></div>${w.layers.map((l, i) => layer(l, w.tall, i + 1)).join('')}</div>`; }
};
