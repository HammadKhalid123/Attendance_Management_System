/**
 * Attendance Management System
 * Professional UI JavaScript with HCI Best Practices
 * - Accessibility (ARIA, keyboard navigation)
 * - Usability feedback (visual, auditory cues)
 * - Cognitive load optimization
 * - Error prevention & recovery
 */

// ===================================
// GLOBAL CONFIGURATION
// ===================================
const AMS = {
    config: {
        toastDuration: 5000,
        animationDuration: 300,
        debounceDelay: 300,
        autoSaveInterval: 30000
    },
    
    // State management
    state: {
        isDarkMode: false,
        activeModals: [],
        pendingChanges: false,
        notifications: []
    }
};

// ===================================
// TOAST NOTIFICATION SYSTEM
// ===================================
const Toast = {
    container: null,
    
    init() {
        this.container = document.getElementById('toast-container');
        if (!this.container) {
            this.container = document.createElement('div');
            this.container.id = 'toast-container';
            this.container.className = 'fixed top-20 right-4 z-50 space-y-2';
            this.container.setAttribute('aria-live', 'polite');
            this.container.setAttribute('aria-atomic', 'true');
            document.body.appendChild(this.container);
        }
    },
    
    show(message, type = 'info', options = {}) {
        const {
            duration = AMS.config.toastDuration,
            title = null,
            action = null,
            actionText = 'Undo'
        } = options;
        
        const icons = {
            success: 'fa-check-circle',
            error: 'fa-times-circle',
            warning: 'fa-exclamation-triangle',
            info: 'fa-info-circle'
        };
        
        const colors = {
            success: 'bg-green-600',
            error: 'bg-red-600',
            warning: 'bg-yellow-500',
            info: 'bg-blue-600'
        };
        
        const toast = document.createElement('div');
        toast.className = `${colors[type]} text-white rounded-xl shadow-2xl overflow-hidden transform translate-x-full transition-all duration-300 max-w-sm`;
        toast.setAttribute('role', 'alert');
        toast.setAttribute('aria-live', 'assertive');
        
        toast.innerHTML = `
            <div class="px-4 py-3 flex items-start gap-3">
                <div class="shrink-0 mt-0.5">
                    <i class="fas ${icons[type]} text-lg"></i>
                </div>
                <div class="grow min-w-0">
                    ${title ? `<p class="font-semibold text-sm">${title}</p>` : ''}
                    <p class="text-sm ${title ? 'opacity-90' : ''}">${message}</p>
                    ${action ? `<button class="mt-2 text-sm font-semibold underline hover:no-underline focus:outline-none focus:ring-2 focus:ring-white focus:ring-offset-2 focus:ring-offset-${type === 'warning' ? 'yellow' : type}-500 rounded" onclick="(${action})()">${actionText}</button>` : ''}
                </div>
                <button onclick="Toast.dismiss(this.closest('[role=alert]'))" 
                        class="shrink-0 p-1 hover:bg-white/20 rounded-lg transition-colors focus:outline-none focus:ring-2 focus:ring-white" 
                        aria-label="Dismiss notification">
                    <i class="fas fa-times"></i>
                </button>
            </div>
            ${duration > 0 ? `<div class="h-1 bg-white/30"><div class="h-full bg-white/60 transition-all ease-linear" style="animation: toast-progress ${duration}ms linear forwards"></div></div>` : ''}
        `;
        
        this.container.appendChild(toast);
        
        // Animate in
        requestAnimationFrame(() => {
            toast.classList.remove('translate-x-full');
        });
        
        // Auto dismiss
        if (duration > 0) {
            setTimeout(() => this.dismiss(toast), duration);
        }
        
        // Play sound for important notifications
        if (type === 'error' || type === 'warning') {
            this.playNotificationSound(type);
        }
        
        return toast;
    },
    
    dismiss(toast) {
        if (!toast || !toast.parentNode) return;
        
        toast.classList.add('translate-x-full', 'opacity-0');
        setTimeout(() => toast.remove(), AMS.config.animationDuration);
    },
    
    success(message, options) { return this.show(message, 'success', options); },
    error(message, options) { return this.show(message, 'error', options); },
    warning(message, options) { return this.show(message, 'warning', options); },
    info(message, options) { return this.show(message, 'info', options); },
    
    playNotificationSound(type) {
        // Optional: Add notification sounds
        // const audio = new Audio(`/sounds/${type}.mp3`);
        // audio.volume = 0.3;
        // audio.play().catch(() => {});
    }
};

