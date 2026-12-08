window.arLibrary = {
  load: function (key) {
    return localStorage.getItem(key);
  },
  save: function (key, json) {
    localStorage.setItem(key, json);
  },
  prefersReducedMotion: function () {
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  },
  // "ok" is a real bitmap, "bad" is a 404, empty file, or tiny placeholder, "pending" is still loading.
  coverStatus: function (img) {
    if (!img) return "pending";
    if (!img.complete) return "pending";
    if (img.naturalWidth >= 20 && img.naturalHeight >= 20) return "ok";
    return "bad";
  }
};
