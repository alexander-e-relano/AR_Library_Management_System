window.arLibrary = {
  load: function (key) {
    return localStorage.getItem(key);
  },
  save: function (key, json) {
    localStorage.setItem(key, json);
  },
  prefersReducedMotion: function () {
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  }
};