// Add CSS for toast progress animation
const toastStyles = document.createElement('style');
toastStyles.textContent = `
    @keyframes toast-progress {
        from { width: 100%; }
        to { width: 0%; }
    }
`;
document.head.appendChild(toastStyles);

// ===================================
// MODAL SYSTEM
// ===================================
const Modal = {
    show(options = {}) {
        const {
            title = 'Confirm',
            message = 'Are you sure?',
            type = 'confirm', // confirm, alert, prompt, custom
            confirmText = 'Confirm',
            cancelText = 'Cancel',
            confirmClass = 'btn-primary',
            icon = null,
            dangerous = false,
            onConfirm = () => {},
            onCancel = () => {},
            content = null
        } = options;
        
        const icons = {
            warning: { icon: 'fa-exclamation-triangle', bg: 'bg-yellow-100', color: 'text-yellow-600' },
            danger: { icon: 'fa-trash-alt', bg: 'bg-red-100', color: 'text-red-600' },
            info: { icon: 'fa-info-circle', bg: 'bg-blue-100', color: 'text-blue-600' },
            success: { icon: 'fa-check-circle', bg: 'bg-green-100', color: 'text-green-600' },
            question: { icon: 'fa-question-circle', bg: 'bg-purple-100', color: 'text-purple-600' }
        };
        
        const iconConfig = icon ? icons[icon] : (dangerous ? icons.danger : icons.question);
        
        const backdrop = document.createElement('div');
        backdrop.className = 'fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center p-4 opacity-0 transition-opacity duration-300';
        backdrop.setAttribute('role', 'dialog');
        backdrop.setAttribute('aria-modal', 'true');
        backdrop.setAttribute('aria-labelledby', 'modal-title');
        
        backdrop.innerHTML = `
            <div class="bg-white rounded-2xl shadow-2xl max-w-md w-full transform scale-95 transition-transform duration-300" role="document">
                <div class="p-6">
                    <div class="flex items-start gap-4">
                        <div class="shrink-0 w-12 h-12 ${iconConfig.bg} rounded-full flex items-center justify-center">
                            <i class="fas ${iconConfig.icon} ${iconConfig.color} text-xl"></i>
                        </div>
                        <div class="grow">
                            <h3 id="modal-title" class="text-lg font-semibold text-gray-900">${title}</h3>
                            <p class="mt-2 text-sm text-gray-600">${message}</p>
                            ${content ? `<div class="mt-4">${content}</div>` : ''}
                        </div>
                    </div>
                </div>
                <div class="px-6 py-4 bg-gray-50 rounded-b-2xl flex justify-end gap-3">
                    ${type !== 'alert' ? `
                        <button type="button" class="btn btn-secondary modal-cancel">
                            ${cancelText}
                        </button>
                    ` : ''}
                    <button type="button" class="btn ${dangerous ? 'btn-danger' : confirmClass} modal-confirm">
                        ${confirmText}
                    </button>
                </div>
            </div>
        `;
        
        document.body.appendChild(backdrop);
        AMS.state.activeModals.push(backdrop);
        
        // Animate in
        requestAnimationFrame(() => {
            backdrop.classList.remove('opacity-0');
            backdrop.querySelector('[role="document"]').classList.remove('scale-95');
        });
        
        // Focus management
        const firstFocusable = backdrop.querySelector('button');
        firstFocusable?.focus();
        
        // Event handlers
        const close = (confirmed = false) => {
            backdrop.classList.add('opacity-0');
            backdrop.querySelector('[role="document"]').classList.add('scale-95');
            setTimeout(() => {
                backdrop.remove();
                AMS.state.activeModals.pop();
            }, AMS.config.animationDuration);
            
            if (confirmed) {
                onConfirm();
            } else {
                onCancel();
            }
        };
        
        backdrop.querySelector('.modal-confirm')?.addEventListener('click', () => close(true));
        backdrop.querySelector('.modal-cancel')?.addEventListener('click', () => close(false));
        backdrop.addEventListener('click', (e) => {
            if (e.target === backdrop) close(false);
        });
        
        // Keyboard handling
        backdrop.addEventListener('keydown', (e) => {
            if (e.key === 'Escape') close(false);
            if (e.key === 'Enter' && type === 'alert') close(true);
        });
        
        return { close };
    },
    
    confirm(message, onConfirm) {
        return this.show({ message, onConfirm, type: 'confirm' });
    },
    
    alert(message, title = 'Notice') {
        return this.show({ message, title, type: 'alert', confirmText: 'OK' });
    },
    
    danger(message, onConfirm) {
        return this.show({
            message,
            onConfirm,
            type: 'confirm',
            dangerous: true,
            icon: 'danger',
            title: 'Confirm Deletion',
            confirmText: 'Delete'
        });
    }
};

