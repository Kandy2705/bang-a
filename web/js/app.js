/*
 * Bằng Á: điều khiển bản chơi với bot. Nối luật (rules.js), bot (bots.js)
 * và hiển thị (stage.js). Mọi mốc thời gian của luật chạy trên một đồng hồ
 * riêng để tạm dừng được.
 */
(function(){
'use strict';
const R = window.BangARules, Bots = window.BangABots, Sound = window.BangASound;
const { Stage, circleSVG, CROWN } = window.BangAStage;

const COLORS = ['#8FD3FF','#FFB3C7','#B5F2B0','#FFD59E','#CDB8FF','#FFF29E','#FFA8A8','#9EE7E0'];
const BOT_NAMES = ['Thỏ','Cáo','Vịt','Mèo','Gấu','Cún','Heo'];
const $ = id => document.getElementById(id);
const esc = s => String(s).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));

/* ---------- đồng hồ của ván (dừng được) ---------- */
const params = new URLSearchParams(location.search);
const clock = { t:0, paused:true, rate: Math.max(.1, +params.get('speed') || 1) };
let tasks = [];
function after(ms, fn){ const task = {at: clock.t + ms, fn}; tasks.push(task); return task; }
function clearTasks(){ tasks = []; }
let last = performance.now();
function frame(now){
  const dt = Math.min(now - last, 100); last = now;
  if(!clock.paused){
    clock.t += dt * clock.rate;
    for(;;){
      let best = -1;
      for(let i=0;i<tasks.length;i++) if(tasks[i].at <= clock.t && (best < 0 || tasks[i].at < tasks[best].at)) best = i;
      if(best < 0) break;
      const t = tasks.splice(best,1)[0];
      t.fn();
    }
    if(G) drawTimer();
  }
  requestAnimationFrame(frame);
}
requestAnimationFrame(frame);

/* ---------- cài đặt ---------- */
const settings = Object.assign({ name:'', bots:4, level:'vua', winScore:15, speedUp:false, noPenalty:false },
  (() => { try { return JSON.parse(localStorage.getItem('banga.settings')) || {}; } catch(e){ return {}; } })());
function save(){ try { localStorage.setItem('banga.settings', JSON.stringify(settings)); } catch(e){} }

function chips(el, items, get, set){
  el.innerHTML = '';
  items.forEach(it => {
    const b = document.createElement('button');
    b.className = 'chip' + (it.wide ? ' wide' : '');
    b.innerHTML = it.html;
    b.setAttribute('aria-pressed', String(get() === it.value));
    b.addEventListener('click', () => { set(it.value); save(); renderSetup(); });
    el.appendChild(b);
  });
}
function renderSetup(){
  chips($('botCount'), [2,3,4,5,6,7].map(n => ({value:n, html:String(n)})), () => settings.bots, v => settings.bots = v);
  chips($('level'), Object.keys(Bots.LEVELS).map(k => ({value:k, wide:true, html:`${Bots.LEVELS[k].label}<small>${Bots.LEVELS[k].hint}</small>`})), () => settings.level, v => settings.level = v);
  chips($('winScore'), [15,10,5].map(n => ({value:n, wide:true, html:String(n)})), () => settings.winScore, v => settings.winScore = v);
  $('total').textContent = settings.bots + 1;
  $('speedUp').checked = settings.speedUp;
  $('noPenalty').checked = settings.noPenalty;
  const pv = $('preview'); pv.innerHTML = '';
  for(let i=0;i<=settings.bots;i++){
    const d = document.createElement('div');
    d.className = 'dot'; d.style.background = COLORS[i];
    d.textContent = i === 0 ? (settings.name || 'Bạn') : BOT_NAMES[i-1];
    pv.appendChild(d);
  }
}
$('name').value = settings.name;
$('name').addEventListener('input', e => { settings.name = e.target.value.trim(); save(); renderSetup(); });
$('speedUp').addEventListener('change', e => { settings.speedUp = e.target.checked; save(); });
$('noPenalty').addEventListener('change', e => { settings.noPenalty = e.target.checked; save(); });
$('startBtn').addEventListener('click', () => { Sound.c(); startGame(); });
renderSetup();

