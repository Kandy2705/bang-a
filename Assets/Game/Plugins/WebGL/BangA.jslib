// Cầu nối giữa Unity và trình duyệt: WebSocket, ô nhập chữ thật của trình duyệt, chép mã, kiểm tra bản mới.
var BangALib = {
  $BA: {
    ws: null, state: 0, inbox: [], why: "",          // state: 0 chưa nối, 1 đang nối, 2 đã nối, 3 đã đứt
    fields: {}, box: null, cur: null, outbox: {}, wired: false,

    str: function (s) { return stringToNewUTF8(s); },

    // Ô nhập: Unity báo vị trí từng ô; chạm vào đúng chỗ đó thì mở <input> thật ngay trong sự kiện chạm
    // (iPhone chỉ bật bàn phím khi focus trong sự kiện chạm). Nhờ vậy gõ tiếng Việt và dán được.
    actx: null, mix: null, mic: null, src: null, meter: null, micState: 0,   // micState: 0 tắt, 1 đang hỏi, 2 mở, 3 bị từ chối
    mixer: function () {
      if (BA.actx) return;
      BA.actx = new (window.AudioContext || window.webkitAudioContext)();
      BA.mix = BA.actx.createMediaStreamDestination();
      BA.meter = BA.actx.createAnalyser(); BA.meter.fftSize = 512;
      BA.meter.connect(BA.mix);
    },
    wake: function () { if (BA.actx && BA.actx.state !== "running") BA.actx.resume(); },
    micOff: function () {
      if (BA.src) { BA.src.disconnect(); BA.src = null; }
      if (BA.mic) { BA.mic.getTracks().forEach(function (t) { t.stop(); }); BA.mic = null; }   // tắt hẳn mic, đèn mic của trình duyệt cũng tắt
    },

    wire: function () {
      if (BA.wired) return;
      BA.wired = true;
      var open = function (e) {
        var c = Module["canvas"];
        if (e.target !== c) return;
        var r = c.getBoundingClientRect();
        var t = e.changedTouches ? e.changedTouches[0] : e;
        var x = (t.clientX - r.left) / r.width, y = (t.clientY - r.top) / r.height;
        for (var id in BA.fields) {
          var f = BA.fields[id];
          if (f.on && x >= f.x && x <= f.x + f.w && y >= f.y && y <= f.y + f.h) { if (BA.cur != id) BA.show(id); e.preventDefault(); return; }
        }
        c.focus();
      };
      // Unity chặn click giả lập trên màn cảm ứng nên phải nghe cả touchend; nghe trước Unity (capture)
      window.addEventListener("click", open, true);
      window.addEventListener("touchend", open, { capture: true, passive: false });
      var leave = function (e) { if (BA.cur && e.target !== BA.box) BA.box.blur(); };
      window.addEventListener("touchstart", leave, true);
      window.addEventListener("mousedown", leave, true);
      window.addEventListener("resize", function () { if (BA.cur) BA.place(); });
    },
    place: function () {
      var f = BA.fields[BA.cur], r = Module["canvas"].getBoundingClientRect(), s = BA.box.style;
      s.left = r.left + f.x * r.width + "px"; s.top = r.top + f.y * r.height + "px";
      s.width = f.w * r.width + "px"; s.height = f.h * r.height + "px";
      s.fontSize = Math.max(16, f.h * r.height * 0.45) + "px";   // dưới 16px thì iPhone tự phóng to trang
      s.borderRadius = f.h * r.height * 0.3 + "px";
    },
    show: function (id) {
      if (!BA.box) {
        var b = BA.box = document.createElement("input");
        b.type = "text"; b.autocomplete = "off"; b.spellcheck = false;
        b.setAttribute("autocorrect", "off");
        b.style.cssText = "position:fixed;z-index:10;box-sizing:border-box;border:3px solid #FFB400;outline:none;background:#fff;color:#3A2530;text-align:center;font-family:inherit;font-weight:700;padding:0 12px;display:none";
        document.body.appendChild(b);
        b.addEventListener("input", function () { if (BA.cur) BA.outbox[BA.cur] = b.value; });
        b.addEventListener("keydown", function (e) {
          e.stopPropagation();
          if (e.key === "Enter" && !e.isComposing) b.blur();
        });
        b.addEventListener("blur", function () {
          if (BA.cur) BA.outbox[BA.cur] = b.value;
          BA.cur = null; b.style.display = "none";
        });
      }
      var f = BA.fields[id];
      BA.cur = id; BA.box.maxLength = f.limit > 0 ? f.limit : 100;
      BA.box.autocapitalize = f.upper ? "characters" : "words";
      BA.box.value = f.text; BA.box.style.display = "block";
      BA.place(); BA.box.focus(); BA.box.select();
    }
  },

  // Thư viện Vivox gọi ngược về C# bằng Module.dynCall_vi / dynCall_vd, Unity bản mới không còn tạo sẵn.
  // Thiếu thì không vào được kênh nói, nên tự thêm khi chưa có.
  BangA_FixVivox__deps: ["$Vivox"],
  BangA_FixVivox: function () {
    // Mặc định Vivox web xin mic ngay khi vào phòng, và nút tắt mic của nó không có tác dụng (mic vẫn phát).
    // Thay bằng một luồng im lặng: vào phòng là nghe được mà không hỏi mic; chỉ khi bấm mở mới xin mic và nối vào.
    Vivox.initUserMedia = function () { BA.mixer(); Vivox.onGetUserMediaSuccess(BA.mix.stream); };
    window.addEventListener("click", BA.wake, true);
    window.addEventListener("touchend", BA.wake, true);
    if (!Module["dynCall_vi"]) Module["dynCall_vi"] = function (cb, a) { {{{ makeDynCall("vi", "cb") }}}(a); };
    if (!Module["dynCall_vd"]) Module["dynCall_vd"] = function (cb, a) { {{{ makeDynCall("vd", "cb") }}}(a); };
  },

  BangA_Mic: function (on) {
    BA.micOff();
    if (!on) { BA.micState = 0; return; }
    BA.mixer(); BA.wake();
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) { BA.micState = 3; return; }
    BA.micState = 1;
    navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true } }).then(function (st) {
      if (BA.micState !== 1) { st.getTracks().forEach(function (t) { t.stop(); }); return; }   // đã tắt trong lúc chờ hỏi
      BA.mic = st; BA.src = BA.actx.createMediaStreamSource(st); BA.src.connect(BA.meter);
      BA.micState = 2;
    }).catch(function (e) { console.warn("[Voice] " + e); if (BA.micState === 1) BA.micState = 3; });
  },
  BangA_MicState: function () { return BA.micState; },
  BangA_MicLevel: function () {
    if (BA.micState !== 2) return 0;
    var d = BA.levels || (BA.levels = new Float32Array(512)), sum = 0;
    BA.meter.getFloatTimeDomainData(d);
    for (var i = 0; i < d.length; i++) sum += d[i] * d[i];
    return Math.min(1, Math.sqrt(sum / d.length) * 4);
  },

  BangA_ServerUrl: function () { return BA.str((window.BANGA && window.BANGA.server) || ""); },

  BangA_WsOpen: function (url) {
    if (BA.ws) { BA.ws.onclose = BA.ws.onmessage = BA.ws.onopen = null; try { BA.ws.close(); } catch (e) {} }
    BA.inbox = []; BA.why = ""; BA.state = 1;
    var ws;
    try { ws = BA.ws = new WebSocket(UTF8ToString(url)); } catch (e) { BA.ws = null; BA.state = 3; BA.why = "" + e.message; return; }
    ws.onopen = function () { BA.state = 2; };
    ws.onmessage = function (e) { if (typeof e.data === "string") BA.inbox.push(e.data); };
    ws.onclose = function () { BA.state = 3; };
  },
  BangA_WsState: function () { return BA.state; },
  BangA_WsSend: function (s) { if (BA.state === 2 && BA.ws.readyState === 1) BA.ws.send(UTF8ToString(s)); },
  BangA_WsRecv: function () { return BA.inbox.length ? BA.str(BA.inbox.shift()) : 0; },
  BangA_WsClose: function () {
    if (BA.ws) { BA.ws.onclose = BA.ws.onmessage = BA.ws.onopen = null; try { BA.ws.close(1000, "bye"); } catch (e) {} }
    BA.ws = null; BA.state = 0; BA.inbox = [];
  },

  BangA_Field: function (id, x, y, w, h, on, limit, upper, text) {
    BA.wire();
    BA.fields[id] = { x: x, y: y, w: w, h: h, on: !!on, limit: limit, upper: !!upper, text: UTF8ToString(text) };
    if (BA.cur == id) { if (on) BA.place(); else BA.box.blur(); }
  },
  BangA_FieldText: function (id) {
    if (!(id in BA.outbox)) return 0;
    var v = BA.outbox[id]; delete BA.outbox[id];
    return BA.str(v);
  },

  // Ngón tay là cách điều khiển chính (điện thoại, máy tính bảng, kể cả iPad tự nhận là máy Mac)
  BangA_IsTouch: function () { return window.matchMedia && matchMedia("(pointer: coarse)").matches ? 1 : 0; },

  BangA_Copy: function (s) {
    var t = UTF8ToString(s);
    var old = function () {
      var a = document.createElement("textarea");
      a.value = t; a.style.position = "fixed"; a.style.opacity = "0";
      document.body.appendChild(a); a.select();
      try { document.execCommand("copy"); } catch (e) {}
      a.remove();
    };
    if (navigator.clipboard && window.isSecureContext) navigator.clipboard.writeText(t).catch(old); else old();
  },

  // Có bản mới trên web thì nạp lại trang. Chỉ gọi khi đang ở màn chính, không bao giờ giữa ván.
  BangA_CheckUpdate: function () { if (window.BANGA && window.BANGA.checkUpdate) window.BANGA.checkUpdate(); },
  // Trả về 1 nếu trang đang được nạp lại; 0 nếu vừa thử rồi mà vẫn lệch (server hoặc web đang cập nhật dở).
  BangA_ReloadForUpdate: function () {
    var k = "banga.reloadAt", last = 0;
    try { last = +sessionStorage.getItem(k) || 0; sessionStorage.setItem(k, Date.now()); } catch (e) { return 0; }
    if (Date.now() - last < 60000) return 0;
    location.reload();
    return 1;
  }
};
autoAddDeps(BangALib, "$BA");
mergeInto(LibraryManager.library, BangALib);
