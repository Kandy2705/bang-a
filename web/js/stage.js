/*
 * Bằng Á: phần hiển thị (sàn, nhân vật hình tròn, súng, BANG!, Á, hào quang,
 * +1/-1, đồng hồ). Lấy nguyên từ mockup hiệu ứng đã duyệt, thay nhân vật thú
 * bằng hình tròn màu cho bản chơi thử. Không chứa luật chơi.
 */
(function(){
'use strict';
const INK = '#241d38';
function shade(hex, f){
  const n = parseInt(hex.slice(1),16);
  let r=n>>16, g=(n>>8)&255, b=n&255;
  r=Math.round(r*f); g=Math.round(g*f); b=Math.round(b*f);
  return `rgb(${r},${g},${b})`;
}
function tint(hex, f){ // f>0 lighten toward white
  const n = parseInt(hex.slice(1),16);
  const ch = v => Math.round(v + (255-v)*f);
  return `rgb(${ch(n>>16)},${ch((n>>8)&255)},${ch(n&255)})`;
}
function floorSVG(W, H, cx, cy, rx, ry, S, mode){
  const k = S/60;
  let rnd = 7; const R = () => (rnd = (rnd*9301 + 49297) % 233280) / 233280;
  // carpet scallops
  const ex = rx + S*.5, ey = ry + S*.72, n = Math.round((ex+ey)*Math.PI/(S*.34));
  let scal = '';
  for(let i=0;i<n;i++){ const a = i/n*Math.PI*2; scal += `<circle cx="${(cx+Math.cos(a)*ex).toFixed(1)}" cy="${(cy+Math.sin(a)*ey).toFixed(1)}" r="${(S*.2).toFixed(1)}" fill="#FFC2D6" stroke="${INK}" stroke-width="${3*k}"/>`; }
  let dots = '';
  for(let i=0;i<n;i++){ const a = (i+.5)/n*Math.PI*2; dots += `<circle cx="${(cx+Math.cos(a)*(ex-S*.28)).toFixed(1)}" cy="${(cy+Math.sin(a)*(ey-S*.28)).toFixed(1)}" r="${(S*.045).toFixed(1)}" fill="#FFE7A0"/>`; }
  // twinkles
  let stars = '';
  for(let i=0;i<26;i++){
    const x = R()*W, y = R()*H, r = (2+R()*3)*k;
    const inCarpet = ((x-cx)/(ex+S*.3))**2 + ((y-cy)/(ey+S*.3))**2 < 1;
    if(inCarpet) continue;
    stars += `<path class="tw" style="animation-delay:${(-R()*2.6).toFixed(2)}s" d="M${x} ${y-r*2} Q${x} ${y} ${x+r*2} ${y} Q${x} ${y} ${x} ${y+r*2} Q${x} ${y} ${x-r*2} ${y} Q${x} ${y} ${x} ${y-r*2}Z" fill="#CFE3FF"/>`;
  }
  const plant = (x,y,sz) => {
    const z = sz*S;
    const leaves = [0,72,144,216,288].map(a => `<g transform="rotate(${a} ${x} ${y})"><ellipse cx="${x}" cy="${y-z*.42}" rx="${z*.17}" ry="${z*.34}" fill="#7ED6A0" stroke="${INK}" stroke-width="${3*k}"/><line x1="${x}" y1="${y-z*.18}" x2="${x}" y2="${y-z*.66}" stroke="#4FAE78" stroke-width="${2*k}" stroke-linecap="round"/></g>`).join('');
    return `<ellipse cx="${x}" cy="${y+z*.5}" rx="${z*.5}" ry="${z*.14}" fill="rgba(0,6,24,.45)"/>
      <circle cx="${x}" cy="${y}" r="${z*.42}" fill="#F2A07B" stroke="${INK}" stroke-width="${3.5*k}"/>
      <circle cx="${x}" cy="${y}" r="${z*.3}" fill="#6B4A3A"/>${leaves}
      <circle cx="${x}" cy="${y}" r="${z*.12}" fill="#A6EBC0" stroke="${INK}" stroke-width="${2.5*k}"/>`;
  };
  const lamp = (x,y,sz) => {
    const z = sz*S;
    return `<circle class="lampglow" cx="${x}" cy="${y}" r="${z*1.6}" fill="url(#lg${mode})"/>
      <circle cx="${x}" cy="${y}" r="${z*.45}" fill="#FFF3B0" stroke="${INK}" stroke-width="${3.5*k}"/>
      <circle cx="${x}" cy="${y}" r="${z*.22}" fill="#FFE14D" stroke="${INK}" stroke-width="${2.5*k}"/>`;
  };
  const cushion = (x,y,sz,c,rot) => {
    const z = sz*S;
    return `<g transform="rotate(${rot} ${x} ${y})"><rect x="${x-z/2+z*.06}" y="${y-z/2+z*.1}" width="${z}" height="${z}" rx="${z*.3}" fill="rgba(0,6,24,.45)"/>
      <rect x="${x-z/2}" y="${y-z/2}" width="${z}" height="${z}" rx="${z*.3}" fill="${c}" stroke="${INK}" stroke-width="${3.5*k}"/>
      <rect x="${x-z*.32}" y="${y-z*.32}" width="${z*.64}" height="${z*.64}" rx="${z*.2}" fill="none" stroke="#fff" stroke-opacity=".6" stroke-width="${2.5*k}" stroke-dasharray="${4*k} ${4*k}"/>
      <circle cx="${x}" cy="${y}" r="${z*.07}" fill="${INK}"/></g>`;
  };
  const props = mode === 'pc'
    ? lamp(W*.92, H*.33, .9) + cushion(W*.09, H*.45, .9, '#FFB3C7', -12) + plant(W*.08, H*.8, 1.1) + cushion(W*.9, H*.6, .8, '#B5F2B0', 10) + plant(W*.07, H*.17, .55)
    : lamp(W*.86, H*.15, .7) + cushion(W*.14, H*.15, .7, '#FFB3C7', -12) + plant(W*.15, H*.88, .9);
  return `<defs>
      <pattern id="tile${mode}" width="${64*k}" height="${64*k}" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
        <rect width="${64*k}" height="${64*k}" fill="#14295f"/><rect width="${32*k}" height="${32*k}" fill="#172e69"/><rect x="${32*k}" y="${32*k}" width="${32*k}" height="${32*k}" fill="#172e69"/>
      </pattern>
      <radialGradient id="vg${mode}" cx="50%" cy="48%" r="70%"><stop offset=".55" stop-color="#050c24" stop-opacity="0"/><stop offset="1" stop-color="#050c24" stop-opacity=".65"/></radialGradient>
      <radialGradient id="cg${mode}" cx="50%" cy="45%" r="60%"><stop offset="0" stop-color="#3a6ad0"/><stop offset="1" stop-color="#26489f"/></radialGradient>
      <radialGradient id="lg${mode}"><stop offset="0" stop-color="#FFE9A8" stop-opacity=".55"/><stop offset="1" stop-color="#FFE9A8" stop-opacity="0"/></radialGradient>
    </defs>
    <rect width="${W}" height="${H}" fill="url(#tile${mode})"/>
    <ellipse cx="${cx}" cy="${cy+S*.14}" rx="${ex+S*.2}" ry="${ey+S*.2}" fill="rgba(0,6,24,.45)"/>
    ${scal}
    <ellipse cx="${cx}" cy="${cy}" rx="${ex}" ry="${ey}" fill="url(#cg${mode})"/>
    ${dots}
    <ellipse cx="${cx}" cy="${cy}" rx="${ex-S*.5}" ry="${ey-S*.5}" fill="none" stroke="#8FB8FF" stroke-width="${4*k}" stroke-dasharray="${10*k} ${8*k}" opacity=".7"/>
    <ellipse cx="${cx}" cy="${cy}" rx="${Math.min(rx,ry)*.62}" ry="${Math.min(rx,ry)*.62}" fill="#2f5bbd" stroke="#FFE7A0" stroke-width="${3*k}" stroke-dasharray="${3*k} ${7*k}" stroke-linecap="round"/>
    <ellipse cx="${cx}" cy="${cy}" rx="${Math.min(rx,ry)*.5}" ry="${Math.min(rx,ry)*.5}" fill="none" stroke="#8FB8FF" stroke-width="${2*k}" stroke-opacity=".5"/>
    ${stars}
    ${props}
    <rect width="${W}" height="${H}" fill="url(#vg${mode})"/>`;
}
const CROWN = `<svg class="crown" viewBox="0 0 40 28"><path d="M4 24 L2 6 L12 14 L20 2 L28 14 L38 6 L36 24Z" fill="#FFD23F" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/></svg>`;
const GUN = c => `<svg viewBox="0 0 60 34">
  <rect x="14" y="16" width="12" height="16" rx="4" fill="#FF9F43" stroke="${INK}" stroke-width="3"/>
  <rect x="4" y="4" width="44" height="16" rx="7" fill="#7FD6FF" stroke="${INK}" stroke-width="3"/>
  <rect x="44" y="6" width="12" height="12" rx="3" fill="#FF5A6A" stroke="${INK}" stroke-width="3"/>
  <circle cx="20" cy="26" r="9" fill="${c}" stroke="${INK}" stroke-width="3"/>
  <circle cx="12" cy="10" r="2.5" fill="#fff"/></svg>`;
function starPath(n, r1, r2, jitter, ry=0.72){
  let d = '';
  for(let i=0;i<n*2;i++){
    const a = Math.PI*i/n - Math.PI/2;
    const r = (i%2 ? r2 : r1) * (1 + (jitter ? (Math.sin(i*7.3)*jitter) : 0));
    d += (i?'L':'M') + (Math.cos(a)*r).toFixed(1) + ' ' + (Math.sin(a)*r*ry).toFixed(1);
  }
  return d + 'Z';
}
const BANG_SVG = `<svg viewBox="-100 -75 200 150">
  <g stroke="#fff" stroke-width="4" stroke-linecap="round" opacity=".9">
    ${Array.from({length:10},(_,i)=>{const a=i/10*Math.PI*2+0.3;return `<line x1="${(Math.cos(a)*92).toFixed(1)}" y1="${(Math.sin(a)*68).toFixed(1)}" x2="${(Math.cos(a)*112).toFixed(1)}" y2="${(Math.sin(a)*82).toFixed(1)}"/>`}).join('')}
  </g>
  <path d="${starPath(14, 92, 62, .12)}" fill="#FF4757" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>
  <path d="${starPath(14, 76, 52, .1)}" fill="#FFE14D" stroke="${INK}" stroke-width="4" stroke-linejoin="round" transform="rotate(6)"/>
</svg>`;
const POP_SVG = `<svg viewBox="-50 -50 100 100" width="100%" height="100%"><path d="${starPath(8,48,20,0,1)}" fill="#fff" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/></svg>`;
const SHOUT_SVG = `<svg viewBox="-50 -50 100 100"><g stroke="${INK}" stroke-width="5" stroke-linecap="round">
  <line x1="-44" y1="-14" x2="-34" y2="-10"/><line x1="-46" y1="4" x2="-35" y2="4"/><line x1="-42" y1="20" x2="-33" y2="15"/>
  <line x1="44" y1="-14" x2="34" y2="-10"/><line x1="46" y1="4" x2="35" y2="4"/><line x1="42" y1="20" x2="33" y2="15"/></g></svg>`;

/* Nhân vật tạm: hình tròn màu có mặt, để chơi thử luật. */
function circleSVG(c, uid){
  const s3 = `stroke="${INK}" stroke-width="3.5" stroke-linejoin="round" stroke-linecap="round"`;
  const g = `cg${uid}`;
  return `<svg class="char" viewBox="-60 -60 120 120">
    <defs><radialGradient id="${g}" cx="38%" cy="30%" r="75%"><stop offset="0" stop-color="${tint(c,.5)}"/><stop offset=".55" stop-color="${c}"/><stop offset="1" stop-color="${shade(c,.84)}"/></radialGradient></defs>
    <ellipse cx="0" cy="44" rx="34" ry="8" fill="rgba(0,6,24,.45)"/>
    <circle r="40" fill="url(#${g})" stroke="${INK}" stroke-width="5"/>
    <path d="M-27 -20 A32 32 0 0 1 -9 -33" fill="none" stroke="#fff" stroke-width="5" stroke-linecap="round" opacity=".6"/>
    <g class="e-norm">
      <ellipse cx="-12" cy="-5" rx="6" ry="7.5" fill="${INK}"/><ellipse cx="12" cy="-5" rx="6" ry="7.5" fill="${INK}"/>
      <circle cx="-9.8" cy="-8" r="2.7" fill="#fff"/><circle cx="14.2" cy="-8" r="2.7" fill="#fff"/>
    </g>
    <g class="e-yell" fill="none" stroke="${INK}" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round">
      <path d="M-19 -11 L-9 -5 L-19 1"/><path d="M19 -11 L9 -5 L19 1"/>
      <path d="M29 -28 q4 6 0 9 q-4 -3 0 -9z" fill="#9EE7FF" stroke-width="2.5"/>
    </g>
    <ellipse cx="-22" cy="6" rx="6.5" ry="4" fill="#FF8FAB" opacity=".7"/><ellipse cx="22" cy="6" rx="6.5" ry="4" fill="#FF8FAB" opacity=".7"/>
    <g class="m-norm"><path d="M-6 10 Q0 16 6 10" fill="none" ${s3}/></g>
    <g class="m-open"><path d="M-9 8 Q0 4 9 8 Q10 24 0 25 Q-10 24 -9 8Z" fill="#5a1f2e" ${s3}/><ellipse cx="0" cy="20" rx="5" ry="3.5" fill="#FF6B81"/></g>
  </svg>`;
}

/*
 * Một màn hình chơi. players: [{name, c, me}] theo thứ tự ghế.
 * Mọi thời lượng hiệu ứng là ms thật (hiệu ứng không phụ thuộc đồng hồ luật).
 */
class Stage{
  constructor(root, players){
    this.root = root; this.data = players; this.gunAt = null; this.gunAngle = 0; this.uid = Stage.n = (Stage.n||0)+1;
    root.innerHTML = `
      <svg class="floor"></svg>
      <div class="layer players"></div>
      <div class="timer"><svg viewBox="0 0 100 100">
          <circle cx="50" cy="50" r="42" fill="rgba(6,14,40,.6)" stroke="rgba(255,255,255,.14)" stroke-width="11"/>
          <circle class="prog" cx="50" cy="50" r="42" fill="none" stroke="#5BE08A" stroke-width="11" stroke-linecap="round"/>
        </svg><div class="num"></div><div class="lbl"></div></div>
      <div class="layer fx"></div>
      <div class="toast"></div>
      <div class="hint"></div>`;
    this.$ = s => root.querySelector(s);
    this.fx = this.$('.fx');
    this.prog = this.$('.prog');
    this.C = 2*Math.PI*42;
    this.prog.style.strokeDasharray = this.C;
    this.onPick = null;
    this.players = players.map((p,i) => {
      const el = document.createElement('div');
      el.className = 'player' + (p.me ? ' me' : '');
      el.style.setProperty('--c', p.c);
      el.innerHTML = `<div class="aura"></div>${p.me?'<div class="ring"></div>':''}<div class="target-mark"></div>
        <div class="bob" style="animation-delay:${-i*0.37}s">
          <div class="hand l"></div><div class="hand r"></div>${circleSVG(p.c, this.uid+'_'+i)}${p.me?CROWN:''}
        </div><div class="tag"><span class="name"></span><span class="score">0</span></div><div class="hit"></div>`;
      el.querySelector('.name').textContent = p.name;
      el.addEventListener('pointerdown', e => {
        if(el.classList.contains('pickable') && this.onPick){ e.preventDefault(); this.onPick(i); }
      });
      this.$('.players').appendChild(el);
      return el;
    });
    this.ro = new ResizeObserver(() => this.layout());
    this.ro.observe(root);
    this.layout();
  }
  destroy(){ this.ro.disconnect(); this.root.innerHTML = ''; }
  layout(){
    const W = this.root.clientWidth, H = this.root.clientHeight;
    if(!W || !H) return;
    this.W = W; this.H = H;
    const mode = W >= H*1.05 ? 'pc' : 'mob';
    this.mode = mode;
    const n = this.players.length, k = n >= 7 ? .86 : 1;
    let S, cx, cy, rx, ry, TS;
    if(mode === 'pc'){ S = Math.min(H*.16, W*.09)*k; cx = W/2; cy = H*.5; rx = Math.min(W*.3, H*.62); ry = H*.29; TS = H*.22; }
    else { S = Math.min(W*.2, H*.1)*k; cx = W/2; cy = H*.47; rx = W*.33; ry = Math.min(H*.25, W*.62); TS = W*.27; }
    this.S = S; this.cx = cx; this.cy = cy;
    document.documentElement.style.setProperty('--S', S+'px');
    this.root.style.setProperty('--T', TS+'px');
    const fl = this.$('.floor');
    fl.setAttribute('viewBox', `0 0 ${W} ${H}`);
    fl.innerHTML = floorSVG(W, H, cx, cy, rx, ry, S, mode);
    this.$('.toast').style.top = (cy - Math.min(rx,ry)*.95) + 'px';
    const t = this.$('.timer');
    Object.assign(t.style, {left:cx+'px', top:cy+'px', width:TS+'px', height:TS+'px'});
    this.pos = this.players.map((el,i) => {
      const a = (90 + i*360/n) * Math.PI/180;
      const x = cx + Math.cos(a)*rx, y = cy + Math.sin(a)*ry;
      el.style.left = x+'px'; el.style.top = y+'px';
      return {x,y};
    });
    if(this.gunEl && !this.gunBusy) this.setGunAngle(this.angleTo(this.gunAt, this.gunAim));
    if(this.onLayout) this.onLayout(mode);
  }
  angleTo(from, to){
    const a = this.pos[from];
    const b = (to == null) ? {x:this.cx, y:this.cy} : this.pos[to];
    return Math.atan2(b.y-a.y, b.x-a.x)*180/Math.PI;
  }
  setGunAngle(deg){
    this.gunAngle = deg;
    this.gunEl.style.transform = `rotate(${deg}deg)`;
    const flip = Math.cos(deg*Math.PI/180) < 0;
    this.gunEl.querySelector('.gun-img').style.transform = flip ? 'scaleY(-1)' : '';
  }
  giveGun(i, animate=true){
    if(this.gunEl) this.gunEl.remove();
    this.players.forEach(p => p.classList.remove('has-gun'));
    const arm = document.createElement('div');
    arm.className = 'gun-arm';
    arm.innerHTML = `<div class="gun-img">${GUN(shade(this.data[i].c,.9))}</div>`;
    this.players[i].querySelector('.bob').appendChild(arm);
    this.players[i].classList.add('has-gun');
    this.gunEl = arm; this.gunAt = i; this.gunAim = null;
    this.setGunAngle(this.angleTo(i, null));
    if(animate) arm.querySelector('svg').animate(
      [{transform:'scale(0) rotate(-180deg)'},{transform:'scale(1.3) rotate(10deg)'},{transform:'scale(1)'}],
      {duration:450, easing:'cubic-bezier(.3,1.6,.5,1)'});
  }
  aim(to, ms=300){
    if(!this.gunEl) return;
    const from = this.gunAngle;
    let target = this.angleTo(this.gunAt, to);
    while(target - from > 180) target -= 360;
    while(target - from < -180) target += 360;
    this.gunAim = to;
    const start = performance.now(), gun = this.gunEl;
    const step = now => {
      if(this.gunEl !== gun) return;
      const k = Math.min(1, (now-start)/ms), e = 1-Math.pow(1-k,3);
      this.setGunAngle(from + (target-from)*e);
      if(k < 1) requestAnimationFrame(step);
    };
    requestAnimationFrame(step);
  }
  addFx(cls, html, x, y){
    const el = document.createElement('div');
    el.className = cls; el.innerHTML = html;
    el.style.left = x+'px'; el.style.top = y+'px';
    this.fx.appendChild(el);
    return el;
  }
  bang(from, to){
    const a = this.pos[from], b = this.pos[to], S = this.S;
    const ang = this.angleTo(from, to) * Math.PI/180;
    const tip = {x:a.x + Math.cos(ang)*S*1.05, y:a.y + Math.sin(ang)*S*1.05};
    if(this.gunEl) this.gunEl.querySelector('svg').animate(
      [{transform:'translateX(0)'},{transform:`translateX(${-S*.22}px) rotate(-14deg)`},{transform:'translateX(0)'}],
      {duration:260, easing:'ease-out'});
    const pop = this.addFx('pop', POP_SVG, tip.x, tip.y);
    pop.animate([{transform:'translate(-50%,-50%) scale(0)',opacity:1},{transform:'translate(-50%,-50%) scale(1.2) rotate(20deg)',opacity:1},{transform:'translate(-50%,-50%) scale(.6) rotate(40deg)',opacity:0}],
      {duration:320, easing:'ease-out'}).finished.then(()=>pop.remove(), ()=>{});
    const dist = Math.max(0, Math.hypot(b.x-tip.x, b.y-tip.y) - S*.45);
    const st = this.addFx('streak', '', tip.x, tip.y);
    st.style.width = dist+'px';
    st.animate([{transform:`translateY(-50%) rotate(${ang}rad) scaleX(0)`,opacity:1},{transform:`translateY(-50%) rotate(${ang}rad) scaleX(1)`,opacity:1,offset:.45},{transform:`translateY(-50%) rotate(${ang}rad) scaleX(1)`,opacity:0}],
      {duration:380, easing:'ease-out'}).finished.then(()=>st.remove(), ()=>{});
    setTimeout(() => {
      const hit = this.addFx('pop', POP_SVG, b.x, b.y - S*.1);
      hit.style.width = hit.style.height = S*1.2+'px';
      hit.animate([{transform:'translate(-50%,-50%) scale(.2)',opacity:.95},{transform:'translate(-50%,-50%) scale(1.25)',opacity:0}],
        {duration:380, easing:'ease-out'}).finished.then(()=>hit.remove(), ()=>{});
      this.players[to].querySelector('.char').animate(
        [{transform:'scale(1)',filter:'brightness(1)'},{transform:'scale(1.2,.8)',filter:'brightness(1.6)'},{transform:'scale(.9,1.1)'},{transform:'scale(1)',filter:'brightness(1)'}],
        {duration:380, easing:'ease-out'});
    }, 140);
    let bx = a.x + (b.x-a.x)*.42, by = a.y + (b.y-a.y)*.42 - S*.35;
    const bw = S*2.6, bh = S*1.9;
    bx = Math.max(bw/2+6, Math.min(this.W-bw/2-6, bx));
    by = Math.max(bh/2+6, Math.min(this.H-bh/2-6, by));
    const bg = this.addFx('bang', BANG_SVG + `<div class="word">BANG!</div>`, bx, by);
    bg.animate([
      {transform:'translate(-50%,-50%) scale(0) rotate(-25deg)', opacity:1},
      {transform:'translate(-50%,-50%) scale(1.3) rotate(6deg)', opacity:1, offset:.14},
      {transform:'translate(-50%,-50%) scale(.92) rotate(-3deg)', opacity:1, offset:.24},
      {transform:'translate(-50%,-50%) scale(1.04) rotate(2deg)', opacity:1, offset:.34},
      {transform:'translate(-50%,-50%) scale(1) rotate(0deg)', opacity:1, offset:.78},
      {transform:'translate(-50%,-50%) scale(1.25) rotate(0deg)', opacity:0}
    ], {duration:1050, easing:'ease-out'}).finished.then(()=>bg.remove(), ()=>{});
    const k = S*.08;
    this.root.animate([{transform:'translate(0,0)'},{transform:`translate(${k}px,${-k}px)`},{transform:`translate(${-k}px,${k*.6}px)`},{transform:`translate(${k*.6}px,${k}px)`},{transform:'translate(0,0)'}],
      {duration:260});
  }
  yell(i){
    const el = this.players[i], S = this.S, p = this.pos[i];
    el.classList.add('yell');
    clearTimeout(el._yt);
    el._yt = setTimeout(() => el.classList.remove('yell'), 950);
    const up = (side) => {
      const sx = side*150, ux = side*110;
      return [
        {transform:`translate(${sx}%,0%)`},
        {transform:`translate(${ux}%,-260%) rotate(${side*-20}deg)`, offset:.15},
        {transform:`translate(${ux*1.1}%,-280%) rotate(${side*15}deg)`, offset:.3},
        {transform:`translate(${ux}%,-260%) rotate(${side*-15}deg)`, offset:.45},
        {transform:`translate(${ux*1.1}%,-280%) rotate(${side*15}deg)`, offset:.6},
        {transform:`translate(${ux}%,-260%)`, offset:.8},
        {transform:`translate(${sx}%,0%)`}
      ];
    };
    el.querySelector('.hand.l').animate(up(-1), {duration:1000, easing:'ease-in-out'});
    if(!el.classList.contains('has-gun')) el.querySelector('.hand.r').animate(up(1), {duration:1000, easing:'ease-in-out'});
    el.querySelector('.char').animate(
      [{transform:'scale(1)'},{transform:'scale(1.18,.82)',offset:.1},{transform:'scale(.9,1.14)',offset:.25},{transform:'scale(1.04,.97)',offset:.4},{transform:'scale(1)'}],
      {duration:700, easing:'ease-out'});
    const aa = this.addFx('fxtext aa', SHOUT_SVG + '<span style="position:relative">Á</span>', p.x, p.y - S*.75);
    const tr = (y,s,r) => `translate(-50%,-50%) translateY(${y*S}px) scale(${s}) rotate(${r}deg)`;
    aa.animate([
      {transform:tr(.35,0,-25), opacity:1},
      {transform:tr(-.4,1.4,10), opacity:1, offset:.18},
      {transform:tr(-.2,.92,-7), opacity:1, offset:.32},
      {transform:tr(-.3,1.06,5), opacity:1, offset:.46},
      {transform:tr(-.25,1,-3), opacity:1, offset:.6},
      {transform:tr(-.27,1,2), opacity:1, offset:.8},
      {transform:tr(-.65,1.1,0), opacity:0}
    ], {duration:1150, easing:'ease-out'}).finished.then(()=>aa.remove(), ()=>{});
  }
  aura(i, kind){
    const a = this.players[i].querySelector('.aura');
    a.getAnimations().forEach(x => x.cancel());
    a.classList.toggle('red', kind === 'red');
    a.animate([
      {transform:'translate(-50%,-50%) scale(.3)', opacity:0},
      {transform:'translate(-50%,-50%) scale(1.18)', opacity:1, offset:.6},
      {transform:'translate(-50%,-50%) scale(1)', opacity:1}
    ], {duration:380, easing:'ease-out', fill:'forwards'});
    if(kind === 'red'){
      const S = this.S*.08;
      this.players[i].querySelector('.bob').animate(
        [{transform:'translateX(0)'},{transform:`translateX(${-S}px)`},{transform:`translateX(${S}px)`},{transform:`translateX(${-S}px)`},{transform:`translateX(${S}px)`},{transform:'translateX(0)'}],
        {duration:380});
    }
  }
  aurasOff(){
    this.players.forEach(p => {
      const a = p.querySelector('.aura');
      if(getComputedStyle(a).opacity === '0') return;
      a.getAnimations().forEach(x => x.cancel());
      a.animate([{transform:'translate(-50%,-50%) scale(1)', opacity:1},{transform:'translate(-50%,-50%) scale(1.3)', opacity:0}],
        {duration:300, fill:'forwards'});
    });
  }
  float(i, text, kind, dx=0, dy=0){
    const p = this.pos[i], S = this.S;
    const el = this.addFx('fxtext '+kind, '', p.x + dx*S, p.y - S*.55 + dy*S);
    el.textContent = text;
    const tr = (y,s) => `translate(-50%,-50%) translateY(${y*S}px) scale(${s})`;
    el.animate([
      {transform:tr(0,.3), opacity:0},
      {transform:tr(-.35,1.35), opacity:1, offset:.18},
      {transform:tr(-.55,1), opacity:1, offset:.4},
      {transform:tr(-1.0,1), opacity:1, offset:.75},
      {transform:tr(-1.35,.9), opacity:0}
    ], {duration:1300, easing:'ease-out'}).finished.then(()=>el.remove(), ()=>{});
  }
  setScore(i, v, bump=true){
    const s = this.players[i].querySelector('.score');
    if(s.textContent === String(v)) return;
    s.textContent = v;
    if(bump) s.animate([{transform:'scale(1)'},{transform:'scale(1.5)'},{transform:'scale(1)'}], {duration:350, easing:'ease-out'});
  }
  /* Đồng hồ giữa vòng. kind: 'aim' (5 giây chọn người) hoặc 'aa' (cửa sổ Á). */
  timerShow(kind, label){
    const t = this.$('.timer');
    t.classList.toggle('aim', kind === 'aim');
    this.$('.lbl').textContent = label || '';
    t.getAnimations().forEach(x => x.cancel());
    t.animate([{transform:'translate(-50%,-50%) scale(0)',opacity:0},{transform:'translate(-50%,-50%) scale(1.15)',opacity:1,offset:.7},{transform:'translate(-50%,-50%) scale(1)',opacity:1}],
      {duration:260, easing:'ease-out', fill:'forwards'});
    this.timerKind = kind;
  }
  /* f: phần còn lại 1 → 0; msLeft để hiện số. */
  timerSet(f, msLeft){
    f = Math.max(0, Math.min(1, f));
    this.prog.style.strokeDashoffset = this.C * (1-f);
    if(this.timerKind === 'aim'){
      this.prog.style.stroke = '#FFE14D';
      this.$('.num').textContent = Math.max(0, Math.ceil(msLeft/1000));
    } else {
      this.prog.style.stroke = `hsl(${Math.round(140*f)} 78% 60%)`;
      this.$('.num').textContent = (Math.max(0,msLeft)/1000).toFixed(1).replace('.', ',');
    }
    const pulse = (this.timerKind === 'aa' && f < .35) ? 1 + .06*Math.sin(performance.now()/40) : 1;
    this.$('.timer svg').style.transform = `rotate(-90deg) scale(${pulse})`;
  }
  timerLabel(text){ this.$('.lbl').textContent = text; }
  timerShake(){
    this.$('.timer').animate([{transform:'translate(-50%,-50%) rotate(0)'},{transform:'translate(-50%,-50%) rotate(-8deg)'},{transform:'translate(-50%,-50%) rotate(8deg)'},{transform:'translate(-50%,-50%) rotate(-5deg)'},{transform:'translate(-50%,-50%) rotate(0)'}],
      {duration:320, composite:'add'});
  }
  timerOff(){
    const t = this.$('.timer');
    if(getComputedStyle(t).opacity === '0') return;
    t.getAnimations().forEach(x => x.cancel());
    t.animate([{transform:'translate(-50%,-50%) scale(1)',opacity:1},{transform:'translate(-50%,-50%) scale(0)',opacity:0}],
      {duration:250, easing:'ease-in', fill:'forwards'});
  }
  toast(html, ms=1500){
    const el = this.$('.toast');
    el.innerHTML = html;
    el.getAnimations().forEach(x => x.cancel());
    el.animate([
      {transform:'translate(-50%,-50%) scale(0)'},{transform:'translate(-50%,-50%) scale(1.1)',offset:.12},
      {transform:'translate(-50%,-50%) scale(1)',offset:.2},{transform:'translate(-50%,-50%) scale(1)',offset:.88},
      {transform:'translate(-50%,-50%) scale(0)'}], {duration:ms, easing:'ease-out'});
  }
  hint(html){
    const h = this.$('.hint');
    if(html){ h.innerHTML = html; h.style.opacity = 1; } else h.style.opacity = 0;
  }
  setPickable(on, except){
    this.players.forEach((p,i) => p.classList.toggle('pickable', !!on && i !== except));
  }
  passGun(from, to){
    const a = this.pos[from], b = this.pos[to], S = this.S;
    if(this.gunEl){ this.gunEl.remove(); this.gunEl = null; }
    this.players[from].classList.remove('has-gun');
    const fly = this.addFx('pop', GUN(shade(this.data[to].c,.9)), a.x, a.y);
    fly.style.width = S*.75+'px'; fly.style.height = S*.42+'px';
    this.gunBusy = true;
    return fly.animate([
      {transform:'translate(-50%,-50%) rotate(0)', left:a.x+'px', top:a.y+'px'},
      {transform:'translate(-50%,-50%) translateY(-40px) rotate(360deg) scale(1.4)', left:(a.x+b.x)/2+'px', top:(a.y+b.y)/2+'px'},
      {transform:'translate(-50%,-50%) rotate(720deg)', left:b.x+'px', top:b.y+'px'}
    ], {duration:650, easing:'ease-in-out'}).finished.then(() => {
      fly.remove(); this.gunBusy = false; this.giveGun(to);
    }, () => { this.gunBusy = false; });
  }
}

window.BangAStage = { Stage, circleSVG, CROWN, INK };
})();