/* ---------- ván chơi ---------- */
const ME = 0;            // bạn luôn ngồi ghế 0 (giữa dưới)
let G = null;

function nameOf(i){ return i === ME ? 'Bạn' : G.state.players[i].name; }

function startGame(){
  const players = [{ id:'me', name: settings.name || 'Bạn', c: COLORS[0], me:true }];
  for(let i=0;i<settings.bots;i++) players.push({ id:'bot'+i, name: BOT_NAMES[i], c: COLORS[i+1] });
  const state = R.createGame(players, { winScore: settings.winScore, speedUp: settings.speedUp, penalty: !settings.noPenalty });
  if(G) G.stage.destroy();
  $('setup').classList.add('hidden');
  $('game').classList.remove('hidden');
  $('endOv').classList.add('hidden');
  $('pauseOv').classList.add('hidden');
  const stage = new Stage($('stage'), players);
  G = { state, stage, level: settings.level, turnId: 0, firing:false, bangAt:0, aimStart:0, ui:'intro', started: Date.now() };
  stage.onPick = i => { if(G.ui === 'aiming' && G.state.shooter === ME && !G.firing) fire(i, false); };
  stage.onLayout = updateInputHint;
  updateInputHint();
  $('modePill').textContent = `Chơi với bot · ${Bots.LEVELS[settings.level].label} · tới ${settings.winScore}` + (settings.noPenalty ? ' · không trừ' : '');
  clearTasks(); clock.t = 0; clock.paused = false;

  // Chọn người bắn đầu tiên: súng nhảy qua vài người rồi dừng.
  const n = players.length, first = state.shooter;
  stage.hint('Chọn ngẫu nhiên người bắn đầu tiên…');
  const hops = n + first + 1;
  for(let k=0;k<hops;k++){
    after(k*110, () => { stage.giveGun(k % n, false); Sound.tick(); });
  }
  after(hops*110 + 100, () => {
    stage.giveGun(first, true);
    stage.toast(first === ME ? '<span class="g">Bạn</span> bắn trước!' : `<b>${esc(nameOf(first))}</b> bắn trước!`, 1300);
  });
  after(hops*110 + 1400, beginTurn);
}

function updateInputHint(){
  if(!G) return;
  const touch = matchMedia('(pointer:coarse)').matches || G.stage.mode === 'mob';
  $('aBtn').classList.toggle('hidden', !touch);
  $('keyHint').classList.toggle('hidden', touch);
}

function beginTurn(){
  const st = G.state, stage = G.stage, tid = ++G.turnId;
  G.ui = 'aiming'; G.firing = false; G.aimStart = clock.t;
  stage.timerShow('aim', st.shooter === ME ? 'Chọn người bắn' : `${nameOf(st.shooter)} đang ngắm`);
  if(st.shooter === ME){
    stage.setPickable(true, ME);
    stage.hint('Bạn cầm súng! <b>Click</b> vào một người để bắn');
  } else {
    stage.setPickable(false);
    stage.hint(`<b>${esc(nameOf(st.shooter))}</b> đang ngắm…`);
    const plan = Bots.planShot(st, G.level);
    // ngắm lung tung cho sinh động
    const look = () => stage.aim(R.randomTarget(st), 260);
    after(350, () => { if(tid === G.turnId && !G.firing) look(); });
    if(plan.delayMs == null || plan.delayMs > 1400) after(1300, () => { if(tid === G.turnId && !G.firing) look(); });
    if(plan.delayMs != null) after(plan.delayMs, () => { if(tid === G.turnId) fire(plan.target, false); });
  }
  after(st.cfg.aimMs, () => { if(tid === G.turnId && G.ui === 'aiming') fire(R.randomTarget(st), true); });
}

