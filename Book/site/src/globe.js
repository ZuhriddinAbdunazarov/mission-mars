/* One day on Mars: the scroll moves the camera and the sunlight around a real 3D Mars. Our own code, no library.
   The planet is worked out for every pixel of the screen, so its edge is always sharp.
   Pictures: NASA Viking (assets/globe/photo.webp for the sharp side, map.webp for the rest). Real star places: stars.js. All made by tools/globe.js */
(() => {
  const root = document.documentElement, box = document.querySelector('.orbit'), cv = box && box.querySelector('canvas'); if (!cv) return;
  const calm = !root.classList.contains('move'), clamp = (v, a = 0, b = 1) => Math.min(b, Math.max(a, v)), mix = (a, b, t) => a + (b - a) * t, ease = t => t * t * (3 - 2 * t), rad = Math.PI / 180;
  const beats = [...box.querySelectorAll('.beat')], clock = box.querySelector('.clock b'), gl = cv.getContext('webgl', { antialias: true, alpha: false, powerPreference: 'high-performance' });

  /* ---------- the five stops. x, y = middle of the planet, r = its size (1 = half of the screen height; x: 1 = half of the width)
     lon, lat = the place on Mars in front of you. sun = where the light comes from: [left-right, up-down, how much behind the planet 90..180] ---------- */
  const wide = [
    { x: 0, y: -1.97, r: 1.95, lon: -60, lat: -14, roll: 0, sun: 90, back: 84, hour: 12 },
    { x: .48, y: 0, r: .8, lon: -72, lat: 6, roll: -8, sun: 150, back: 28, hour: 12 },
    { x: .5, y: -.06, r: 1.16, lon: -58, lat: 0, roll: -14, sun: 172, back: 84, hour: 18 },
    { x: .5, y: .04, r: .92, lon: -38, lat: 8, roll: -20, sun: 196, back: 146, hour: 24 },
    { x: 0, y: -2.58, r: 2.4, lon: -52, lat: -8, roll: 0, sun: 90, back: 118, hour: 30 }
  ];
  const tall = [
    { ...wide[0], y: -1.4, r: 1.35 }, { ...wide[1], x: .1, y: .3, r: .36 }, { ...wide[2], x: .5, y: .26, r: .56 }, { ...wide[3], x: .2, y: .32, r: .42 }, { ...wide[4], y: -1.86, r: 1.8 }
  ];

  const N = beats.length; let vw = 0, vh = 0, dpr = 1, soft = -1, on = -1, live = false, seen = true, mx = 0, my = 0, sx = 0, sy = 0, raf = 0;
  const where = () => { const r = box.getBoundingClientRect(); return clamp(-r.top / Math.max(1, r.height - innerHeight)) * (N - 1); };
  // the words: each stop has its own time on the screen
  function words(p) {
    const n = Math.round(p); if (n !== on) { on = n; beats.forEach((b, i) => { b.classList.toggle('on', i === n); b.inert = i !== n; }); }
    const a = Math.floor(p), h = mix(wide[a].hour, wide[Math.min(N - 1, a + 1)].hour, ease(p - a)) % 24 + .002; clock.textContent = String(Math.floor(h)).padStart(2, '0') + ':' + String(Math.floor(h % 1 * 60)).padStart(2, '0');
  }
  if (!gl || !window.mmGlobe) { box.classList.add('flat'); const f = () => words(Math.round(where())); addEventListener('scroll', f, { passive: true }); f(); return; }

  /* ---------- shaders ---------- */
  const make = (v, f) => { const p = gl.createProgram(); for (const [t, s] of [[gl.VERTEX_SHADER, v], [gl.FRAGMENT_SHADER, f]]) { const o = gl.createShader(t); gl.shaderSource(o, s); gl.compileShader(o); if (!gl.getShaderParameter(o, gl.COMPILE_STATUS)) console.error(gl.getShaderInfoLog(o)); gl.attachShader(p, o); } gl.linkProgram(p); return { p, u: n => gl.getUniformLocation(p, n), a: n => gl.getAttribLocation(p, n) }; };
  const planet = make('attribute vec2 a;void main(){gl_Position=vec4(a,0.,1.);}', `
    precision highp float;
    uniform vec2 size, mid; uniform float R, show; uniform vec3 sun; uniform mat3 turn, view; uniform sampler2D photo, map;
    // the colour of Mars at a point n of its ground
    vec3 ground(vec3 n){
      vec3 q=n*view; // the same point, seen from where NASA's photo was made
      vec2 uv=vec2(atan(n.y,n.x)/6.2831853+.5,.5-asin(clamp(n.z,-1.,1.))/3.1415927);
      vec3 far=texture2D(map,uv).rgb; float k=smoothstep(.16,.42,q.z);
      return k>0.?mix(far,texture2D(photo,vec2(.5+q.x*.5,.5-q.y*.5)).rgb,k):far;
    }
    float tone(vec3 c){return dot(c,vec3(.35,.5,.15));}
    void main(){
      vec2 p=(gl_FragCoord.xy-mid)/R; float d=length(p), px=1./R; vec3 c=vec3(0.); float a=0.;
      // thin dusty air around the planet, bright only where the Sun is
      vec3 e=vec3(p/max(d,1e-4),0.); float day=dot(e,sun), out_=max(d-1.,0.);
      vec3 dust=vec3(.95,.55,.32), blue=vec3(.42,.62,.95); // around a low Sun, the dusty air of Mars looks blue
      float low=smoothstep(.1,-.75,sun.z);
      vec3 air=mix(dust,blue,low*smoothstep(.55,1.,day)*.8);
      float rim=smoothstep(-.28,.75,day);
      c+=air*rim*(exp(-out_*95.)*.6+exp(-out_*22.)*.16+low*pow(max(day,0.),26.)*exp(-out_*7.)*.55); a=clamp(rim*exp(-out_*60.),0.,1.);
      float body=smoothstep(1.+px,1.-px,d);
      if(body>0.){
        vec3 n=vec3(p,sqrt(max(0.,1.-min(1.,d*d)))), g=turn*n; vec3 col=ground(g);
        // small hills: the light and dark lines of the photo give shape where the Sun is low
        vec3 tx=normalize(vec3(n.z,0.,-n.x)+vec3(1e-4,0.,0.)), ty=cross(n,tx); float s=.0022, h=tone(col);
        float hx=tone(ground(normalize(turn*(n+tx*s))))-h, hy=tone(ground(normalize(turn*(n+ty*s))))-h;
        float flat_=dot(n,sun), l=dot(normalize(n-(tx*hx+ty*hy)*1.5),sun);
        float light=smoothstep(-.09,1.02,mix(flat_,l,.75)); light=pow(light,.92);
        col=pow(col,vec3(1.25))*vec3(1.36,1.1,.96); vec3 warm=mix(vec3(1.,.72,.5),vec3(1.),smoothstep(0.,.35,flat_));
        vec3 q=col*light*warm*1.35+col*.010; // night is almost black
        float fr=pow(1.-n.z,3.); q+=air*fr*smoothstep(-.12,.6,flat_)*.42;
        c=mix(c,q,body); a=max(a,body);
      }
      c=1.-exp(-c*1.5); c=pow(c,vec3(.94)); c+=(fract(sin(dot(gl_FragCoord.xy,vec2(12.9898,78.233)))*43758.5453)-.5)/255.;
      gl_FragColor=vec4(c*show,a*show);
    }`);
  const sky = make('attribute vec4 s;uniform mat3 look;uniform vec2 f;uniform float d;varying float b;void main(){vec3 v=s.xyz*look;gl_Position=v.z>.05?vec4(v.xy/v.z*f,0.,1.):vec4(9.,9.,0.,1.);b=s.w;gl_PointSize=(1.5+s.w*2.6)*d;}', 'precision mediump float;varying float b;uniform float show;void main(){float r=length(gl_PointCoord-.5)*2.;gl_FragColor=vec4(vec3(.92,.94,1.)*smoothstep(1.,.1,r)*(.3+sqrt(b)*1.15)*show,1.);}');
  const quad = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, quad); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  const S = mmGlobe.stars, count = S.length / 3, list = new Float32Array(count * 4); for (let i = 0; i < count; i++) { const l = S[i * 3] / 1000, t = S[i * 3 + 1] / 1000; list.set([Math.cos(t) * Math.cos(l), Math.cos(t) * Math.sin(l), Math.sin(t), S[i * 3 + 2] / 100], i * 4); }
  const dots = gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER, dots); gl.bufferData(gl.ARRAY_BUFFER, list, gl.STATIC_DRAW);

  // the three directions (right, up, to you) when you look at a place on Mars
  const frame = (lon, lat, roll) => { const a = lon * rad, b = lat * rad, r = roll * rad, c = Math.cos(r), s = Math.sin(r), e = [-Math.sin(a), Math.cos(a), 0], n = [-Math.sin(b) * Math.cos(a), -Math.sin(b) * Math.sin(a), Math.cos(b)]; return [...e.map((v, i) => v * c + n[i] * s), ...n.map((v, i) => v * c - e[i] * s), Math.cos(b) * Math.cos(a), Math.cos(b) * Math.sin(a), Math.sin(b)]; };
  const photoView = frame(...mmGlobe.view);

  /* ---------- pictures ---------- */
  // first small copies, so that Mars is there at once on slow internet. Then the sharp ones take their place
  const load = names => Promise.all(names.map((name, i) => new Promise((ok, no) => {
    const go = tries => { const img = new Image(); img.onload = () => {
      const t = gl.createTexture(); gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, t); let pic = img; const max = Math.min(img.naturalWidth > 900 ? 2048 : 1024, gl.getParameter(gl.MAX_TEXTURE_SIZE));
      { const c = document.createElement('canvas'), square = i === 0; c.width = max; c.height = square ? max : max / 2; c.getContext('2d').drawImage(img, 0, 0, c.width, c.height); pic = c; } // sizes of 2, 4, 8 ... let the card make small copies
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGB, gl.RGB, gl.UNSIGNED_BYTE, pic); if (i === 0) gl.generateMipmap(gl.TEXTURE_2D);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, i === 0 ? gl.LINEAR_MIPMAP_LINEAR : gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, i === 0 ? gl.CLAMP_TO_EDGE : gl.REPEAT); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
      const x = gl.getExtension('EXT_texture_filter_anisotropic'); if (x) gl.texParameterf(gl.TEXTURE_2D, x.TEXTURE_MAX_ANISOTROPY_EXT, 8); ok();
    }; img.onerror = () => tries ? setTimeout(() => go(tries - 1), 1500) : no(); img.src = mmGlobe[name]; }; go(4);
  })));
  const sharpen = tries => { const c = document.createElement('script'); c.src = 'globe-data.js'; c.onload = () => load(['photo', 'map']).then(() => { if (window.mmOrbit) mmOrbit.sharp = performance.now(); ask(); }, () => {}); c.onerror = () => { c.remove(); if (tries) setTimeout(() => sharpen(tries - 1), 2000); }; document.body.append(c); };

  /* ---------- one frame ---------- */
  let t0 = 0;
  function draw(t) {
    raf = 0; const want = calm ? Math.round(where()) : where(); soft = soft < 0 || calm || Math.abs(want - soft) > 1.6 ? want : mix(soft, want, .11); if (Math.abs(want - soft) < .0004) soft = want; words(soft); if (!live) return;
    const w = cv.clientWidth, h = cv.clientHeight; dpr = Math.min(devicePixelRatio || 1, w < 821 ? 2 : 1.75); if (cv.width !== Math.round(w * dpr) || cv.height !== Math.round(h * dpr)) { cv.width = Math.round(w * dpr); cv.height = Math.round(h * dpr); }
    const keys = w < 821 || w < h ? tall : wide, i = Math.min(N - 2, Math.floor(soft)), f = ease(soft - i), A = keys[i], B = keys[i + 1], k = n => mix(A[n], B[n], f);
    if (!calm) { sx += (mx - sx) * .05; sy += (my - sy) * .05; } if (!t0) t0 = t; const age = calm ? 9 : (t - t0) / 1000, show = ease(clamp(age / 1.4)), slow = calm ? 0 : age * .35;
    const W = cv.width, H = cv.height, side = s => keys === wide && s.x ? Math.max(s.x, s.r * H / W - .03) : s.x, T = frame(k('lon') + slow % 360 - sx * 3, k('lat') + sy * 2, k('roll')), s = k('sun') * rad, b = k('back') * rad, sun = [Math.cos(s) * Math.sin(b), Math.sin(s) * Math.sin(b), Math.cos(b)];
    gl.viewport(0, 0, W, H); gl.clearColor(0, 0, 0, 1); gl.clear(gl.COLOR_BUFFER_BIT); gl.enable(gl.BLEND);
    gl.useProgram(sky.p); gl.blendFunc(gl.ONE, gl.ONE); gl.bindBuffer(gl.ARRAY_BUFFER, dots); const a = sky.a('s'); gl.enableVertexAttribArray(a); gl.vertexAttribPointer(a, 4, gl.FLOAT, false, 0, 0);
    gl.uniformMatrix3fv(sky.u('look'), false, frame(95 + soft * 13 - sx * 1.5, 8 + soft * 3 + sy, 20 + soft * 4)); gl.uniform2f(sky.u('f'), 1.5 * H / W, 1.5); gl.uniform1f(sky.u('d'), dpr); gl.uniform1f(sky.u('show'), show * mix(.8, 1, Math.max(0, Math.sin((soft - 1) / 3 * Math.PI)))); gl.drawArrays(gl.POINTS, 0, count); gl.disableVertexAttribArray(a);
    gl.useProgram(planet.p); gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA); gl.bindBuffer(gl.ARRAY_BUFFER, quad); const q = planet.a('a'); gl.enableVertexAttribArray(q); gl.vertexAttribPointer(q, 2, gl.FLOAT, false, 0, 0);
    gl.uniform2f(planet.u('size'), W, H); gl.uniform2f(planet.u('mid'), W / 2 * (1 + mix(side(A), side(B), f) - sx * .012), H / 2 * (1 + k('y') + sy * .014)); gl.uniform1f(planet.u('R'), H / 2 * k('r')); gl.uniform1f(planet.u('show'), show); gl.uniform3fv(planet.u('sun'), sun); gl.uniformMatrix3fv(planet.u('turn'), false, T); gl.uniformMatrix3fv(planet.u('view'), false, photoView); gl.uniform1i(planet.u('photo'), 0); gl.uniform1i(planet.u('map'), 1);
    gl.drawArrays(gl.TRIANGLES, 0, 3); gl.disableVertexAttribArray(q); if (!calm && seen && !document.hidden) ask();
  }
  const ask = () => { if (!raf) raf = requestAnimationFrame(draw); };
  load(['photoS', 'mapS']).then(() => { live = true; mmOrbit.first = performance.now(); box.classList.add('lit'); ask(); sharpen(5); }, () => box.classList.add('flat'));
  cv.addEventListener('webglcontextlost', e => { e.preventDefault(); live = false; box.classList.add('flat'); });
  new IntersectionObserver(l => { seen = l[0].isIntersecting; if (seen) ask(); }).observe(box);
  addEventListener('scroll', ask, { passive: true }); addEventListener('resize', ask); document.addEventListener('visibilitychange', ask);
  if (!calm) addEventListener('pointermove', e => { if (e.pointerType === 'mouse') { mx = e.clientX / innerWidth * 2 - 1; my = e.clientY / innerHeight * 2 - 1; } }, { passive: true });
  ask(); window.mmOrbit = { get at() { return soft; }, get live() { return live; } };
})();
