const assert = require('assert');
const R = require(__dirname + '/../js/rules.js');
const B = require(__dirname + '/../js/bots.js');
const P = n => Array.from({length:n}, (_,i)=>({id:i,name:'P'+i}));
function game(n, shooter, scores){ const s = R.createGame(P(n)); s.shooter = shooter; if(scores) s.scores = scores.slice(); return s; }

// 6 players: shooter 0 shoots 3; neighbours 2,4
let s = game(6, 0);
R.shoot(s, 3);
assert.deepStrictEqual(R.mustPress(s).sort(), [2,4]);
assert.equal(R.pressA(s, 2, 500).correct, true);
assert.equal(R.pressA(s, 2, 600), null);           // only first press
assert.equal(R.pressA(s, 3, 700).correct, false);  // target slip
assert.equal(R.pressA(s, 4, 2100), null);          // after window = not counted
let r = R.resolve(s);
assert.deepStrictEqual(r.wrong.map(w=>w.player+':'+w.reason).sort(), ['3:target_pressed','4:late']);
assert.equal(r.shooterGain, 2);
assert.deepStrictEqual(s.scores, [2,0,0,0,0,0]);  // no negative
R.nextTurn(s); assert.equal(s.shooter, 3);

// nobody wrong
s = game(5, 1, [3,3,3,3,3]); R.shoot(s, 3); R.pressA(s,2,300); R.pressA(s,4,400);
r = R.resolve(s); assert.equal(r.nobody, true); assert.deepStrictEqual(s.scores,[3,3,3,3,3]);

// outsider wrong press
s = game(6, 0, [1,1,1,1,1,1]); R.shoot(s, 3); R.pressA(s,2,300); R.pressA(s,4,400); R.pressA(s,5,500); R.pressA(s,0,500);
r = R.resolve(s); assert.equal(r.shooterWrong, true); assert.equal(r.shooterGain, 0);
assert.deepStrictEqual(s.scores,[0,1,1,1,1,0]);

// 3 players: shooter is neighbour. shooter late -> -1, no gain even if others wrong
s = game(3, 0, [5,5,5]); R.shoot(s, 1); R.pressA(s, 1, 200); // target slips, shooter 0 & 2 must press; 2 presses, 0 does not
R.pressA(s,2,300);
r = R.resolve(s); assert.deepStrictEqual(s.scores,[4,4,5]);
// 3 players: shooter presses, target slips -> shooter +1
s = game(3, 0, [5,5,5]); R.shoot(s, 1); R.pressA(s,0,300); R.pressA(s,2,300); R.pressA(s,1,350);
r = R.resolve(s); assert.deepStrictEqual(s.scores,[6,4,5]);

// win at 15
s = game(4, 0, [14,0,0,0]); R.shoot(s, 2); R.pressA(s,1,300);
r = R.resolve(s); assert.equal(r.winner, 0); assert.equal(s.phase,'over'); assert.equal(R.nextTurn(s), false);

// shoot rules
s = game(4, 0); assert.equal(R.shoot(s,0).ok,false); assert.equal(R.shoot(s,9).ok,false);
for(let k=0;k<200;k++){ const t=R.randomTarget(s); assert(t!==0 && t>=0 && t<4); }
// speedUp
s = R.createGame(P(4),{speedUp:true}); s.scores=[7,0,0,0]; s.shooter=1; assert.equal(R.shoot(s,2).windowMs,1500);
assert.throws(()=>R.createGame(P(2)));

// bot sim: full game finishes
for (const lv of Object.keys(B.LEVELS)) for (const n of [3,5,8]) {
  s = R.createGame(P(n)); let turns=0;
  while (s.phase!=='over' && turns<200000) {
    const plan = B.planShot(s, lv); R.shoot(s, plan.target);
    for (let i=0;i<n;i++){ const t=B.planReaction(s,i,lv); if(t!=null) R.pressA(s,i,t); }
    R.resolve(s); if (s.phase==='result') R.nextTurn(s); turns++;
  }
  assert.equal(s.phase,'over'); console.log(lv, n, 'người: hết ván sau', turns, 'lượt');
}
console.log('OK');

// penalty off: wrong players keep their points, shooter still gains
{
  const s2 = R.createGame(P(6), { penalty: false }); s2.shooter = 0; s2.scores = [1,1,1,1,1,1];
  R.shoot(s2, 3); R.pressA(s2, 3, 300); R.pressA(s2, 2, 300);
  const r2 = R.resolve(s2);
  assert.deepStrictEqual(s2.scores, [3,1,1,1,1,1]); assert.equal(r2.shooterGain, 2);
  console.log('penalty off OK');
}