// ===================================
// LOADING STATES
// ===================================
const Loading = {
    overlay: null,
    
    show(message = 'Processing...') {
        if (this.overlay) return;
        
        this.overlay = document.createElement('div');
        this.overlay.className = 'fixed inset-0 bg-black/50 backdrop-blur-sm z-50 flex items-center justify-center opacity-0 transition-opacity duration-300';
        this.overlay.innerHTML = `
            <div class="bg-white rounded-2xl p-8 flex flex-col items-center shadow-2xl">
                <div class="relative">
                    <div class="w-16 h-16 border-4 border-blue-200 rounded-full"></div>
                    <div class="absolute inset-0 w-16 h-16 border-4 border-blue-600 rounded-full border-t-transparent animate-spin"></div>
                </div>
                <p class="mt-4 text-gray-700 font-medium">${message}</p>
                <p class="mt-1 text-sm text-gray-500">Please wait...</p>
            </div>
        `;
        
        document.body.appendChild(this.overlay);
        requestAnimationFrame(() => this.overlay.classList.remove('opacity-0'));
    },
    
    hide() {
        if (!this.overlay) return;
        
        this.overlay.classList.add('opacity-0');
        setTimeout(() => {
            this.overlay?.remove();
            this.overlay = null;
        }, AMS.config.animationDuration);
    },
    
    // Button loading state
    setButton(button, loading = true) {
        if (loading) {
            button.dataset.originalContent = button.innerHTML;
            button.disabled = true;
            button.innerHTML = `
                <svg class="animate-spin h-5 w-5 mr-2" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                </svg>
                Processing...
            `;
        } else {
            button.disabled = false;
            button.innerHTML = button.dataset.originalContent;
        }
    }
};

// ===================================
// FORM VALIDATION & FEEDBACK
// ===================================
const FormValidator = {
    init(form) {
        if (!form) return;
        
        const inputs = form.querySelectorAll('input, select, textarea');
        
        inputs.forEach(input => {
            // Real-time validation
            input.addEventListener('blur', () => this.validateField(input));
            input.addEventListener('input', () => {
                if (input.classList.contains('is-invalid')) {
                    this.validateField(input);
                }
            });
        });
        
        // Form submission
        form.addEventListener('submit', (e) => {
            let isValid = true;
            inputs.forEach(input => {
                if (!this.validateField(input)) {
                    isValid = false;
                }
            });
            
            if (!isValid) {
                e.preventDefault();
                Toast.error('Please fix the errors in the form');
                
                // Focus first error
                const firstError = form.querySelector('.is-invalid');
                firstError?.focus();
            }
        });
    },
    
    validateField(input) {
        const value = input.value.trim();
        const rules = this.getRules(input);
        let isValid = true;
        let message = '';
        
        // Required validation
        if (rules.required && !value) {
            isValid = false;
            message = `${this.getLabel(input)} is required`;
        }
        
        // Email validation
        if (isValid && rules.email && value) {
            const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
            if (!emailRegex.test(value)) {
                isValid = false;
                message = 'Please enter a valid email address';
            }
        }
        
        // Min length
        if (isValid && rules.minLength && value.length < rules.minLength) {
            isValid = false;
            message = `Must be at least ${rules.minLength} characters`;
        }
        
        // Pattern
        if (isValid && rules.pattern && !new RegExp(rules.pattern).test(value)) {
            isValid = false;
            message = rules.patternMessage || 'Invalid format';
        }
        
        this.setFieldState(input, isValid, message);
        return isValid;
    },
    
    getRules(input) {
        return {
            required: input.hasAttribute('required'),
            email: input.type === 'email',
            minLength: parseInt(input.getAttribute('minlength')) || 0,
            pattern: input.getAttribute('pattern'),
            patternMessage: input.dataset.patternMessage
        };
    },
    
    getLabel(input) {
        const label = document.querySelector(`label[for="${input.id}"]`);
        return label?.textContent?.replace('*', '').trim() || input.name || 'Field';
    },
    
    setFieldState(input, isValid, message) {
        const group = input.closest('.form-group');
        const existingFeedback = group?.querySelector('.form-feedback');
        
        input.classList.remove('is-valid', 'is-invalid');
        input.classList.add(isValid ? 'is-valid' : 'is-invalid');
        
        if (group) {
            group.classList.remove('has-success', 'has-error');
            group.classList.add(isValid ? 'has-success' : 'has-error');
        }
        
        existingFeedback?.remove();
        
        if (!isValid && message) {
            const feedback = document.createElement('div');
            feedback.className = 'form-feedback error';
            feedback.innerHTML = `<i class="fas fa-exclamation-circle"></i> ${message}`;
            input.parentNode.appendChild(feedback);
        }
    }
};