function fire(target, auto){
  if(G.firing || G.ui !== 'aiming') return;
  const st = G.state, stage = G.stage, tid = G.turnId;
  G.firing = true;
  stage.setPickable(false);
  if(auto) stage.timerLabel('Hết giờ, bắn bừa!');
  stage.aim(target, 180);
  after(200, () => {
    if(tid !== G.turnId) return;
    const res = R.shoot(st, target);
    if(!res.ok) return;
    G.ui = 'window'; G.bangAt = clock.t;
    Sound.bang();
    stage.bang(st.shooter, target);
    stage.timerShow('aa', 'Bấm Á!');
    stage.hint(`Ai ngồi cạnh <b>${esc(nameOf(target))}</b> thì bấm Á!`);
    for(let i=0;i<st.players.length;i++){
      if(i === ME) continue;
      const t = Bots.planReaction(st, i, G.level);
      if(t != null) after(t, () => { if(tid === G.turnId) press(i); });
    }
    after(res.windowMs, () => { if(tid === G.turnId) endWindow(); });
  });
}

function press(i){
  if(!G) return;
  if(i === ME) pressAnim();
  if(G.ui !== 'window') return;
  const r = R.pressA(G.state, i, clock.t - G.bangAt);
  if(!r) return;
  Sound.aa();
  G.stage.yell(i);
  G.stage.aura(i, r.correct ? 'green' : 'red');
  if(!r.correct) G.stage.float(i, G.state.cfg.penalty ? '−1' : 'Sai!', 'minus', .75, .45);
}

function pressAnim(){
  const b = $('aBtn').classList.contains('hidden') ? $('keyCap') : $('aBtn');
  b.animate([{transform:'translateY(0)'},{transform:'translateY(4px) scale(.94)',filter:'brightness(1.15)'},{transform:'translateY(0)'}], {duration:220});
}

const REASON = { target_pressed:'lỡ kêu Á!', late:'không kịp!', wrong_press:'bấm nhầm!' };

function endWindow(){
  const st = G.state, stage = G.stage, tid = G.turnId;
  const res = R.resolve(st);
  G.ui = 'result';
  stage.timerSet(0, 0); stage.timerLabel('Hết giờ!'); stage.timerShake();
  stage.hint('');
  let anyLate = false;
  res.wrong.forEach(w => {
    if(w.reason === 'late'){
      anyLate = true;
      stage.aura(w.player, 'red');
      if(st.cfg.penalty) stage.float(w.player, '−1', 'minus');
      stage.float(w.player, 'Chậm!', 'late', 0, st.cfg.penalty ? -.55 : 0);
    }
  });
  if(res.wrong.length) Sound.fail();
  // điểm người sai giảm ngay
  res.wrong.forEach(w => stage.setScore(w.player, res.after[w.player]));

  let t = anyLate ? 550 : 350;
  after(t, () => { if(tid === G.turnId) stage.timerOff(); });
  for(let k=0;k<res.shooterGain;k++){
    after(t + k*260, () => {
      if(tid !== G.turnId) return;
      Sound.ding();
      stage.float(res.shooter, '+1', 'plus', (k - (res.shooterGain-1)/2)*.45);
      stage.setScore(res.shooter, Math.min(res.before[res.shooter] + k + 1, res.after[res.shooter]));
    });
  }
  t += res.shooterGain*260 + 250;

  after(t, () => {
    if(tid !== G.turnId) return;
    stage.toast(summary(res), 1500);
  });
  after(t + 1500, () => {
    if(tid !== G.turnId) return;
    if(st.phase === 'over') return showEnd();
    stage.aurasOff();
    stage.passGun(res.shooter, res.target);
    after(750, () => { if(tid !== G.turnId) return; R.nextTurn(st); beginTurn(); });
  });
}

function summary(res){
  const who = i => i === ME ? 'Bạn' : esc(nameOf(i));
  if(res.nobody) return '<span class="g">Không ai dính!</span>';
  const lines = res.wrong.map(w => `<span class="r">${who(w.player)} ${REASON[w.reason]}</span>`).join(' · ');
  const tail = res.shooterWrong
    ? `<span class="r">${who(res.shooter)} sai nên không được điểm</span>`
    : (res.shooterGain ? `<span class="g">${who(res.shooter)} +${res.shooterGain}</span>` : '');
  return lines + (tail ? '<br>' + tail : '');
}

