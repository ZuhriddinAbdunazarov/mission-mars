/* Small vector drawings used by the activities. */
const c = (x, y, r, fill, more = '') => `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" ${more}/>`;
const rect = (x, y, w, h, fill, rx = 0, more = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${rx}" fill="${fill}" ${more}/>`;
const p = (d, fill, more = '') => `<path d="${d}" fill="${fill}" ${more}/>`;
const line = (d, stroke, w = 3, more = '') => `<path d="${d}" fill="none" stroke="${stroke}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${more}/>`;
const g = (x, y, s, inside, more = '') => `<g transform="translate(${x} ${y}) scale(${s})" ${more}>${inside}</g>`;

const rover = (body = '#fff1dc', trim = '#e8622c') => `
  ${p('M-92 -34h116l34 -44h44l26 44v30h-220z', body)}${p('M66 -70h30l18 32h-58z', '#2b4a66')}${rect(-92, -22, 222, 8, trim)}
  ${[-62, 2, 88].map(x => c(x, 0, 25, '#2c2130') + c(x, 0, 10, '#8a7a80')).join('')}${line('M-70 -34v-40', body, 5)}${c(-70, -78, 6, '#ffd073')}`;
const plant = (s, a, b) => g(0, 0, s, `${line('M0 0C-4 -40 4 -70 0 -112', a, 6)}${[[-1, -30], [1, -48], [-1, -70], [1, -86], [0, -112]].map(([k, y]) => k ? p(`M0 ${y}C${k * 16} ${y - 26} ${k * 48} ${y - 24} ${k * 56} ${y - 2}C${k * 36} ${y + 12} ${k * 14} ${y + 10} 0 ${y}Z`, b) : c(0, y, 9, '#f6d6ff')).join('')}`);
const rocket = () => `${p('M0 -230C40 -190 46 -130 46 -70V40H-46V-70C-46 -130 -40 -190 0 -230Z', '#fff3df')}${p('M0 -230C18 -212 30 -190 37 -164H-37C-30 -190 -18 -212 0 -230Z', '#ea5a2d')}
  ${rect(-46, -20, 92, 16, '#ea5a2d')}${c(0, -100, 19, '#31506f')}${c(0, -100, 19, 'none', 'stroke="#d9b98f" stroke-width="6"')}${p('M-46 -6L-88 62V80L-46 44Z', '#c8421f')}${p('M46 -6L88 62V80L46 44Z', '#c8421f')}${p('M-26 40H26L36 64H-36Z', '#4a3140')}`;
module.exports = { rover, plant, rocket };