// ===================================
// ATTENDANCE MARKING SYSTEM
// ===================================
const AttendanceMarker = {
    changes: new Map(),
    
    init() {
        document.querySelectorAll('.attendance-student-card').forEach(card => {
            this.initCard(card);
        });
        
        // Bulk actions
        document.getElementById('mark-all-present')?.addEventListener('click', () => this.markAll('Present'));
        document.getElementById('mark-all-absent')?.addEventListener('click', () => this.markAll('Absent'));
        
        // Save button
        document.getElementById('save-attendance')?.addEventListener('click', () => this.save());
        
        // Warn before leaving with unsaved changes
        window.addEventListener('beforeunload', (e) => {
            if (this.changes.size > 0) {
                e.preventDefault();
                e.returnValue = '';
            }
        });
    },
    
    initCard(card) {
        const studentId = card.dataset.studentId;
        const toggleBtns = card.querySelectorAll('.status-toggle-btn');
        
        toggleBtns.forEach(btn => {
            btn.addEventListener('click', () => {
                const status = btn.dataset.status;
                this.setStatus(card, studentId, status);
                
                // Visual feedback
                this.animateStatusChange(card, status);
            });
        });
    },
    
    setStatus(card, studentId, status) {
        // Update UI
        card.classList.remove('present', 'absent', 'leave');
        card.classList.add(status.toLowerCase());
        
        // Update toggle buttons
        card.querySelectorAll('.status-toggle-btn').forEach(btn => {
            btn.classList.remove('active', 'present', 'absent', 'leave');
            if (btn.dataset.status === status) {
                btn.classList.add('active', status.toLowerCase());
            }
        });
        
        // Track change
        this.changes.set(studentId, status);
        this.updateSaveButton();
    },
    
    animateStatusChange(card, status) {
        // Add pulse animation
        card.classList.add('animate-pulse');
        setTimeout(() => card.classList.remove('animate-pulse'), 500);
        
        // Show mini toast
        const statusColors = {
            'Present': 'green',
            'Absent': 'red',
            'Leave': 'yellow'
        };
        
        const indicator = document.createElement('div');
        indicator.className = `absolute top-2 right-2 px-2 py-1 bg-${statusColors[status]}-500 text-white text-xs rounded-full transform scale-0 transition-transform duration-200`;
        indicator.textContent = status;
        card.appendChild(indicator);
        
        requestAnimationFrame(() => indicator.classList.remove('scale-0'));
        setTimeout(() => {
            indicator.classList.add('scale-0');
            setTimeout(() => indicator.remove(), 200);
        }, 1000);
    },
    
    markAll(status) {
        Modal.confirm(
            `Mark all students as ${status}?`,
            () => {
                document.querySelectorAll('.attendance-student-card').forEach(card => {
                    const studentId = card.dataset.studentId;
                    this.setStatus(card, studentId, status);
                });
                Toast.success(`All students marked as ${status}`);
            }
        );
    },
    
    updateSaveButton() {
        const saveBtn = document.getElementById('save-attendance');
        if (saveBtn) {
            saveBtn.disabled = this.changes.size === 0;
            const count = this.changes.size;
            saveBtn.innerHTML = count > 0
                ? `<i class="fas fa-save mr-2"></i> Save Changes (${count})`
                : `<i class="fas fa-save mr-2"></i> Save Attendance`;
        }
    },
    
    async save() {
        if (this.changes.size === 0) {
            Toast.info('No changes to save');
            return;
        }
        
        Loading.show('Saving attendance...');
        
        try {
            // Prepare data
            const data = Array.from(this.changes.entries()).map(([studentId, status]) => ({
                studentId,
                status
            }));
            
            // Submit form or API call
            const form = document.getElementById('attendance-form');
            if (form) {
                // Update hidden inputs
                data.forEach(({ studentId, status }) => {
                    const input = form.querySelector(`input[name="attendance_${studentId}"]`);
                    if (input) input.value = status;
                });
                form.submit();
            }
            
            // Clear changes after successful save
            this.changes.clear();
            this.updateSaveButton();
            
            // Show success with confirmation animation
            Loading.hide();
            this.showConfirmation();
            
        } catch (error) {
            Loading.hide();
            Toast.error('Failed to save attendance. Please try again.');
            console.error('Save error:', error);
        }
    },
    
    showConfirmation() {
        const overlay = document.createElement('div');
        overlay.className = 'fixed inset-0 bg-black/50 z-50 flex items-center justify-center';
        overlay.innerHTML = `
            <div class="bg-white rounded-2xl p-8 text-center transform scale-0 transition-transform duration-500">
                <div class="confirmation-check mb-4">
                    <i class="fas fa-check"></i>
                </div>
                <h3 class="text-xl font-bold text-gray-900 mb-2">Attendance Saved!</h3>
                <p class="text-gray-600">All changes have been recorded successfully.</p>
            </div>
        `;
        
        document.body.appendChild(overlay);
        requestAnimationFrame(() => {
            overlay.querySelector('div > div').classList.remove('scale-0');
        });
        
        setTimeout(() => {
            overlay.classList.add('opacity-0');
            setTimeout(() => overlay.remove(), 300);
        }, 2000);
    }
};

