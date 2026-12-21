mergeInto(LibraryManager.library, {
  // The page template (Assets/WebGLTemplates/MidnightScratch) owns fullscreen because it also owns canvas sizing.
  MidnightToggleFullscreen: function () {
    if (window.midnightToggleFullscreen) window.midnightToggleFullscreen();
  },
  MidnightIsFullscreen: function () {
    return (document.fullscreenElement || document.webkitFullscreenElement) ? 1 : 0;
  },
  MidnightCanFullscreen: function () {
    return (document.fullscreenEnabled || document.webkitFullscreenEnabled) ? 1 : 0;
  }
});
