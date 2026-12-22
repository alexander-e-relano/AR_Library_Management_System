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
  theme: function () {
    var current = document.documentElement.getAttribute("data-theme");
    if (current === "dark" || current === "light") return current;
    var saved = null;
    try { saved = localStorage.getItem("ar-library-theme"); } catch (e) {}
    if (saved === "dark" || saved === "light") return saved;
    return window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
  },
  setTheme: function (theme) {
    var next = theme === "dark" ? "dark" : "light";
    localStorage.setItem("ar-library-theme", next);
    document.documentElement.setAttribute("data-theme", next);
  },
  sessionLoad: function (key) {
    return sessionStorage.getItem(key);
  },
  sessionSave: function (key, value) {
    sessionStorage.setItem(key, value);
  },
  sessionRemove: function (key) {
    sessionStorage.removeItem(key);
  },
  // "ok" is a real bitmap, "bad" is a 404, empty file, or tiny placeholder, "pending" is still loading.
  downloadText: function (filename, text, mime) {
    var blob = new Blob([text], { type: mime || "text/plain" });
    var url = URL.createObjectURL(blob);
    var link = document.createElement("a");
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  },
  skipToContent: function () {
    var el = document.getElementById("content");
    if (!el) return;
    el.focus();
    el.scrollIntoView({ block: "start" });
  },
  scrollToId: function (id) {
    var el = document.getElementById(id);
    if (!el) return;
    var reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    el.scrollIntoView({ behavior: reduce ? "auto" : "smooth", block: "start" });
  },
  coverStatus: function (img) {
    if (!img) return "pending";
    if (!img.complete) return "pending";
    if (img.naturalWidth >= 20 && img.naturalHeight >= 20) return "ok";
    return "bad";
  }
};