// ===================================
// SEARCH & FILTER
// ===================================
const SearchFilter = {
    init(inputSelector, targetSelector) {
        const input = document.querySelector(inputSelector);
        const targets = document.querySelectorAll(targetSelector);
        
        if (!input || targets.length === 0) return;
        
        let debounceTimer;
        
        input.addEventListener('input', () => {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(() => {
                const query = input.value.toLowerCase().trim();
                let visibleCount = 0;
                
                targets.forEach(target => {
                    const text = target.textContent.toLowerCase();
                    const matches = query === '' || text.includes(query);
                    
                    target.style.display = matches ? '' : 'none';
                    if (matches) visibleCount++;
                });
                
                // Update results count
                const counter = document.querySelector('.search-results-count');
                if (counter) {
                    counter.textContent = `${visibleCount} result${visibleCount !== 1 ? 's' : ''}`;
                }
                
                // Show no results message
                const noResults = document.querySelector('.no-search-results');
                if (noResults) {
                    noResults.style.display = visibleCount === 0 ? '' : 'none';
                }
                
            }, AMS.config.debounceDelay);
        });
        
        // Keyboard shortcut to focus search
        document.addEventListener('keydown', (e) => {
            if ((e.ctrlKey || e.metaKey) && e.key === 'k') {
                e.preventDefault();
                input.focus();
            }
        });
    }
};

