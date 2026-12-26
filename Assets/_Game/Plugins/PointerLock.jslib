mergeInto(LibraryManager.library, {
  BayBay_ReadKeys: function (held, pressed) {
    var keys = window.bayBay && window.bayBay.keys;
    HEAP32[held >> 2] = keys ? keys.held : 0;
    HEAP32[pressed >> 2] = keys ? keys.pressed : 0;
    if (keys) keys.pressed = 0;
    return keys ? 1 : 0;
  },
  BayBay_PointerLocked: function () { return document.pointerLockElement ? 1 : 0; },
  // Phần xử lý nằm trong index.html (window.bayBay): trình duyệt chỉ cho khóa chuột và toàn màn hình ngay sau một cú bấm.
  BayBay_Play: function (on) { if (window.bayBay) window.bayBay.play(!!on); },
  BayBay_Fullscreen: function () { if (window.bayBay) window.bayBay.full(true); }
});
