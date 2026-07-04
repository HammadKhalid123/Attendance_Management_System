(function(){
  function initDashboard() {
    // Active link highlighting
    const path = location.pathname.toLowerCase();
    document.querySelectorAll('.dashboard-sidebar .nav-link, nav a.nav-link, #mobile-menu a').forEach(a => {
      try {
        const href = new URL(a.href, location.origin).pathname.toLowerCase();
        if (href === path) a.classList.add('active'); else a.classList.remove('active');
      } catch(e){}
    });
  }

  // Run on initial load and on SPA content loads
  document.addEventListener('DOMContentLoaded', initDashboard);
  document.addEventListener('spa:contentLoaded', initDashboard);
})();