// ===================================
// TABLE SORTING
// ===================================
const TableSort = {
    init(tableSelector) {
        const table = document.querySelector(tableSelector);
        if (!table) return;
        
        const headers = table.querySelectorAll('th.sortable');
        
        headers.forEach((header, index) => {
            header.addEventListener('click', () => {
                this.sortTable(table, index, header);
            });
            
            // Make sortable via keyboard
            header.setAttribute('tabindex', '0');
            header.addEventListener('keydown', (e) => {
                if (e.key === 'Enter' || e.key === ' ') {
                    e.preventDefault();
                    this.sortTable(table, index, header);
                }
            });
        });
    },
    
    sortTable(table, columnIndex, header) {
        const tbody = table.querySelector('tbody');
        const rows = Array.from(tbody.querySelectorAll('tr'));
        
        // Determine sort direction
        const isAsc = header.classList.contains('asc');
        
        // Remove sort classes from all headers
        table.querySelectorAll('th.sortable').forEach(th => {
            th.classList.remove('asc', 'desc');
        });
        
        // Add sort class to clicked header
        header.classList.add(isAsc ? 'desc' : 'asc');
        
        // Sort rows
        rows.sort((a, b) => {
            const aValue = a.cells[columnIndex].textContent.trim();
            const bValue = b.cells[columnIndex].textContent.trim();
            
            // Try numeric sort first
            const aNum = parseFloat(aValue);
            const bNum = parseFloat(bValue);
            
            if (!isNaN(aNum) && !isNaN(bNum)) {
                return isAsc ? bNum - aNum : aNum - bNum;
            }
            
            // Fall back to string sort
            return isAsc 
                ? bValue.localeCompare(aValue) 
                : aValue.localeCompare(bValue);
        });
        
        // Animate re-ordering
        rows.forEach(row => {
            row.style.opacity = '0';
            tbody.appendChild(row);
        });
        
        requestAnimationFrame(() => {
            rows.forEach((row, i) => {
                setTimeout(() => {
                    row.style.opacity = '1';
                    row.style.transition = 'opacity 0.2s ease';
                }, i * 20);
            });
        });
    }
};

// ===================================
// PASSWORD TOGGLE & STRENGTH
// ===================================
const PasswordField = {
    init() {
        document.querySelectorAll('input[type="password"]').forEach(input => {
            this.addToggle(input);
            this.addStrengthMeter(input);
        });
    },
    
    addToggle(input) {
        const wrapper = input.closest('.relative') || input.parentNode;
        
        const toggleBtn = document.createElement('button');
        toggleBtn.type = 'button';
        toggleBtn.className = 'absolute inset-y-0 right-0 pr-3 flex items-center text-gray-400 hover:text-gray-600';
        toggleBtn.innerHTML = '<i class="fas fa-eye" aria-hidden="true"></i>';
        toggleBtn.setAttribute('aria-label', 'Toggle password visibility');
        
        toggleBtn.addEventListener('click', () => {
            const isPassword = input.type === 'password';
            input.type = isPassword ? 'text' : 'password';
            toggleBtn.innerHTML = `<i class="fas fa-eye${isPassword ? '-slash' : ''}" aria-hidden="true"></i>`;
        });
        
        // Only add if not already present
        if (!wrapper.querySelector('[aria-label="Toggle password visibility"]')) {
            wrapper.appendChild(toggleBtn);
        }
    },
    
    addStrengthMeter(input) {
        if (!input.dataset.showStrength) return;
        
        const meter = document.createElement('div');
        meter.className = 'password-strength mt-2';
        meter.innerHTML = `
            <div class="password-strength-bar"></div>
            <div class="password-strength-bar"></div>
            <div class="password-strength-bar"></div>
            <div class="password-strength-bar"></div>
        `;
        
        input.parentNode.appendChild(meter);
        
        input.addEventListener('input', () => {
            const strength = this.calculateStrength(input.value);
            meter.setAttribute('data-strength', strength);
        });
    },
    
    calculateStrength(password) {
        let strength = 0;
        
        if (password.length >= 8) strength++;
        if (password.length >= 12) strength++;
        if (/[a-z]/.test(password) && /[A-Z]/.test(password)) strength++;
        if (/\d/.test(password)) strength++;
        if (/[^a-zA-Z0-9]/.test(password)) strength++;
        
        return Math.min(4, strength);
    }
};