function showEnd(){
  const st = G.state, w = st.winner;
  G.ui = 'over';
  G.stage.aurasOff(); G.stage.hint(''); G.stage.timerOff();
  Sound.win();
  $('winnerChar').innerHTML = circleSVG(st.players[w].c, 'win') + CROWN;
  $('winTitle').innerHTML = w === ME ? '<b>Bạn</b> thắng rồi!' : `<b>${esc(st.players[w].name)}</b> thắng!`;
  const rk = $('rank'); rk.innerHTML = '';
  R.ranking(st).forEach((r, idx) => {
    const li = document.createElement('li');
    if(r.player === ME && st.players[ME].name !== 'Bạn') li.className = 'me';
    li.innerHTML = `<span class="pos">${idx+1}</span><span class="sw" style="background:${st.players[r.player].c}"></span><span class="nm"></span><span class="sc">${r.score}</span>`;
    li.querySelector('.nm').textContent = st.players[r.player].name;
    rk.appendChild(li);
  });
  const mins = Math.max(1, Math.round((Date.now() - G.started)/60000));
  $('stats').textContent = `${st.turn} lượt bắn · khoảng ${mins} phút`;
  $('endOv').classList.remove('hidden');
  confetti();
}

function confetti(){
  const card = $('endOv');
  for(let i=0;i<40;i++){
    const c = document.createElement('div');
    c.className = 'confetti';
    c.style.left = Math.random()*100 + '%';
    c.style.background = COLORS[i % COLORS.length];
    card.appendChild(c);
    c.animate([{transform:`translateY(0) rotate(0)`},{transform:`translateY(${innerHeight+60}px) rotate(${(Math.random()*2-1)*720}deg)`}],
      {duration:1800 + Math.random()*1600, delay: Math.random()*600, easing:'cubic-bezier(.3,.5,.6,1)', fill:'forwards'})
      .finished.then(() => c.remove(), () => {});
  }
}

/* ---------- tạm dừng, menu ---------- */
function setPause(on){
  if(!G || G.ui === 'over') return;
  clock.paused = on;
  $('pauseOv').classList.toggle('hidden', !on);
}
function toMenu(){
  clock.paused = true; clearTasks();
  if(G){ G.stage.destroy(); G = null; }
  $('game').classList.add('hidden');
  $('setup').classList.remove('hidden');
  renderSetup();
}
$('pauseBtn').addEventListener('click', () => setPause(!clock.paused));
$('resumeBtn').addEventListener('click', () => setPause(false));
$('quitBtn').addEventListener('click', toMenu);
$('againBtn').addEventListener('click', () => { Sound.c(); startGame(); });
$('menuBtn').addEventListener('click', toMenu);
document.addEventListener('visibilitychange', () => { if(document.hidden && G && G.ui !== 'over') setPause(true); });

/* ---------- điều khiển ---------- */
$('aBtn').addEventListener('pointerdown', e => { e.preventDefault(); Sound.c(); press(ME); });
$('keyCap').addEventListener('pointerdown', e => { e.preventDefault(); Sound.c(); press(ME); });
document.addEventListener('keydown', e => {
  if(e.target.tagName === 'INPUT'){
    if(e.key === 'Enter') $('startBtn').click();
    return;
  }
  if(!$('setup').classList.contains('hidden')){
    if(e.key === 'Enter'){ e.preventDefault(); $('startBtn').click(); }
    return;
  }
  if(e.key === ' ' || e.code === 'Space'){
    e.preventDefault();
    if(e.repeat || clock.paused) return;
    Sound.c(); press(ME);
  } else if(e.key === 'p' || e.key === 'P' || e.key === 'Escape'){
    e.preventDefault(); setPause(!clock.paused);
  } else if(e.key === 'Enter' && G && G.ui === 'over'){
    $('againBtn').click();
  }
});

function drawTimer(){
  const st = G.state;
  if(G.ui === 'aiming' && !G.firing){
    const left = st.cfg.aimMs - (clock.t - G.aimStart);
    G.stage.timerSet(left / st.cfg.aimMs, left);
  } else if(G.ui === 'window'){
    const left = st.windowMs - (clock.t - G.bangAt);
    G.stage.timerSet(left / st.windowMs, left);
  }
}

// cho kiểm thử
window.BangA = { get G(){ return G; }, clock, press, settings, startGame, toMenu };
})();
