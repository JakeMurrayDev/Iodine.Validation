window.iodineSite = {
  isDark: function () {
    return document.documentElement.dataset.theme === 'dark';
  },
  setTheme: function (dark) {
    localStorage.setItem('iodine-theme', dark ? 'dark' : 'light');
    var apply = function () { document.documentElement.dataset.theme = dark ? 'dark' : 'light'; };
    if (!document.startViewTransition || matchMedia('(prefers-reduced-motion: reduce)').matches) {
      apply();
    } else {
      document.startViewTransition(apply);
    }
  },
  registerSearchShortcut: function (target) {
    document.addEventListener('keydown', function (event) {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        target.invokeMethodAsync('OpenSearch');
      } else if (event.key === '/' && !(event.target instanceof HTMLInputElement) && !(event.target instanceof HTMLTextAreaElement)) {
        event.preventDefault();
        target.invokeMethodAsync('OpenSearch');
      }
    });
  },
  scrollToHash: function () {
    var id = decodeURIComponent(location.hash.slice(1));
    var el = id ? document.getElementById(id) : null;
    if (el) { el.scrollIntoView(); } else { window.scrollTo(0, 0); }
  },
  focusContent: function () {
    var h = document.querySelector('#content h1');
    if (h) { h.setAttribute('tabindex', '-1'); h.focus({ preventScroll: true }); }
  }
};

document.addEventListener('click', function (event) {
  var target = event.target instanceof Element ? event.target : null;
  if (!target) return;
  var copy = target.closest('[data-copy]');
  if (copy) {
    var code = copy.parentElement.querySelector('code');
    navigator.clipboard.writeText(code ? code.textContent : '').then(function () {
      copy.textContent = 'Copied';
      setTimeout(function () { copy.textContent = 'Copy'; }, 1500);
    });
  }
});