// ===================================
// ACCESSIBILITY ENHANCEMENTS
// ===================================
const Accessibility = {
    init() {
        // Announce dynamic content changes
        this.setupLiveRegion();
        
        // Enhanced keyboard navigation
        this.setupKeyboardNav();
        
        // Focus trap for modals
        this.setupFocusTrap();
        
        // High contrast mode detection
        this.detectContrastMode();
    },
    
    setupLiveRegion() {
        const liveRegion = document.createElement('div');
        liveRegion.id = 'live-region';
        liveRegion.className = 'sr-only';
        liveRegion.setAttribute('aria-live', 'polite');
        liveRegion.setAttribute('aria-atomic', 'true');
        document.body.appendChild(liveRegion);
    },
    
    announce(message) {
        const liveRegion = document.getElementById('live-region');
        if (liveRegion) {
            liveRegion.textContent = message;
            setTimeout(() => liveRegion.textContent = '', 1000);
        }
    },
    
    setupKeyboardNav() {
        // Global keyboard shortcuts
        document.addEventListener('keydown', (e) => {
            // Escape closes modals/dropdowns
            if (e.key === 'Escape') {
                const modal = document.querySelector('[role="dialog"]:not(.hidden)');
                modal?.querySelector('.modal-cancel, [aria-label="Close"]')?.click();
            }
            
            // Tab key feedback
            if (e.key === 'Tab') {
                document.body.classList.add('keyboard-nav');
            }
        });
        
        // Remove keyboard nav class on mouse use
        document.addEventListener('mousedown', () => {
            document.body.classList.remove('keyboard-nav');
        });
    },
    
    setupFocusTrap() {
        document.addEventListener('keydown', (e) => {
            if (e.key !== 'Tab') return;
            
            const modal = document.querySelector('[role="dialog"]:not(.hidden)');
            if (!modal) return;
            
            const focusable = modal.querySelectorAll('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])');
            const first = focusable[0];
            const last = focusable[focusable.length - 1];
            
            if (e.shiftKey && document.activeElement === first) {
                e.preventDefault();
                last.focus();
            } else if (!e.shiftKey && document.activeElement === last) {
                e.preventDefault();
                first.focus();
            }
        });
    },
    
    detectContrastMode() {
        const mediaQuery = window.matchMedia('(prefers-contrast: high)');
        if (mediaQuery.matches) {
            document.body.classList.add('high-contrast');
        }
        
        mediaQuery.addEventListener('change', (e) => {
            document.body.classList.toggle('high-contrast', e.matches);
        });
    }
};

// ===================================
// THEME MANAGER
// ===================================
const ThemeManager = {
    init() {
        // Check for saved preference
        const savedTheme = localStorage.getItem('theme');
        const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
        
        if (savedTheme === 'dark' || (!savedTheme && prefersDark)) {
            this.setDark(true);
        }
        
        // Listen for system theme changes
        window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', (e) => {
            if (!localStorage.getItem('theme')) {
                this.setDark(e.matches);
            }
        });
    },
    
    toggle() {
        const isDark = document.documentElement.classList.contains('dark-mode');
        this.setDark(!isDark);
        localStorage.setItem('theme', isDark ? 'light' : 'dark');
        Toast.info(`${isDark ? 'Light' : 'Dark'} mode enabled`);
    },
    
    setDark(dark) {
        document.documentElement.classList.toggle('dark-mode', dark);
        AMS.state.isDarkMode = dark;
    }
};

// ===================================
// MOBILE MENU
// ===================================
function toggleMobileMenu() {
    const menu = document.getElementById('mobile-menu');
    const icon = document.getElementById('menu-icon');
    const button = icon?.closest('button');
    
    if (!menu) return;
    
    const isOpen = !menu.classList.contains('hidden');
    
    if (isOpen) {
        menu.classList.add('hidden');
        icon?.classList.remove('fa-times');
        icon?.classList.add('fa-bars');
        button?.setAttribute('aria-expanded', 'false');
    } else {
        menu.classList.remove('hidden');
        icon?.classList.remove('fa-bars');
        icon?.classList.add('fa-times');
        button?.setAttribute('aria-expanded', 'true');
    }
}

