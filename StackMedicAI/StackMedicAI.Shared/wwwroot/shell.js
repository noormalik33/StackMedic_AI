(() => {
  const root = document.documentElement;
  function preference(key, value) {
    try {
      if (value) localStorage.setItem('sm.' + key, value);
      return localStorage.getItem('sm.' + key);
    } catch { return value; }
  }
  root.dataset.theme = preference('theme') === 'dark' ? 'dark' : 'light';
  root.dataset.rail = preference('rail') === 'small' ? 'small' : 'wide';
  const mobile = matchMedia('(max-width: 860px)');
  function syncTheme() {
    document.querySelectorAll('[data-theme-choice]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.themeChoice===root.dataset.theme)));
  }
  function closeMenu() {
    root.removeAttribute('data-drawer');
    document.querySelector('.work')?.removeAttribute('inert');
    document.querySelectorAll('details.account[open]').forEach(el => el.open = false);
    document.querySelector('.top [data-menu]')?.setAttribute('aria-expanded', String(!mobile.matches && root.dataset.rail !== 'small'));
  }
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape') {
      const open = root.hasAttribute('data-drawer');
      document.querySelector('.account[open] summary')?.focus();
      closeMenu();
      if (open) document.querySelector('.top [data-menu]')?.focus();
    }
  });
  document.addEventListener('click', async e => {
    const t = e.target;
    const menu = t.closest('[data-menu]');
    const theme = t.closest('[data-theme-choice],[data-theme-switch]');
    const reveal = t.closest('[data-password]');
    const copy = t.closest('[data-copy]');
    if (menu) {
      document.querySelectorAll('details.account[open]').forEach(el => el.open = false);
      if (mobile.matches) {
        if (root.hasAttribute('data-drawer')) closeMenu();
        else {
          root.setAttribute('data-drawer','');
          menu.setAttribute('aria-expanded','true');
          document.querySelector('.work')?.setAttribute('inert','');
          requestAnimationFrame(() => document.querySelector('.rail a')?.focus());
        }
      } else {
        root.dataset.rail = preference('rail',root.dataset.rail === 'small' ? 'wide' : 'small');
        menu.setAttribute('aria-expanded',String(root.dataset.rail === 'wide'));
      }
    } else if (theme) {
      root.dataset.theme = preference('theme',theme.dataset.themeChoice || (root.dataset.theme === 'light' ? 'dark' : 'light'));
      syncTheme();
    } else if (reveal) {
      const input = reveal.parentElement.querySelector('input');
      const visible = input.type === 'password';
      input.type = visible ? 'text' : 'password';
      reveal.setAttribute('aria-pressed', String(visible));
      reveal.title = visible ? 'Hide password' : 'Show password';
      reveal.setAttribute('aria-label',reveal.title);
    } else if (copy) {
      const status = copy.querySelector('span');
      try { await navigator.clipboard.writeText(copy.parentElement.nextElementSibling.textContent); status.textContent='Copied'; }
      catch { status.textContent='Select text to copy'; }
      setTimeout(()=>status.textContent='Copy',1800);
    } else if (!t.closest('.account') || t.closest('a')) closeMenu();
  });
  mobile.addEventListener('change',closeMenu);
  window.sm = {
    dialog: (element,open) => open ? element.showModal() : element.close(),
    closeMenu, syncTheme,
    profile(key,value) {
      if (value) localStorage.setItem(key,JSON.stringify(value));
      else return JSON.parse(localStorage.getItem(key) || 'null');
    }
  };
})();
