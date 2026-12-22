/*
 * Bằng Á: cách bot chơi. Chỉ trả về kế hoạch (bắn ai, bấm Á lúc nào),
 * không tự hẹn giờ. Phần điều khiển đặt lịch theo kế hoạch này.
 */
(function (root, factory) {
  if (typeof module === 'object' && module.exports) module.exports = factory(require('./rules.js'));
  else root.BangABots = factory(root.BangARules);
})(typeof self !== 'undefined' ? self : this, function (Rules) {
  'use strict';

  /*
   * Độ nhạy của bot.
   * react      : khoảng thời gian phản ứng (ms tính từ BANG) khi phải bấm Á.
   *              Phần trên vượt 2 giây nghĩa là đôi khi bot không kịp.
   * forget     : xác suất bot "đơ", quên bấm hẳn.
   * targetSlip : xác suất bot bị bắn lỡ miệng kêu Á.
   * otherSlip  : xác suất bot ngồi ngoài bấm nhầm.
   * aim        : bot nghĩ bao lâu trước khi bắn (ms).
   * stall      : xác suất bot câu giờ tới hết 5 giây.
   */
  const LEVELS = {
    cham: { label: 'Chậm', hint: 'Dễ thắng, hay quên và hay lỡ miệng', react: [650, 2300], forget: 0.08, targetSlip: 0.14, otherSlip: 0.04, aim: [1200, 3800], stall: 0.08 },
    vua: { label: 'Vừa', hint: 'Phản xạ như người thường', react: [420, 1700], forget: 0.05, targetSlip: 0.08, otherSlip: 0.025, aim: [800, 3000], stall: 0.05 },
    nhanh: { label: 'Nhanh', hint: 'Phản xạ nhanh, ít khi sai', react: [260, 950], forget: 0.02, targetSlip: 0.04, otherSlip: 0.01, aim: [500, 2200], stall: 0.03 },
  };

  function lerp(a, b, k) { return a + (b - a) * k; }
  // Phân bố tam giác: hay rơi vào giữa khoảng, thỉnh thoảng ra hai đầu.
  function tri(range, rng) { return lerp(range[0], range[1], (rng() + rng()) / 2); }

  /** Bot đang cầm súng: chờ bao lâu rồi bắn ai. delayMs null = để hết giờ tự bắn. */
  function planShot(state, levelKey, rng) {
    rng = rng || Math.random;
    const L = LEVELS[levelKey] || LEVELS.vua;
    const last = state.lastResult;
    let target;
    // 30% bắn trả người vừa bắn mình cho có "thù".
    if (last && last.shooter !== state.shooter && rng() < 0.3) target = last.shooter;
    else target = Rules.randomTarget(state, rng);
    const delayMs = rng() < L.stall ? null : Math.round(tri(L.aim, rng));
    return { target: target, delayMs: delayMs };
  }

  /** Bot ở ghế i sẽ bấm Á lúc nào trong cửa sổ này (ms từ BANG), null là không bấm. */
  function planReaction(state, i, levelKey, rng) {
    rng = rng || Math.random;
    const L = LEVELS[levelKey] || LEVELS.vua;
    const role = Rules.roleOf(state, i);
    if (role === 'neighbor') {
      if (rng() < L.forget) return null;
      return Math.round(tri(L.react, rng));
    }
    if (role === 'target') {
      return rng() < L.targetSlip ? Math.round(lerp(180, 900, rng())) : null;
    }
    return rng() < L.otherSlip ? Math.round(lerp(250, 1300, rng())) : null;
  }

  return { LEVELS: LEVELS, planShot: planShot, planReaction: planReaction };
});