// ===================================
// INITIALIZATION
// ===================================
document.addEventListener('DOMContentLoaded', () => {
    // Initialize all modules
    Toast.init();
    Accessibility.init();
    ThemeManager.init();
    PasswordField.init();
    
    // Initialize forms
    document.querySelectorAll('form[data-validate]').forEach(form => {
        FormValidator.init(form);
    });
    
    // Initialize attendance marking if present
    if (document.querySelector('.attendance-student-card')) {
        AttendanceMarker.init();
    }
    
    // Initialize search
    SearchFilter.init('#search-input', 'tbody tr');
    
    // Initialize table sorting
    TableSort.init('.data-table');
    
    // Auto-dismiss alerts
    setTimeout(() => {
        document.querySelectorAll('.alert-success, .alert-info').forEach(alert => {
            alert.style.transition = 'opacity 0.5s, transform 0.5s';
            alert.style.opacity = '0';
            alert.style.transform = 'translateY(-10px)';
            setTimeout(() => alert.remove(), 500);
        });
    }, 5000);
    
    // Add ripple effect to buttons
    document.querySelectorAll('.btn').forEach(btn => {
        btn.classList.add('ripple');
    });
    
    // Confirmation for delete actions
    document.querySelectorAll('[data-confirm]').forEach(el => {
        el.addEventListener('click', (e) => {
            e.preventDefault();
            Modal.danger(
                el.dataset.confirm || 'Are you sure you want to delete this item?',
                () => {
                    if (el.href) window.location.href = el.href;
                    else el.closest('form')?.submit();
                }
            );
        });
    });
    
    console.log('✅ Attendance Management System UI initialized');
});

// ===================================
// STUDENT COURSE ASSIGNMENT LOGIC
// ===================================
$(document).on('input', '#studentSearch', function () {
    var value = $(this).val().toLowerCase();
    $("tbody tr").filter(function () {
        $(this).toggle($(this).text().toLowerCase().indexOf(value) > -1)
    });
});

$(document).on('change', '#BatchId', function () {
    var batchId = $(this).val();
    if (!batchId) {
        $('#SectionId').empty().append('<option value="">-- Select Section --</option>');
        $('#StudentId').empty().append('<option value="">-- Select Student --</option>');
        return;
    }

    $('#SectionId').empty().append('<option>Loading...</option>');
    $('#StudentId').empty().append('<option value="">-- Select Student --</option>');

    $.get('/StudentCourse/GetSectionsByBatch', { batchId: batchId })
        .done(function (data) {
            $('#SectionId').empty().append('<option value="">-- Select Section --</option>');
            $.each(data, function (i, section) {
                $('#SectionId').append(`<option value="${section.sectionId}">${section.sectionName}</option>`);
            });
        })
        .fail(function (err) {
            console.error("Error loading sections:", err);
        });
});

$(document).on('change', '#SectionId', function () {
    var sectionId = $(this).val();
    if (!sectionId) {
        $('#StudentId').empty().append('<option value="">-- Select Student --</option>');
        return;
    }

    $('#StudentId').empty().append('<option>Loading...</option>');

    $.get('/StudentCourse/GetStudentsBySection', { sectionId: sectionId })
        .done(function (data) {
            $('#StudentId').empty().append('<option value="">-- Select Student --</option>');
            $.each(data, function (i, student) {
                $('#StudentId').append(`<option value="${student.userId}">${student.fullName}</option>`);
            });
        })
        .fail(function (err) {
            console.error("Error loading students:", err);
        });
});

// ===================================
// STUDENT SEARCH FILTERING
// ===================================
$(document).on('input', '#studentSearch', function () {
    var searchTerm = $(this).val().toLowerCase();
    var visibleCount = 0;
    
    // Show/hide clear button
    if (searchTerm) {
        $('#clearSearch').removeClass('hidden');
    } else {
        $('#clearSearch').addClass('hidden');
    }

    $('table tbody tr').each(function () {
        // Skip the "no results" row if it exists
        if ($(this).hasClass('no-results-row')) return;

        var studentName = $(this).find('td:first').text().toLowerCase();
        if (studentName.includes(searchTerm)) {
            $(this).show();
            visibleCount++;
        } else {
            $(this).hide();
        }
    });

    // Handle "No results" message
    var tbody = $('table tbody');
    tbody.find('.no-results-row').remove();
    if (visibleCount === 0 && searchTerm !== "") {
        tbody.append('<tr class="no-results-row"><td colspan="100%" class="px-6 py-10 text-center text-gray-500"><i class="fas fa-search mr-2"></i> No students found matching "' + searchTerm + '"</td></tr>');
    }
});

$(document).on('click', '#clearSearch', function() {
    $('#studentSearch').val('').trigger('input').focus();
});

// Export for global use
window.AMS = AMS;
window.Toast = Toast;
window.Modal = Modal;
window.Loading = Loading;
window.toggleMobileMenu = toggleMobileMenu;