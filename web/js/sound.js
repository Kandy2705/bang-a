/* Bằng Á: âm thanh tạm bằng WebAudio, chưa cần file âm thanh. */
(function(){
'use strict';
const Sound = {
  ctx:null, on:true,
  c(){ if(!this.ctx) this.ctx = new (window.AudioContext||window.webkitAudioContext)(); if(this.ctx.state==='suspended') this.ctx.resume(); return this.ctx; },
  noise(len){
    const c = this.c(), b = c.createBuffer(1, c.sampleRate*len, c.sampleRate), d = b.getChannelData(0);
    for(let i=0;i<d.length;i++) d[i] = Math.random()*2-1;
    const s = c.createBufferSource(); s.buffer = b; return s;
  },
  bang(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    if(Math.random() < .35) return this.pop();
    const n = this.noise(.35), f = c.createBiquadFilter(), g = c.createGain();
    f.type='lowpass'; f.frequency.setValueAtTime(3000+Math.random()*2500,t); f.frequency.exponentialRampToValueAtTime(300,t+.3);
    g.gain.setValueAtTime(.9,t); g.gain.exponentialRampToValueAtTime(.001,t+.33);
    n.connect(f).connect(g).connect(c.destination); n.start(t);
    const o = c.createOscillator(), og = c.createGain();
    o.frequency.setValueAtTime(160,t); o.frequency.exponentialRampToValueAtTime(40,t+.25);
    og.gain.setValueAtTime(.8,t); og.gain.exponentialRampToValueAtTime(.001,t+.3);
    o.connect(og).connect(c.destination); o.start(t); o.stop(t+.3);
  },
  aa(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    const base = 330 + Math.random()*260, len = .55 + Math.random()*.25;
    const o = c.createOscillator(); o.type = 'sawtooth';
    o.frequency.setValueAtTime(base*.8,t); o.frequency.linearRampToValueAtTime(base*1.35,t+.08); o.frequency.linearRampToValueAtTime(base*.75,t+len);
    const lfo = c.createOscillator(), lg = c.createGain(); lfo.frequency.value = 7+Math.random()*4; lg.gain.value = base*.05;
    lfo.connect(lg).connect(o.frequency); lfo.start(t); lfo.stop(t+len);
    const out = c.createGain();
    out.gain.setValueAtTime(0,t); out.gain.linearRampToValueAtTime(.35,t+.03); out.gain.setValueAtTime(.35,t+len*.7); out.gain.exponentialRampToValueAtTime(.001,t+len);
    [[850,5],[1250,6],[2600,8]].forEach(([fq,q]) => {
      const b = c.createBiquadFilter(); b.type='bandpass'; b.frequency.value=fq; b.Q.value=q;
      o.connect(b).connect(out);
    });
    out.connect(c.destination); o.start(t); o.stop(t+len);
  },
  fail(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    [[392,0],[370,.22],[349,.44],[330,.66]].forEach(([fq,d],i) => {
      const o = c.createOscillator(), g = c.createGain(); o.type='triangle';
      o.frequency.setValueAtTime(fq,t+d); if(i===3) o.frequency.linearRampToValueAtTime(fq*.94,t+d+.5);
      g.gain.setValueAtTime(0,t+d); g.gain.linearRampToValueAtTime(.25,t+d+.02); g.gain.exponentialRampToValueAtTime(.001,t+d+(i===3?.6:.2));
      o.connect(g).connect(c.destination); o.start(t+d); o.stop(t+d+.65);
    });
  },
  ding(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    [988,1319].forEach((fq,i) => {
      const o = c.createOscillator(), g = c.createGain(); o.type='sine'; o.frequency.value=fq;
      g.gain.setValueAtTime(.3,t+i*.08); g.gain.exponentialRampToValueAtTime(.001,t+i*.08+.35);
      o.connect(g).connect(c.destination); o.start(t+i*.08); o.stop(t+i*.08+.4);
    });
  }
,
  pop(){ // tiếng súng đồ chơi "póc"
    const c = this.c(), t = c.currentTime;
    const o = c.createOscillator(), g = c.createGain(); o.type = 'square';
    const f0 = 700 + Math.random()*500;
    o.frequency.setValueAtTime(f0,t); o.frequency.exponentialRampToValueAtTime(f0*.25,t+.12);
    g.gain.setValueAtTime(.35,t); g.gain.exponentialRampToValueAtTime(.001,t+.16);
    o.connect(g).connect(c.destination); o.start(t); o.stop(t+.18);
    const n = this.noise(.08), ng = c.createGain();
    ng.gain.setValueAtTime(.5,t); ng.gain.exponentialRampToValueAtTime(.001,t+.07);
    n.connect(ng).connect(c.destination); n.start(t);
  },
  tick(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    const o = c.createOscillator(), g = c.createGain(); o.type='sine'; o.frequency.value = 1500;
    g.gain.setValueAtTime(.12,t); g.gain.exponentialRampToValueAtTime(.001,t+.06);
    o.connect(g).connect(c.destination); o.start(t); o.stop(t+.07);
  },
  win(){
    if(!this.on) return; const c = this.c(), t = c.currentTime;
    [[523,0,.14],[659,.14,.14],[784,.28,.14],[1047,.42,.5],[784,.62,.12],[1047,.74,.6]].forEach(([fq,d,len]) => {
      const o = c.createOscillator(), g = c.createGain(); o.type='triangle'; o.frequency.value=fq;
      g.gain.setValueAtTime(0,t+d); g.gain.linearRampToValueAtTime(.28,t+d+.02); g.gain.exponentialRampToValueAtTime(.001,t+d+len);
      o.connect(g).connect(c.destination); o.start(t+d); o.stop(t+d+len+.05);
    });
  }
};
window.BangASound = Sound;
})();
