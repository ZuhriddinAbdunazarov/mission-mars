/* The visible pixels are the project's game portrait. The silhouette clips away the star field. */
const placements={
 cover:[[57,48,16]],
 storm:[[24,38,16],[70,40,27],null,null,[69,47,23]],
 power:[[27,31,15],null,null,[68,30,16],[17,27,13]],
 air:[[28,34,16],[77,29,17],null,null,[79,33,17]],
 ice:[[73,30,17],[77,32,17],[76,40,17],null,[75,49,19]],
 food:[[77,40,15],null,null,[24,40,16],[20,42,16]],
 canyon:[[54,53,6],[78,30,16],null,[77,27,17],null],
 crater:[null,[77,33,17],[71,38,17],[87,15,12],null],
 rocket:[null,[77,28,17],[40,27,12],null,[89,69,14]]
};
function defs(portrait){
 return `<svg class="sprites" aria-hidden="true" xmlns="http://www.w3.org/2000/svg"><defs><clipPath id="nova-silhouette">
 <path d="M129 246 C129 181 181 127 252 124 C337 117 403 177 422 247 C429 282 409 329 375 349 C329 380 271 380 229 369 C177 356 148 324 139 298 Z"/>
 <path d="M137 250 C112 235 81 235 69 254 C53 280 77 307 105 307 C120 306 134 297 143 285Z M414 258 C434 242 455 239 474 252 C491 264 502 283 494 299 C486 317 463 318 442 309 C429 303 418 292 413 283Z"/>
 <path d="M109 248 Q260 238 425 258 L424 283 Q267 263 109 277Z"/>
 <path d="M240 126 L224 55 227 54 244 126Z"/><circle cx="224" cy="46" r="10"/>
 <ellipse cx="102" cy="317" rx="20" ry="8"/><ellipse cx="457" cy="329" rx="22" ry="9"/>
 </clipPath><symbol id="nova-game-art" viewBox="60 32 440 350"><image href="${portrait}" width="500" height="500" clip-path="url(#nova-silhouette)"/></symbol></defs></svg>`;
}
function sprite(label,cls=''){return `<svg class="${cls}" viewBox="60 32 440 350" role="img" aria-label="${label}"><use href="#nova-game-art" x="60" y="32" width="440" height="350"/></svg>`;}
function inScene(key,index=1){
 const spot=placements[key]?.[index-1];
 if(!spot)return '';
 const [x,y,w]=spot;
 return `<span class="flightbot" style="left:${x}%;top:${y}%;width:${w}%">${sprite('NOVA, the Mission Mars game drone')}</span>`;
}
module.exports={defs,sprite,inScene};

