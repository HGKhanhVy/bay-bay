mergeInto(LibraryManager.library, {
  BayBay_PointerLocked: function () { return document.pointerLockElement ? 1 : 0; },
  // Phần xử lý nằm trong index.html (window.bayBay): trình duyệt chỉ cho khóa chuột và toàn màn hình ngay sau một cú bấm.
  BayBay_Play: function (on) { if (window.bayBay) window.bayBay.play(!!on); },
  BayBay_Fullscreen: function () { if (window.bayBay) window.bayBay.full(true); }
});
