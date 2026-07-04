(function(){
  function initDashboard() {
    // Draw donut for any element with .attendance-donut
    document.querySelectorAll('.attendance-donut').forEach(function(el){
      const pct = Number(el.dataset.percentage) || 0;
      const size = 120;
      const stroke = 14;
      const r = (size - stroke) / 2;
      const c = 2 * Math.PI * r;
      const offset = c - (pct / 100) * c;
      el.innerHTML = `
        <svg width="${size}" height="${size}" viewBox="0 0 ${size} ${size}" role="img" aria-label="Attendance ${pct}%">
          <defs>
            <linearGradient id="grad" x1="0%" x2="100%">
              <stop offset="0%" stop-color="#10b981" />
              <stop offset="100%" stop-color="#059669" />
            </linearGradient>
          </defs>
          <g transform="translate(${size/2}, ${size/2})">
            <circle r="${r}" stroke="#e6e6e6" stroke-width="${stroke}" fill="none" />
            <circle r="${r}" stroke="url(#grad)" stroke-width="${stroke}" fill="none" stroke-dasharray="${c}" stroke-dashoffset="${offset}" stroke-linecap="round" transform="rotate(-90)" />
            <text text-anchor="middle" dy="0.35em" font-size="20" fill="#111">${pct}%</text>
          </g>
        </svg>`;
    });

    // active link highlighting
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