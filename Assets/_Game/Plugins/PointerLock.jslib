mergeInto(LibraryManager.library, {
  BayBay_PointerLocked: function () { return document.pointerLockElement ? 1 : 0; },
  // Gọi ngay sau cú bấm nút nên trình duyệt vẫn cho phép; bị từ chối thì index.html đã bỏ qua lỗi.
  BayBay_LockPointer: function () { var c = document.getElementById("game"); if (c && c.requestPointerLock && !document.pointerLockElement) c.requestPointerLock(); }
});
