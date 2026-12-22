/*
 * Bằng Á: luật chơi thuần, không đụng tới màn hình, âm thanh hay đồng hồ.
 * Cùng một file chạy được trong trình duyệt (window.BangARules) và trên Node
 * (require('./rules.js')), để sau này server online dùng lại.
 *
 * Thời gian luôn do bên gọi đưa vào: pressA nhận số ms tính từ lúc BANG.
 * Mọi hàm nhận state và sửa trực tiếp state đó, rồi trả về kết quả.
 */
(function (root, factory) {
  if (typeof module === 'object' && module.exports) module.exports = factory();
  else root.BangARules = factory();
})(typeof self !== 'undefined' ? self : this, function () {
  'use strict';

  const DEFAULTS = {
    winScore: 15,      // chạm 15 là thắng
    aimMs: 5000,       // người bắn có 5 giây để chọn, hết giờ thì tự bắn
    windowMs: 2000,    // cửa sổ bấm Á
    speedUp: false,    // bật thì rút ngắn cửa sổ theo điểm người dẫn đầu (GDD mục 6)
    penalty: true,     // người sai bị -1 (luật GDD). Tắt thì chỉ người bắn được cộng.
    minPlayers: 3,
    maxPlayers: 8,
  };

  /** Cửa sổ bấm Á cho lượt sắp tới. */
  function windowMsFor(state) {
    const cfg = state.cfg;
    if (!cfg.speedUp) return cfg.windowMs;
    const lead = Math.max.apply(null, state.scores);
    if (lead >= 10) return 1000;
    if (lead >= 5) return 1500;
    return 2000;
  }

  /** Hai ghế ngồi cạnh ghế i trên vòng tròn. */
  function neighbors(n, i) {
    return [(i - 1 + n) % n, (i + 1) % n];
  }

  /**
   * Tạo ván mới. players: [{id, name, ...}] theo thứ tự ghế quanh vòng.
   * Người bắn đầu tiên được chọn ngẫu nhiên.
   */
  function createGame(players, opts, rng) {
    rng = rng || Math.random;
    const cfg = Object.assign({}, DEFAULTS, opts || {});
    const n = players.length;
    if (n < cfg.minPlayers || n > cfg.maxPlayers) {
      throw new Error('Cần từ ' + cfg.minPlayers + ' tới ' + cfg.maxPlayers + ' người chơi');
    }
    return {
      cfg: cfg,
      players: players.map(function (p) { return Object.assign({}, p); }),
      scores: players.map(function () { return 0; }),
      phase: 'aiming',          // aiming → window → result → aiming … → over
      turn: 1,
      shooter: Math.floor(rng() * n),
      target: null,
      windowMs: cfg.windowMs,
      presses: {},              // ghế → ms tính từ lúc BANG (chỉ lần bấm đầu)
      lastResult: null,
      winner: null,
    };
  }

  /**
   * Vai trò của ghế i trong cửa sổ Á hiện tại.
   * 'target'  : người bị bắn, không được bấm.
   * 'neighbor': ngồi cạnh người bị bắn, phải bấm (kể cả khi đó là người bắn).
   * 'other'   : không được bấm.
   */
  function roleOf(state, i) {
    if (state.target == null) return 'other';
    if (i === state.target) return 'target';
    const nb = neighbors(state.players.length, state.target);
    return nb.indexOf(i) >= 0 ? 'neighbor' : 'other';
  }

  function mustPress(state) {
    return neighbors(state.players.length, state.target);
  }

  /** Người bắn chọn target. Mở cửa sổ Á. */
  function shoot(state, target) {
    if (state.phase !== 'aiming') return { ok: false, error: 'not_aiming' };
    if (!(target >= 0 && target < state.players.length)) return { ok: false, error: 'bad_target' };
    if (target === state.shooter) return { ok: false, error: 'self' };
    state.target = target;
    state.presses = {};
    state.windowMs = windowMsFor(state);
    state.phase = 'window';
    return { ok: true, target: target, windowMs: state.windowMs, mustPress: mustPress(state) };
  }

  /** Mục tiêu ngẫu nhiên khi hết 5 giây. */
  function randomTarget(state, rng) {
    rng = rng || Math.random;
    const n = state.players.length;
    let t = Math.floor(rng() * (n - 1));
    if (t >= state.shooter) t++;
    return t;
  }

  /**
   * Ghế i bấm Á lúc tMs (tính từ BANG). Chỉ lần bấm đầu trong cửa sổ được tính.
   * Trả về null nếu không tính, hoặc {player, role, correct} để hiện hiệu ứng ngay.
   */
  function pressA(state, i, tMs) {
    if (state.phase !== 'window') return null;
    if (state.presses[i] != null) return null;
    if (tMs < 0 || tMs > state.windowMs) return null;
    state.presses[i] = tMs;
    const role = roleOf(state, i);
    return { player: i, role: role, correct: role === 'neighbor', tMs: tMs };
  }

  /**
   * Đóng cửa sổ Á và tính điểm.
   *  - Người bị bắn lỡ bấm: sai.
   *  - Người ngồi cạnh không bấm kịp: sai.
   *  - Người ngoài bấm nhầm: sai.
   *  Mỗi người sai -1 (không xuống dưới 0). Người bắn +1 cho mỗi người sai khác,
   *  trừ khi chính người bắn cũng sai (ví dụ ván 3 người không bấm kịp): khi đó
   *  người bắn chỉ bị -1 và không được +1 nào.
   */
  function resolve(state) {
    if (state.phase !== 'window') return null;
    const n = state.players.length;
    const shooter = state.shooter, target = state.target;
    const wrong = [];
    const correct = [];
    for (let i = 0; i < n; i++) {
      const role = roleOf(state, i);
      const pressed = state.presses[i] != null;
      if (role === 'target' && pressed) wrong.push({ player: i, reason: 'target_pressed' });
      else if (role === 'neighbor' && !pressed) wrong.push({ player: i, reason: 'late' });
      else if (role === 'other' && pressed) wrong.push({ player: i, reason: 'wrong_press' });
      else if (role === 'neighbor' && pressed) correct.push(i);
    }
    const shooterWrong = wrong.some(function (w) { return w.player === shooter; });
    const shooterGain = shooterWrong ? 0 : wrong.length;

    const before = state.scores.slice();
    const delta = state.scores.map(function () { return 0; });
    if (state.cfg.penalty) wrong.forEach(function (w) { delta[w.player] -= 1; });
    delta[shooter] += shooterGain;
    state.scores = state.scores.map(function (s, i) { return Math.max(0, s + delta[i]); });

    let winner = null;
    for (let i = 0; i < n; i++) {
      if (state.scores[i] >= state.cfg.winScore && (winner == null || state.scores[i] > state.scores[winner])) winner = i;
    }

    const result = {
      turn: state.turn,
      shooter: shooter,
      target: target,
      wrong: wrong,
      correct: correct,
      shooterWrong: shooterWrong,
      shooterGain: shooterGain,
      before: before,
      after: state.scores.slice(),
      nobody: wrong.length === 0,
      winner: winner,
    };
    state.lastResult = result;
    if (winner != null) {
      state.winner = winner;
      state.phase = 'over';
    } else {
      state.phase = 'result';
    }
    return result;
  }

  /** Lượt sau: người vừa bị bắn cầm súng. */
  function nextTurn(state) {
    if (state.phase !== 'result') return false;
    state.shooter = state.target;
    state.target = null;
    state.presses = {};
    state.turn += 1;
    state.phase = 'aiming';
    return true;
  }

  /** Bảng xếp hạng: [{player, score}] điểm cao trước. */
  function ranking(state) {
    return state.scores
      .map(function (s, i) { return { player: i, score: s }; })
      .sort(function (a, b) { return b.score - a.score || a.player - b.player; });
  }

  return {
    DEFAULTS: DEFAULTS,
    createGame: createGame,
    neighbors: neighbors,
    roleOf: roleOf,
    mustPress: mustPress,
    windowMsFor: windowMsFor,
    shoot: shoot,
    randomTarget: randomTarget,
    pressA: pressA,
    resolve: resolve,
    nextTurn: nextTurn,
    ranking: ranking,
  };
});
