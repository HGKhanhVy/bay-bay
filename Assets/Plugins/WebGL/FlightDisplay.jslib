mergeInto(LibraryManager.library, {
  BayBayDensity: function (quality) {
    // Unity polls this value when matching the render buffer to the CSS canvas.
    Object.defineProperty(Module, "devicePixelRatio", {
      configurable: true,
      get: function () {
        var canvas = Module["canvas"];
        var ratio = window.devicePixelRatio || 1;
        var budget = Math.sqrt(8294400 / Math.max(1, canvas.clientWidth * canvas.clientHeight));
        return Math.min(ratio, quality + 1, Math.max(1, budget));
      }
    });
  }
});
