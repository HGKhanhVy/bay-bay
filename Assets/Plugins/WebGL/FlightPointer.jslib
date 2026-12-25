// WebGL only. Keep the browser's pointer lock and the virtual sight separate.
mergeInto(LibraryManager.library, {
  BayBay_SetFlightPointer: function (enabled) {
    var canvas = Module['canvas'];
    var p = Module['bayBayPointer'];
    if (!p) {
      if (!enabled) return;
      p = Module['bayBayPointer'] = { active: false, captured: false, dx: 0, dy: 0 };
      p.supported = !!(canvas.requestPointerLock && document.exitPointerLock);
      p.request = function () {
        if (!p.active || !p.supported || p.captured || p.pending || document.pointerLockElement) return;
        p.pending = true;
        function failed() {
          p.pending = false;
          if (p.clicked) p.denied = true;
        }
        try {
          var result = canvas.requestPointerLock();
          if (result && result.catch) result.catch(failed);
        } catch (_) { failed(); }
      };
      // A remote match can start without a user gesture. Retry on an actual canvas click.
      canvas.addEventListener('mousedown', function (event) {
        if (!p.active || !p.supported || p.captured || p.denied || event.button !== 0) return;
        p.clicked = true;
        p.request();
      }, true);
      document.addEventListener('pointerlockerror', function () {
        if (!p.pending) return;
        p.pending = false;
        if (p.clicked) p.denied = true;
      });
      document.addEventListener('pointerlockchange', function () {
        p.pending = false;
        if (document.pointerLockElement !== canvas) return;
        if (!p.active) { document.exitPointerLock(); return; }
        p.captured = true;
        p.dx = p.dy = 0;
      });
      document.addEventListener('mousemove', function (event) {
        if (!p.active || document.pointerLockElement !== canvas) return;
        p.dx += event.movementX;
        p.dy -= event.movementY;
      });
    }
    p.active = !!enabled;
    p.captured = p.clicked = p.denied = p.pending = false;
    p.dx = p.dy = 0;
    if (!enabled) {
      if (document.pointerLockElement === canvas) document.exitPointerLock();
    } else if (document.pointerLockElement === canvas) {
      p.captured = true;
    } else if (!navigator.userActivation || navigator.userActivation.isActive) {
      p.request();
    }
  },

  // -1 released by the browser, 0 awaiting gesture, 1 locked, 2 absolute fallback.
  BayBay_PollFlightPointer: function (x, y) {
    var p = Module['bayBayPointer'], canvas = Module['canvas'];
    HEAPF32[x >> 2] = HEAPF32[y >> 2] = 0;
    if (!p || !p.active) return 0;
    if (document.pointerLockElement !== canvas) {
      if (p.captured) return -1;
      return !p.supported || p.denied ? 2 : 0;
    }
    // CSS pixels -> canvas fractions, independent of the render resolution.
    HEAPF32[x >> 2] = p.dx / Math.max(1, canvas.clientWidth);
    HEAPF32[y >> 2] = p.dy / Math.max(1, canvas.clientHeight);
    p.dx = p.dy = 0;
    return 1;
  }
});
