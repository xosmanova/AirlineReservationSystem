// SkyReserve Admin Portal - Ağ-Qara (Light/Dark) Theme Controller
(function () {
  const STORAGE_KEY = 'skyreserve_admin_theme';
  const SUPPORTED_THEMES = ['light', 'dark'];

  function normalizeTheme(theme) {
    return SUPPORTED_THEMES.includes(theme) ? theme : 'light';
  }

  function getSavedTheme() {
    try {
      return normalizeTheme(localStorage.getItem(STORAGE_KEY));
    } catch {
      return 'light';
    }
  }

  function updateToggleButtons(theme) {
    const isDark = theme === 'dark';
    document.querySelectorAll('[data-admin-theme-toggle]').forEach((btn) => {
      const iconEl = btn.querySelector('.theme-toggle-icon');
      const labelEl = btn.querySelector('.theme-toggle-label');
      if (iconEl) iconEl.textContent = isDark ? '☀️' : '🌙';
      if (labelEl) labelEl.textContent = isDark ? 'Ağ rejim' : 'Qara rejim';
      btn.setAttribute('aria-pressed', String(isDark));
      btn.setAttribute('title', isDark ? 'Ağ temaya keçid' : 'Qara temaya keçid');
    });
  }

  function applyTheme(theme, persist = true) {
    const resolved = normalizeTheme(theme);
    const root = document.documentElement;
    root.setAttribute('data-theme', resolved);
    root.setAttribute('data-bs-theme', resolved);

    if (persist) {
      try {
        localStorage.setItem(STORAGE_KEY, resolved);
      } catch {
        // Ignore storage restrictions
      }
    }

    updateToggleButtons(resolved);
    window.dispatchEvent(new CustomEvent('adminthemechange', { detail: { theme: resolved } }));
    return resolved;
  }

  function toggleTheme() {
    const current = normalizeTheme(document.documentElement.getAttribute('data-theme'));
    return applyTheme(current === 'dark' ? 'light' : 'dark', true);
  }

  document.addEventListener('DOMContentLoaded', () => {
    const initial = getSavedTheme();
    applyTheme(initial, false);

    document.querySelectorAll('[data-admin-theme-toggle]').forEach((btn) => {
      btn.addEventListener('click', toggleTheme);
    });
  });

  window.addEventListener('storage', (e) => {
    if (e.key === STORAGE_KEY && e.newValue) {
      applyTheme(e.newValue, false);
    }
  });

  window.SkyReserveAdminTheme = {
    getTheme: () => normalizeTheme(document.documentElement.getAttribute('data-theme')),
    setTheme: (theme) => applyTheme(theme, true),
    toggleTheme
  };
})();
