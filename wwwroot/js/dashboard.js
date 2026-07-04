/**
 * Smart Attendance Management System - Dashboard SPA Controller
 * Handles all dynamic content loading, navigation, and UI interactions
 * WITHOUT page refreshes.
 */
(function () {
    'use strict';

    // Configuration
    const CONFIG = {
        contentContainer: '#dashboard-content-area',
        sidebarSelector: '.dashboard-sidebar',
        loaderSelector: '.dashboard-loader',
        overlaySelector: '.sidebar-overlay',
        navLinkSelector: '.nav-link[data-page]',
        activeClass: 'active',
        animationDuration: 300
    };

    // State management
    const State = {
        currentPage: null,
        isLoading: false,
        cache: new Map(),
        history: []
    };

    /**
     * Dashboard Navigation Controller
     */
    const DashboardNav = {
        /**
         * Initialize dashboard navigation
         */
        init() {
            this.bindEvents();
            this.initializeActivePage();
            this.updateDateTime();
            setInterval(() => this.updateDateTime(), 60000);

            // Support deep-linking into a specific admin page while keeping the dashboard shell visible
            this.handleDeepLink();
        },

        /**
         * Bind all navigation events
         */
        bindEvents() {
            // Intercept normal internal links so they load inside the dashboard shell
            document.addEventListener('click', (e) => {
                const link = e.target.closest('a[href]');
                if (!link) return;

                // Skip links that are already handled by the sidebar nav handler
                if (link.matches(CONFIG.navLinkSelector)) return;
                if (!this.shouldInterceptLink(link, e)) return;

                e.preventDefault();
                // Support links like /Admin?goto=%2FUser%2FImportStudents by
                // navigating directly to the inner target (inside the SPA shell).
                const { navigableUrl, page } = this.normalizeNavigationTarget(link.href);
                this.navigateTo(page, navigableUrl);
            });

            // Navigation link clicks
            document.addEventListener('click', (e) => {
                const navLink = e.target.closest(CONFIG.navLinkSelector);
                if (navLink) {
                    e.preventDefault();
                    e.stopPropagation();
                    this.navigateTo(navLink.dataset.page, navLink.dataset.url);
                }
            });

            // Quick action cards
            document.addEventListener('click', (e) => {
                const actionCard = e.target.closest('.quick-action-card[data-page]');
                if (actionCard) {
                    e.preventDefault();
                    this.navigateTo(actionCard.dataset.page, actionCard.dataset.url);
                }
            });

            // Stat card actions
            document.addEventListener('click', (e) => {
                const statAction = e.target.closest('.stat-action[data-page]');
                if (statAction) {
                    e.preventDefault();
                    this.navigateTo(statAction.dataset.page, statAction.dataset.url);
                }
            });

            // Modal triggers
            document.addEventListener('click', (e) => {
                const modalTrigger = e.target.closest('[data-modal]');
                if (modalTrigger) {
                    e.preventDefault();
                    Modal.open(modalTrigger.dataset.modal, modalTrigger.dataset.url);
                }
            });

            // Form submissions
            document.addEventListener('submit', (e) => {
                const form = e.target.closest('form[data-ajax]');
                if (form) {
                    e.preventDefault();
                    FormHandler.submit(form);
                }
            });

            // Sidebar toggle
            const sidebarToggle = document.querySelector('.sidebar-toggle');
            if (sidebarToggle) {
                sidebarToggle.addEventListener('click', () => Sidebar.toggle());
            }

            // Sidebar overlay click
            const overlay = document.querySelector(CONFIG.overlaySelector);
            if (overlay) {
                overlay.addEventListener('click', () => Sidebar.close());
            }

            // Keyboard navigation
            document.addEventListener('keydown', (e) => {
                if (e.key === 'Escape') {
                    Modal.closeAll();
                    Sidebar.close();
                }
            });

            // Browser back/forward
            window.addEventListener('popstate', (e) => {
                if (e.state && e.state.page) {
                    this.navigateTo(e.state.page, e.state.url, false);
                }
            });

            // Refresh button
            document.addEventListener('click', (e) => {
                if (e.target.closest('[data-refresh]')) {
                    e.preventDefault();
                    this.refreshCurrentPage();
                }
            });
        },

        shouldInterceptLink(link, event) {
            try {
                // Ignore modified clicks
                if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return false;
                // Explicit opt-out
                if (link.dataset.noSpa === 'true') return false;
                // External / special schemes
                const hrefAttr = link.getAttribute('href') || '';
                if (!hrefAttr || hrefAttr.startsWith('#') || hrefAttr.startsWith('mailto:') || hrefAttr.startsWith('tel:') || hrefAttr.startsWith('javascript:')) return false;
                // Downloads / targets
                if (link.hasAttribute('download')) return false;
                // NOTE:
                // Do NOT skip links just because they have a target (e.g. target="_blank").
                // In the dashboard shell we want internal navigation to stay in the same window
                // and load inside the SPA container. Users can still open in a new tab via
                // modifier keys (Ctrl/Meta/Shift), or by adding data-no-spa="true".

                const url = new URL(link.href, window.location.origin);
                if (url.origin !== window.location.origin) return false;
                // Avoid logging out via SPA
                if (/\/Account\/Logout/i.test(url.pathname)) return false;

                return true;
            } catch {
                return false;
            }
        },

        pageKeyFromUrl(url) {
            try {
                const u = new URL(url, window.location.origin);
                const path = (u.pathname || '/').replace(/\/+$/g, '') || '/';
                return path
                    .replace(/^\//, '')
                    .toLowerCase()
                    .replace(/[^a-z0-9]+/g, '-')
                    .replace(/^-+|-+$/g, '') || 'page';
            } catch {
                return 'page';
            }
        },

        normalizeNavigationTarget(url) {
            try {
                // Handle relative paths by prepending origin
                const absoluteUrl = url.startsWith('http') ? url : window.location.origin + (url.startsWith('/') ? '' : '/') + url;
                const u = new URL(absoluteUrl);
                const gotoUrl = u.searchParams.get('goto');

                // If we have a goto parameter, prefer navigating to that URL.
                if (gotoUrl) {
                    const target = new URL(gotoUrl, window.location.origin);
                    return { navigableUrl: target.href, page: this.pageKeyFromUrl(target.href) };
                }

                return { navigableUrl: u.href, page: this.pageKeyFromUrl(u.href) };
            } catch (e) {
                console.warn('Normalization failed', e);
                return { navigableUrl: url, page: this.pageKeyFromUrl(url) };
            }
        },

        handleDeepLink() {
            try {
                const params = new URLSearchParams(window.location.search);
                const gotoUrl = params.get('goto');
                if (!gotoUrl) return;

                // Clean the URL (remove the query string) but keep the dashboard page loaded
                history.replaceState(history.state, '', window.location.pathname);

                const { navigableUrl, page } = this.normalizeNavigationTarget(gotoUrl);
                this.navigateTo(page, navigableUrl, false);
            } catch (e) {
                console.warn('Deep link failed', e);
            }
        },

        /**
         * Initialize the active page on load
         */
        initializeActivePage() {
            const activeLink = document.querySelector(`${CONFIG.navLinkSelector}.${CONFIG.activeClass}`);
            if (activeLink) {
                State.currentPage = activeLink.dataset.page;
            } else {
                // Fallback to current URL
                State.currentPage = this.pageKeyFromUrl(window.location.href);
            }
        },

        /**
         * Navigate to a page
         */
        async navigateTo(page, url, pushState = true) {
            if (State.isLoading || (page === State.currentPage && !url)) return;

            // Normalize navigation targets (especially Admin?goto=... links)
            if (url) {
                const normalized = this.normalizeNavigationTarget(url);
                page = normalized.page;
                url = normalized.navigableUrl;
            }

            State.isLoading = true;
            Loader.show();

            try {
                const content = await this.fetchContent(url || this.getDefaultUrl(page));
                await this.renderContent(content, page);
                this.updateNavigation(page);

                if (pushState) {
                    // Update the URL to reflect the actual page being viewed
                    const newUrl = url || this.getDefaultUrl(page);
                    history.pushState({ page, url: newUrl }, '', newUrl);
                }

                State.currentPage = page;
                // Toast.success(`Loaded ${this.formatPageName(page)}`); // Removed redundant toast
            } catch (error) {
                console.error('Navigation error:', error);
                Toast.error('Failed to load content. Please try again.');
            } finally {
                State.isLoading = false;
                Loader.hide();
            }
        },

        /**
         * Fetch content from URL
         */
        async fetchContent(url) {
            console.log(`Fetching content from: ${url}`);
            const response = await fetch(url, {
                headers: {
                    'X-Requested-With': 'XMLHttpRequest',
                    'Accept': 'text/html'
                },
                credentials: 'same-origin'
            });

            if (!response.ok) {
                console.error(`Fetch failed for ${url}: ${response.status} ${response.statusText}`);
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }

            return await response.text();
        },

        /**
         * Render content with animation
         */
        async renderContent(html, page) {
            const container = document.querySelector(CONFIG.contentContainer);
            if (!container) return;

            // Fade out
            container.style.opacity = '0';
            container.style.transform = 'translateY(10px)';

            await this.delay(150);

            // Parse and extract main content
            const parser = new DOMParser();
            const doc = parser.parseFromString(html, 'text/html');
            
            // Try to find specific content areas
            const mainContent = doc.querySelector('#main-content .container') ||
                               doc.querySelector('.dashboard-content') ||
                               doc.querySelector('main') ||
                               doc.body;

            container.innerHTML = mainContent.innerHTML;

            // Update page title
            const title = doc.querySelector('title');
            if (title) {
                const titleText = this.formatPageName(page);
                document.querySelector('.page-title').textContent = titleText;
            }

            // Fade in
            await this.delay(50);
            container.style.opacity = '1';
            container.style.transform = 'translateY(0)';

            // Wait for transition to complete before initializing
            await this.delay(150);

            // Re-initialize any interactive components
            this.initializeComponents();
        },

        /**
         * Update navigation active states
         */
        updateNavigation(page) {
            document.querySelectorAll(CONFIG.navLinkSelector).forEach(link => {
                link.classList.toggle(CONFIG.activeClass, link.dataset.page === page);
            });
        },

        /**
         * Get default URL for a page
         */
        getDefaultUrl(page) {
            const urlMap = {
                // Admin pages
                'admin': '/Admin/Index',
                'admin-index': '/Admin/Index',
                'user': '/User/Index',
                'user-index': '/User/Index',
                'user-create': '/User/Create',
                'attendance': '/Attendance/Index',
                'attendance-index': '/Attendance/Index',
                'batches': '/Batches/Index',
                'batches-index': '/Batches/Index',
                'batches-create': '/Batches/Create',
                'section': '/Section/Index',
                'section-index': '/Section/Index',
                'section-create': '/Section/Create',
                'studentsection': '/StudentSection/Index',
                'studentsection-index': '/StudentSection/Index',
                'course': '/Course/Index',
                'course-index': '/Course/Index',
                'course-create': '/Course/Create',
                'teachercourse': '/TeacherCourse/Index',
                'teachercourse-index': '/TeacherCourse/Index',
                'studentcourse': '/StudentCourse/Index',
                'studentcourse-index': '/StudentCourse/Index',
                'studentcourse-create': '/StudentCourse/Create',
                'session': '/Session/Index',
                'session-index': '/Session/Index',
                'timetable': '/Timetable/Index',
                'timetable-index': '/Timetable/Index',
                
                // Teacher pages
                'teacher': '/Teacher/Index',
                'teacher-index': '/Teacher/Index',
                'teacher-profile': '/Teacher/Profile',
                
                // Student pages
                'student': '/Student/Index',
                'student-index': '/Student/Index',
                'student-attendancehistory': '/Student/AttendanceHistory',
                
                // Shared pages
                'account-changepassword': '/Account/ChangePassword'
            };

            return urlMap[page] || '/Home/Index';
        },

        /**
         * Format page name for display
         */
        formatPageName(page) {
            return page
                .split('-')
                .map(word => word.charAt(0).toUpperCase() + word.slice(1))
                .join(' ');
        },

        /**
         * Refresh current page
         */
        refreshCurrentPage() {
            if (State.currentPage) {
                const activeLink = document.querySelector(`${CONFIG.navLinkSelector}[data-page="${State.currentPage}"]`);
                if (activeLink) {
                    State.cache.delete(activeLink.dataset.url);
                    this.navigateTo(State.currentPage, activeLink.dataset.url);
                }
            }
        },

        /**
         * Update date/time display
         */
        updateDateTime() {
            const dateEl = document.querySelector('.topbar-date span');
            if (dateEl) {
                const now = new Date();
                const options = { 
                    weekday: 'long', 
                    year: 'numeric', 
                    month: 'long', 
                    day: 'numeric' 
                };
                dateEl.textContent = now.toLocaleDateString('en-US', options);
            }
        },

        /**
         * Initialize interactive components after content load
         */
        initializeComponents() {
            // Convert static alerts to toasts for a cleaner UI
            const container = document.querySelector(CONFIG.contentContainer);
            if (container) {
                // Success messages
                container.querySelectorAll('.bg-green-50, .alert-success').forEach(alert => {
                    const msg = alert.textContent.trim();
                    if (msg) Toast.success(msg);
                    alert.remove();
                });
                // Error messages
                container.querySelectorAll('.bg-red-50, .alert-danger').forEach(alert => {
                    // Don't remove validation summaries, just show a toast
                    const msg = alert.textContent.trim();
                    if (msg && !alert.classList.contains('validation-summary-errors')) {
                        Toast.error(msg);
                        alert.remove();
                    }
                });
            }

            // Re-bind form handlers
            document.querySelectorAll('form[data-ajax]').forEach(form => {
                form.addEventListener('submit', (e) => {
                    e.preventDefault();
                    FormHandler.submit(form);
                });
            });

            // Initialize tooltips, dropdowns, etc.
            this.initializeDropdowns();
            this.initializeTooltips();

            // Page-specific initializers
            if (container) {
                initializeUsersIndexFilters(container);
            }
        },

        /**
         * Initialize dropdown menus
         */
        initializeDropdowns() {
            document.querySelectorAll('[data-dropdown]').forEach(trigger => {
                trigger.addEventListener('click', (e) => {
                    e.stopPropagation();
                    const menu = document.querySelector(trigger.dataset.dropdown);
                    if (menu) {
                        menu.classList.toggle('active');
                    }
                });
            });

            document.addEventListener('click', () => {
                document.querySelectorAll('.dropdown-menu.active').forEach(menu => {
                    menu.classList.remove('active');
                });
            });
        },

        /**
         * Initialize tooltips
         */
        initializeTooltips() {
            // Simple tooltip implementation
            document.querySelectorAll('[data-tooltip]').forEach(el => {
                el.addEventListener('mouseenter', () => {
                    const tooltip = document.createElement('div');
                    tooltip.className = 'tooltip';
                    tooltip.textContent = el.dataset.tooltip;
                    document.body.appendChild(tooltip);

                    const rect = el.getBoundingClientRect();
                    tooltip.style.top = `${rect.top - tooltip.offsetHeight - 8}px`;
                    tooltip.style.left = `${rect.left + (rect.width - tooltip.offsetWidth) / 2}px`;
                });

                el.addEventListener('mouseleave', () => {
                    document.querySelectorAll('.tooltip').forEach(t => t.remove());
                });
            });
        },

        /**
         * Utility delay function
         */
        delay(ms) {
            return new Promise(resolve => setTimeout(resolve, ms));
        }
    };

    /**
     * Sidebar Controller
     */
    const Sidebar = {
        get isOpen() {
            const sidebar = document.querySelector(CONFIG.sidebarSelector);
            return sidebar && (sidebar.classList.contains('open') || sidebar.classList.contains('show'));
        },

        toggle() {
            this.isOpen ? this.close() : this.open();
        },

        open() {
            const sidebar = document.querySelector(CONFIG.sidebarSelector);
            const overlay = document.querySelector(CONFIG.overlaySelector);

            if (sidebar) {
                sidebar.classList.add('open');
                sidebar.classList.add('show');
            }
            if (overlay) overlay.classList.add('active');
            document.body.style.overflow = 'hidden';
        },

        close() {
            const sidebar = document.querySelector(CONFIG.sidebarSelector);
            const overlay = document.querySelector(CONFIG.overlaySelector);

            if (sidebar) {
                sidebar.classList.remove('open');
                sidebar.classList.remove('show');
            }
            if (overlay) overlay.classList.remove('active');
            document.body.style.overflow = '';
        }
    };

    /**
     * Page-specific initializers (run after SPA content swap)
     */
    function initializeUsersIndexFilters(container) {
        // Users Index page: role filter + search box
        const table = container?.querySelector?.('#users-table');
        if (!table) return;

        // Prevent double-binding if initializeComponents is called multiple times
        if (table.dataset.filtersInitialized === 'true') return;
        table.dataset.filtersInitialized = 'true';

        const searchInput = container.querySelector('#search-input');
        const roleFilter = container.querySelector('#role-filter');

        const params = new URLSearchParams(window.location.search || '');
        const initialRole = (params.get('role') || '').trim();
        const initialSearch = (params.get('search') || params.get('q') || '').trim();

        if (roleFilter && initialRole) {
            roleFilter.value = initialRole;
        }
        if (searchInput && initialSearch) {
            searchInput.value = initialSearch;
        }

        function filterTable() {
            const searchTerm = (searchInput?.value || '').toLowerCase().trim();
            const selectedRole = (roleFilter?.value || '').trim();
            const rows = table.querySelectorAll('tbody tr');
            let visibleCount = 0;

            rows.forEach(row => {
                // Skip the no-results message row
                if (row.id === 'no-results-message') return;

                const role = (row.getAttribute('data-role') || '').trim();
                const rowText = (row.textContent || '').toLowerCase();

                const matchesRole = !selectedRole || role === selectedRole;
                const matchesSearch = !searchTerm || rowText.includes(searchTerm);

                if (matchesRole && matchesSearch) {
                    row.style.display = '';
                    visibleCount++;
                } else {
                    row.style.display = 'none';
                }
            });

            const tbody = table.querySelector('tbody');
            if (!tbody) return;

            let noResultsRow = document.getElementById('no-results-message');
            if (visibleCount === 0) {
                if (!noResultsRow) {
                    noResultsRow = document.createElement('tr');
                    noResultsRow.id = 'no-results-message';
                    noResultsRow.innerHTML = '<td colspan="7" class="text-center py-8 text-gray-500">No users found matching your filters</td>';
                    tbody.appendChild(noResultsRow);
                }
                noResultsRow.style.display = '';
            } else if (noResultsRow) {
                noResultsRow.style.display = 'none';
            }
        }

        // Attach event listeners
        if (searchInput) {
            searchInput.addEventListener('input', filterTable);
        }
        if (roleFilter) {
            roleFilter.addEventListener('change', filterTable);
        }

        // Apply initial filter if URL contains role/search
        filterTable();
    }

    /**
     * Loading Indicator Controller
     */
    const Loader = {
        show() {
            const loader = document.querySelector(CONFIG.loaderSelector);
            if (loader) loader.classList.add('active');

            const content = document.querySelector(CONFIG.contentContainer);
            if (content) content.setAttribute('aria-busy', 'true');
        },

        hide() {
            const loader = document.querySelector(CONFIG.loaderSelector);
            if (loader) loader.classList.remove('active');

            const content = document.querySelector(CONFIG.contentContainer);
            if (content) content.setAttribute('aria-busy', 'false');
        }
    };

    /**
     * Toast Notification Controller
     */
    const Toast = {
        container: null,

        init() {
            this.container = document.getElementById('dashboard-toast');
            if (!this.container) {
                this.container = document.createElement('div');
                this.container.id = 'dashboard-toast';
                this.container.className = 'toast-container';
                this.container.setAttribute('aria-live', 'polite');
                document.body.appendChild(this.container);
            }
        },

        show(message, type = 'info', duration = 4000) {
            if (!this.container) this.init();

            const toast = document.createElement('div');
            toast.className = `toast toast-${type}`;
            
            const icons = {
                success: 'fa-check-circle',
                error: 'fa-times-circle',
                warning: 'fa-exclamation-triangle',
                info: 'fa-info-circle'
            };

            toast.innerHTML = `
                <div class="toast-icon">
                    <i class="fas ${icons[type]}"></i>
                </div>
                <div class="toast-content">
                    <p class="toast-message">${message}</p>
                </div>
                <button class="toast-close" aria-label="Close notification">
                    <i class="fas fa-times"></i>
                </button>
                <div class="toast-progress" style="animation-duration: ${duration}ms; color: var(--${type === 'success' ? 'success' : type === 'error' ? 'danger' : type}-500)"></div>
            `;

            this.container.appendChild(toast);

            // Animate in
            requestAnimationFrame(() => {
                toast.classList.add('show');
            });

            // Close button
            toast.querySelector('.toast-close').addEventListener('click', () => {
                this.dismiss(toast);
            });

            // Auto dismiss
            if (duration > 0) {
                setTimeout(() => this.dismiss(toast), duration);
            }
        },

        dismiss(toast) {
            toast.classList.remove('show');
            toast.classList.add('hide');
            setTimeout(() => toast.remove(), 300);
        },

        success(message) { this.show(message, 'success'); },
        error(message) { this.show(message, 'error', 5000); },
        warning(message) { this.show(message, 'warning', 4000); },
        info(message) { this.show(message, 'info'); }
    };

    /**
     * Modal Controller
     */
    const Modal = {
        activeModals: [],

        async open(modalId, url) {
            let modal = document.getElementById(modalId);

            if (!modal && url) {
                // Create modal from remote content
                modal = await this.createFromUrl(modalId, url);
            }

            if (!modal) return;

            modal.classList.add('active');
            document.body.style.overflow = 'hidden';
            this.activeModals.push(modal);

            // Focus trap
            const focusable = modal.querySelectorAll('button, input, select, textarea, [tabindex]:not([tabindex="-1"])');
            if (focusable.length) focusable[0].focus();

            // Close button
            modal.querySelectorAll('[data-modal-close]').forEach(btn => {
                btn.addEventListener('click', () => this.close(modal));
            });

            // Backdrop click
            modal.addEventListener('click', (e) => {
                if (e.target === modal) this.close(modal);
            });
        },

        async createFromUrl(modalId, url) {
            try {
                const response = await fetch(url, {
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                
                if (!response.ok) throw new Error('Failed to load modal content');

                const html = await response.text();
                const parser = new DOMParser();
                const doc = parser.parseFromString(html, 'text/html');
                const content = doc.querySelector('.modal-content, .card-body, form') || doc.body;

                const modal = document.createElement('div');
                modal.id = modalId;
                modal.className = 'modal-overlay';
                modal.innerHTML = `
                    <div class="modal-dialog">
                        <div class="modal-header">
                            <h3 class="modal-title">${doc.querySelector('h1, h2, .card-title')?.textContent || 'Details'}</h3>
                            <button class="modal-close" data-modal-close aria-label="Close">
                                <i class="fas fa-times"></i>
                            </button>
                        </div>
                        <div class="modal-body">
                            ${content.innerHTML}
                        </div>
                    </div>
                `;

                document.body.appendChild(modal);
                return modal;
            } catch (error) {
                Toast.error('Failed to load content');
                return null;
            }
        },

        close(modal) {
            modal.classList.remove('active');
            document.body.style.overflow = '';
            this.activeModals = this.activeModals.filter(m => m !== modal);

            // Remove dynamically created modals
            if (!modal.dataset.persistent) {
                setTimeout(() => modal.remove(), 300);
            }
        },

        closeAll() {
            this.activeModals.forEach(modal => this.close(modal));
        }
    };

    /**
     * Form Handler
     */
    const FormHandler = {
        async submit(form) {
            // Browser-level validation check
            if (!form.checkValidity()) {
                form.reportValidity();
                return;
            }

            const submitBtn = form.querySelector('[type="submit"]');
            const originalContent = submitBtn?.innerHTML;
            let hasError = false;

            try {
                // Show loading state
                if (submitBtn) {
                    submitBtn.disabled = true;
                    submitBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Processing...';
                }

                Loader.show();

                const formData = new FormData(form);
                const response = await fetch(form.action, {
                    method: form.method || 'POST',
                    body: formData,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    },
                    credentials: 'same-origin'
                });

                if (response.redirected) {
                    // Handle redirect as content load
                    const redirectedUrl = response.url;
                    const html = await response.text();
                    
                    const { page } = DashboardNav.normalizeNavigationTarget(redirectedUrl);
                    await DashboardNav.renderContent(html, page);
                    
                    // Update URL and state
                    history.pushState({ page, url: redirectedUrl }, '', redirectedUrl);
                    State.currentPage = page;
                    DashboardNav.updateNavigation(page);

                    // Success message is now handled by initializeComponents picking up TempData from the rendered HTML
                    return;
                } else if (response.ok) {
                    const html = await response.text();
                    
                    // Check for errors in response
                    if (html.includes('validation-summary-errors') || html.includes('field-validation-error')) {
                        // Re-render form with errors
                        const container = form.closest('.card-body, .modal-body') || form.parentElement;
                        const parser = new DOMParser();
                        const doc = parser.parseFromString(html, 'text/html');
                        const newForm = doc.querySelector('form');
                        if (newForm && container) {
                            container.innerHTML = newForm.outerHTML;
                        }
                        Toast.warning('Please correct the errors and try again');
                    } else {
                        // Success - render returned content
                        Modal.closeAll();
                        await DashboardNav.renderContent(html, State.currentPage);
                        // Success message is now handled by initializeComponents picking up TempData
                    }
                } else {
                    hasError = true;
                    throw new Error('Form submission failed');
                }
            } catch (error) {
                if (hasError) {
                    console.error('Form error:', error);
                }
            } finally {
                Loader.hide();
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalContent;
                }
            }
        }
    };

    /**
     * Data Table Controller
     */
    const DataTable = {
        init(tableId, options = {}) {
            const table = document.getElementById(tableId);
            if (!table) return;

            this.addSorting(table);
            this.addSearch(table, options);
            this.addPagination(table, options);
        },

        addSorting(table) {
            table.querySelectorAll('th[data-sortable]').forEach(th => {
                th.style.cursor = 'pointer';
                th.addEventListener('click', () => {
                    const column = th.cellIndex;
                    const tbody = table.querySelector('tbody');
                    const rows = Array.from(tbody.querySelectorAll('tr'));
                    const isAsc = th.dataset.sortDir !== 'asc';

                    rows.sort((a, b) => {
                        const aVal = a.cells[column].textContent.trim();
                        const bVal = b.cells[column].textContent.trim();
                        return isAsc ? aVal.localeCompare(bVal) : bVal.localeCompare(aVal);
                    });

                    table.querySelectorAll('th').forEach(h => delete h.dataset.sortDir);
                    th.dataset.sortDir = isAsc ? 'asc' : 'desc';

                    rows.forEach(row => tbody.appendChild(row));
                });
            });
        },

        addSearch(table, options) {
            // Implement client-side search if needed
        },

        addPagination(table, options) {
            // Implement client-side pagination if needed
        }
    };

    /**
     * Attendance Actions
     */
    const AttendanceActions = {
        async markStatus(attendanceId, status) {
            try {
                Loader.show();
                
                const response = await fetch('/Teacher/UpdateAttendanceStatus', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'X-Requested-With': 'XMLHttpRequest'
                    },
                    body: JSON.stringify({ attendanceId, status }),
                    credentials: 'same-origin'
                });

                if (response.ok) {
                    // Update UI
                    const row = document.querySelector(`[data-attendance-id="${attendanceId}"]`);
                    if (row) {
                        const badge = row.querySelector('.badge');
                        if (badge) {
                            badge.className = `badge badge-${status.toLowerCase()}`;
                            badge.textContent = status;
                        }
                    }
                    Toast.success('Attendance updated');
                } else {
                    throw new Error('Failed to update');
                }
            } catch (error) {
                Toast.error('Failed to update attendance');
            } finally {
                Loader.hide();
            }
        }
    };

    /**
     * Initialize on DOM ready
     */
    document.addEventListener('DOMContentLoaded', () => {
        DashboardNav.init();
        Toast.init();

        // Expose utilities globally for inline handlers
        window.DashboardApp = {
            navigateTo: (page, url) => DashboardNav.navigateTo(page, url),
            openModal: (id, url) => Modal.open(id, url),
            closeModal: () => Modal.closeAll(),
            toast: Toast,
            refresh: () => DashboardNav.refreshCurrentPage(),
            sidebar: Sidebar,
            attendance: AttendanceActions
        };
    });

    // Add toast styles dynamically
    const toastStyles = document.createElement('style');
    toastStyles.textContent = `
        .toast-container {
            position: fixed;
            top: 80px;
            right: 24px;
            z-index: 9999;
            display: flex;
            flex-direction: column;
            gap: 8px;
        }
        
        .toast {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 12px 16px;
            background: white;
            border-radius: 8px;
            box-shadow: 0 10px 40px rgba(0,0,0,0.15);
            transform: translateX(120%);
            transition: transform 0.3s ease;
            min-width: 280px;
            border-left: 4px solid;
        }
        
        .toast.show { transform: translateX(0); }
        .toast.hide { transform: translateX(120%); }
        
        .toast-success { border-left-color: #10b981; }
        .toast-success i { color: #10b981; }
        
        .toast-error { border-left-color: #ef4444; }
        .toast-error i { color: #ef4444; }
        
        .toast-warning { border-left-color: #f59e0b; }
        .toast-warning i { color: #f59e0b; }
        
        .toast-info { border-left-color: #3b82f6; }
        .toast-info i { color: #3b82f6; }
        
        .toast span { flex: 1; font-size: 0.875rem; color: #374151; }
        
        .toast-close {
            background: none;
            border: none;
            color: #9ca3af;
            cursor: pointer;
            padding: 4px;
        }
        
        .toast-close:hover { color: #4b5563; }
    `;
    document.head.appendChild(toastStyles);

})();
