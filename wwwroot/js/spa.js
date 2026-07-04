/*
 * SPA Router + Theme Manager for Attendance Management System
 * - Intercepts internal link clicks and loads content via fetch
 * - Replaces #main-content without full page refresh
 * - Updates document title and toast messages
 * - Handles browser back/forward
 * - Provides accessible focus management and loading states
 */
(function () {
  const MAIN_SELECTOR = '#main-content';
  const TOAST_SELECTOR = '#toast-container';
  const LOADING_ID = 'spa-loading-bar';

  const Router = {
    navigating: false,
    init() {
      // Initial history state
      if (!history.state) {
        history.replaceState({ url: location.href }, '', location.href);
      }

      // Global click handler
      document.addEventListener('click', (e) => {
        const link = e.target.closest('a');
        if (!link) return;
        if (!Router.shouldIntercept(link, e)) return;
        e.preventDefault();
        const url = link.href;
        Router.navigate(url);
      });

      // Back/forward
      window.addEventListener('popstate', (e) => {
        const url = (e.state && e.state.url) || location.href;
        Router.navigate(url, { push: false });
      });
    },
    shouldIntercept(link, event) {
      // Ignore modified clicks
      if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return false;
      // External or download/target
      const href = link.getAttribute('href');
      if (!href) return false;
      const url = new URL(link.href, location.origin);
      // Do not intercept admin or heavy-management routes; teacher and student routes are handled by SPA
      if (url.pathname.startsWith('/Admin') ||
          url.pathname.startsWith('/User') ||
          url.pathname.startsWith('/Batches') ||
          url.pathname.startsWith('/Course') ||
          url.pathname.startsWith('/Section') ||
          url.pathname.startsWith('/StudentSection') ||
          url.pathname.startsWith('/StudentCourse') ||
          url.pathname.startsWith('/TeacherCourse') ||
          url.pathname.startsWith('/Timetable') ||
          url.pathname.startsWith('/Attendance') ||
          url.pathname.startsWith('/Session')) {
        return false;
      }
      if (url.origin !== location.origin) return false;
      if (link.hasAttribute('download')) return false;
      if (link.target && link.target !== '_self') return false;
      if (link.dataset.noSpa === 'true') return false;
      // Avoid logout, login, and non-GET operations
      if (/Account\/(Logout|Login)/i.test(url.pathname)) return false;
      // Only intercept same-origin GET navigations
      return true;
    },
    async navigate(url, opts = { push: true }) {
      if (Router.navigating) return;
      Router.navigating = true;
      Router.showLoading();

      try {
        const res = await fetch(url, {
          headers: {
            'X-Requested-With': 'FetchNavigation'
          },
          credentials: 'same-origin'
        });
        if (!res.ok) throw new Error(`Failed to load: ${res.status}`);
        const html = await res.text();
        Router.swapContent(html);
        if (opts.push) {
          history.pushState({ url }, '', url);
        }
      } catch (err) {
        console.error(err);
        Router.showToast('Error', 'Unable to load the page.');
      } finally {
        Router.hideLoading();
        Router.navigating = false;
      }
    },
    swapContent(html) {
      const parser = new DOMParser();
      const doc = parser.parseFromString(html, 'text/html');
      const newMain = doc.querySelector(MAIN_SELECTOR);
      const newToast = doc.querySelector(TOAST_SELECTOR);
      const title = doc.querySelector('title');

      if (title) document.title = title.textContent || document.title;

      const main = document.querySelector(MAIN_SELECTOR);
      if (newMain && main) {
        // Preserve scroll position behavior
        main.setAttribute('aria-busy', 'true');
        main.innerHTML = newMain.innerHTML;
        main.setAttribute('aria-busy', 'false');
        // Focus the first heading or container for accessibility
        const focusable = main.querySelector('h1, h2, [tabindex], a, button, input, select, textarea');
        (focusable || main).focus({ preventScroll: false });
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }

      // Merge toast notifications
      if (newToast) {
        const toast = document.querySelector(TOAST_SELECTOR);
        if (toast) toast.innerHTML = newToast.innerHTML;
      }

      Router.updateActiveLinks();

      // Notify other scripts that new content was loaded via SPA
      try {
        document.dispatchEvent(new CustomEvent('spa:contentLoaded', { detail: { url: location.href } }));
      } catch (e) { /* ignore */ }
    },
    updateActiveLinks() {
      const current = location.pathname + location.search;
      document.querySelectorAll('nav a[href], #mobile-menu a[href], .dashboard-sidebar a[href]').forEach((a) => {
        try {
          const href = new URL(a.href).pathname + new URL(a.href).search;
          if (href === current) {
            a.classList.add('active');
          } else {
            a.classList.remove('active');
          }
        } catch {}
      });
    },
    showLoading() {
      if (document.getElementById(LOADING_ID)) return;
      const bar = document.createElement('div');
      bar.id = LOADING_ID;
      bar.setAttribute('role', 'progressbar');
      bar.setAttribute('aria-valuemin', '0');
      bar.setAttribute('aria-valuemax', '100');
      bar.style.position = 'fixed';
      bar.style.top = '0';
      bar.style.left = '0';
      bar.style.height = '3px';
      bar.style.width = '0%';
      bar.style.zIndex = '9999';
      bar.style.background = 'var(--accent-600)';
      bar.style.boxShadow = '0 1px 6px rgba(0,0,0,0.2)';
      document.body.appendChild(bar);
      let w = 0;
      bar._timer = setInterval(() => {
        w = Math.min(w + Math.random() * 20, 90);
        bar.style.width = w + '%';
      }, 120);
    },
    hideLoading() {
      const bar = document.getElementById(LOADING_ID);
      if (!bar) return;
      bar.style.width = '100%';
      setTimeout(() => {
        clearInterval(bar._timer);
        bar.remove();
      }, 200);
    },
    showToast(title, message) {
      const container = document.querySelector(TOAST_SELECTOR);
      if (!container) return;
      const el = document.createElement('div');
      el.className = 'ams-toast';
      el.innerHTML = `<div class="ams-toast-inner"><strong>${title}</strong><span>${message}</span><button aria-label="Close" class="ams-toast-close">×</button></div>`;
      container.appendChild(el);
      const close = el.querySelector('.ams-toast-close');
      close.addEventListener('click', () => el.remove());
      setTimeout(() => el.remove(), 5000);
    }
  };

  const ThemeManager = {
    init() {
      const saved = localStorage.getItem('ams-theme');
      if (saved) {
        document.documentElement.setAttribute('data-theme', saved);
      }
    },
    toggle() {
      const current = document.documentElement.getAttribute('data-theme') || 'light';
      const next = current === 'dark' ? 'light' : 'dark';
      document.documentElement.setAttribute('data-theme', next);
      localStorage.setItem('ams-theme', next);
    }
  };

  // Expose for onclick handlers
  window.ThemeManager = ThemeManager;
  window.Router = Router;

  // Initialize on DOM ready
  document.addEventListener('DOMContentLoaded', () => {
    ThemeManager.init();
    Router.init();
  });
})();
