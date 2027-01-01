// Applies the saved light/dark mode and language/direction before the first paint, so the page does not flash.
// External file rather than inline script to satisfy Content-Security-Policy (SEC-WEB-04).
// Keys match LAYOUT_STORAGE_KEY in layout.service.ts and LANG_STORAGE_KEY in app-locale.ts.
(function () {
  var html = document.documentElement;
  try {
    var raw = localStorage.getItem('education_portal_layout_prefs_v1');
    var saved = raw ? JSON.parse(raw) : null;
    var mode = saved && saved.themeMode;
    if (mode === 'dark' || (!mode && window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches)) {
      html.classList.add('dark-theme');
    }
  } catch (e) {
    // Storage can be unavailable in private modes; light theme applies.
  }

  try {
    var lang = null;
    var cookieMatch = document.cookie.match(/(?:^|;\s*)__Host-Culture=([^;]+)/);
    if (cookieMatch) {
      var decoded = decodeURIComponent(cookieMatch[1]);
      var langMatch = decoded.match(/(?:^|\|)(?:uic|c)=([a-zA-Z]{2,3})(?:-[a-zA-Z0-9]+)?/);
      if (langMatch) {
        lang = langMatch[1].toLowerCase();
      }
    }
    if (!lang) {
      var storedLang = localStorage.getItem('education_portal_lang_v1');
      if (storedLang && /^[a-z]{2,3}$/i.test(storedLang)) {
        lang = storedLang.toLowerCase();
      }
    }
    if (lang) {
      html.lang = lang;
      html.dir = lang === 'ar' || lang === 'ur' ? 'rtl' : 'ltr';
    }
  } catch (e) {
    // Fallback to document defaults until loadAppLocale resolves.
  }
})();
