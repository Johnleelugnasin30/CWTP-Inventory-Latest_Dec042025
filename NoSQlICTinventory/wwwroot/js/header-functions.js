// Header Functions - Notifications, Dark Mode, Profile Menu
// Complete rewrite to ensure all icons are clickable

(function() {
    'use strict';
    
    // Wait for DOM to be fully loaded
    function init() {
        // Try multiple times to ensure elements are found
        let attempts = 0;
        const maxAttempts = 10;
        
        function tryInit() {
            attempts++;
            
            const bellIcon = document.querySelector('.header-icon .fa-bell')?.closest('.header-icon');
            const moonIcon = document.querySelector('.header-icon .fa-moon, .header-icon .fa-sun')?.closest('.header-icon');
            const profileImg = document.querySelector('.header-profile');
            
            if (bellIcon && moonIcon && profileImg) {
                // All elements found, initialize
                setupNotifications(bellIcon);
                setupDarkMode(moonIcon);
                setupProfileMenu(profileImg);
                setupClickOutside();
                console.log('Header functions initialized successfully');
            } else if (attempts < maxAttempts) {
                // Retry after 100ms
                setTimeout(tryInit, 100);
            } else {
                console.error('Failed to initialize header functions after', maxAttempts, 'attempts');
            }
        }
        
        // Start initialization
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', tryInit);
        } else {
            setTimeout(tryInit, 50);
        }
    }
    
    // Setup Notifications
    function setupNotifications(bellIcon) {
        // Remove any existing event listeners by cloning
        const newBellIcon = bellIcon.cloneNode(true);
        bellIcon.parentNode.replaceChild(newBellIcon, bellIcon);
        
        // Create dropdown if it doesn't exist
        if (!document.getElementById('notificationsDropdown')) {
            const dropdown = document.createElement('div');
            dropdown.className = 'header-dropdown-menu';
            dropdown.id = 'notificationsDropdown';
            dropdown.innerHTML = `
                <div class="dropdown-header">
                    <div class="dropdown-title">
                        <i class="fas fa-bell" style="color: #f39c12; margin-right: 0.5rem;"></i> Notifications
                    </div>
                    <button class="dropdown-close" type="button">
                        <i class="fas fa-times"></i>
                    </button>
                </div>
                <div class="dropdown-body" id="notificationsBody">
                    <div class="dropdown-empty">
                        <i class="fas fa-bell-slash" style="font-size: 2rem; margin-bottom: 0.5rem; opacity: 0.5; color: #95a5a6;"></i>
                        <p>No new notifications</p>
                    </div>
                </div>
                <div class="dropdown-footer">
                    <a href="#" class="dropdown-footer-link">View All Notifications</a>
                </div>
            `;
            
            newBellIcon.parentElement.appendChild(dropdown);
            
            // Close button handler
            dropdown.querySelector('.dropdown-close').addEventListener('click', function(e) {
                e.stopPropagation();
                closeDropdown('notificationsDropdown');
            });
            
            // Footer link handler
            dropdown.querySelector('.dropdown-footer-link').addEventListener('click', function(e) {
                e.preventDefault();
                closeDropdown('notificationsDropdown');
            });
        }
        
        // Make icon clickable
        newBellIcon.style.cursor = 'pointer';
        newBellIcon.style.pointerEvents = 'auto';
        newBellIcon.style.userSelect = 'none';
        
        // Add click event
        newBellIcon.addEventListener('click', function(e) {
            e.preventDefault();
            e.stopPropagation();
            toggleDropdown('notificationsDropdown');
            loadNotifications();
        });
        
        // Load initial notifications
        loadNotifications();
    }
    
    // Setup Dark Mode
    function setupDarkMode(moonIcon) {
        // Remove any existing event listeners by cloning
        const newMoonIcon = moonIcon.cloneNode(true);
        moonIcon.parentNode.replaceChild(newMoonIcon, moonIcon);
        
        // Check for saved theme
        const savedTheme = localStorage.getItem('theme');
        if (savedTheme === 'dark') {
            document.body.classList.add('dark-mode');
            const icon = newMoonIcon.querySelector('i');
            if (icon) icon.className = 'fas fa-sun';
        }
        
        // Make icon clickable
        newMoonIcon.style.cursor = 'pointer';
        newMoonIcon.style.pointerEvents = 'auto';
        newMoonIcon.style.userSelect = 'none';
        
        // Add click event
        newMoonIcon.addEventListener('click', function(e) {
            e.preventDefault();
            e.stopPropagation();
            toggleDarkMode();
        });
    }
    
    // Setup Profile Menu
    function setupProfileMenu(profileImg) {
        // Get parent container
        const parentContainer = profileImg.parentElement;
        if (!parentContainer) return;
        
        // Remove any existing dropdown
        const existingDropdown = document.getElementById('profileDropdown');
        if (existingDropdown) {
            existingDropdown.remove();
        }
        
        // Get user info
        const userName = profileImg.alt || 'User';
        const userEmail = profileImg.getAttribute('data-user-email') || 'user@example.com';
        const userRole = profileImg.getAttribute('data-user-role') || 'user';
        
        // Determine settings page
        let settingsPage = '/User/Settings';
        if (userRole === 'admin') {
            settingsPage = '/Admin/Dashboard';
        } else if (userRole === 'editor') {
            settingsPage = '/Editor/Dashboard';
        }
        
        // Create dropdown
        const dropdown = document.createElement('div');
        dropdown.className = 'header-dropdown-menu profile-dropdown-menu';
        dropdown.id = 'profileDropdown';
        dropdown.innerHTML = `
            <div class="profile-header">
                <div class="profile-icon-wrapper">
                    <img src="${profileImg.src}" alt="Profile" class="profile-avatar" />
                    <i class="fas fa-user-circle profile-logo-icon"></i>
                </div>
                <div class="profile-info">
                    <div class="profile-name">${userName}</div>
                    <div class="profile-email">${userEmail}</div>
                </div>
            </div>
            <div class="profile-menu-divider"></div>
            <a href="${settingsPage}" class="profile-menu-item">
                <i class="fas fa-cog"></i>
                <span>Settings</span>
            </a>
            <a href="/Account/Logout" class="profile-menu-item" onclick="event.preventDefault(); window.location.href='/Account/Logout';">
                <i class="fas fa-sign-out-alt"></i>
                <span>Logout</span>
            </a>
        `;
        
        parentContainer.appendChild(dropdown);
        parentContainer.classList.add('header-dropdown');
        
        // Make clickable
        profileImg.style.cursor = 'pointer';
        profileImg.style.pointerEvents = 'auto';
        parentContainer.style.cursor = 'pointer';
        parentContainer.style.pointerEvents = 'auto';
        
        // Add click event to image
        profileImg.addEventListener('click', function(e) {
            e.preventDefault();
            e.stopPropagation();
            toggleDropdown('profileDropdown');
        });
        
        // Also add to parent container
        parentContainer.addEventListener('click', function(e) {
            if (e.target === profileImg || e.target === parentContainer || e.target.closest('.header-profile')) {
                e.preventDefault();
                e.stopPropagation();
                toggleDropdown('profileDropdown');
            }
        });
    }
    
    // Toggle Dark Mode
    function toggleDarkMode() {
        const body = document.body;
        const moonIcon = document.querySelector('.header-icon .fa-moon, .header-icon .fa-sun')?.closest('.header-icon');
        
        body.classList.toggle('dark-mode');
        
        if (body.classList.contains('dark-mode')) {
            localStorage.setItem('theme', 'dark');
            if (moonIcon) {
                const icon = moonIcon.querySelector('i');
                if (icon) {
                    icon.className = 'fas fa-sun';
                }
            }
        } else {
            localStorage.setItem('theme', 'light');
            if (moonIcon) {
                const icon = moonIcon.querySelector('i');
                if (icon) {
                    icon.className = 'fas fa-moon';
                }
            }
        }
    }
    
    // Toggle Dropdown
    function toggleDropdown(dropdownId) {
        const dropdown = document.getElementById(dropdownId);
        if (!dropdown) {
            console.warn('Dropdown not found:', dropdownId);
            return;
        }
        
        // Close all other dropdowns
        document.querySelectorAll('.header-dropdown-menu.show').forEach(menu => {
            if (menu.id !== dropdownId) {
                menu.classList.remove('show');
            }
        });
        
        // Toggle current dropdown
        dropdown.classList.toggle('show');
    }
    
    // Close Dropdown
    function closeDropdown(dropdownId) {
        const dropdown = document.getElementById(dropdownId);
        if (dropdown) {
            dropdown.classList.remove('show');
        }
    }
    
    // Setup Click Outside
    function setupClickOutside() {
        document.addEventListener('click', function(e) {
            if (!e.target.closest('.header-dropdown')) {
                document.querySelectorAll('.header-dropdown-menu.show').forEach(menu => {
                    menu.classList.remove('show');
                });
            }
        });
    }
    
    // Load Notifications
    function loadNotifications() {
        const header = document.querySelector('.header');
        const pendingRequests = header?.getAttribute('data-pending-requests') || '0';
        const unreadMessages = header?.getAttribute('data-unread-messages') || '0';
        
        const notificationsBody = document.getElementById('notificationsBody');
        if (!notificationsBody) return;
        
        // Clear existing
        notificationsBody.innerHTML = '';
        
        let hasNotifications = false;
        
        // Add pending requests notification
        if (parseInt(pendingRequests) > 0) {
            hasNotifications = true;
            const item = document.createElement('div');
            item.className = 'dropdown-item';
            item.innerHTML = `
                <div class="dropdown-item-icon" style="background: #f39c1220; color: #f39c12;">
                    <i class="fas fa-hand-holding"></i>
                </div>
                <div class="dropdown-item-content">
                    <div class="dropdown-item-title">Pending Borrow Requests</div>
                    <div class="dropdown-item-text">You have ${pendingRequests} pending request${parseInt(pendingRequests) > 1 ? 's' : ''} to review</div>
                    <div class="dropdown-item-time">Just now</div>
                </div>
            `;
            notificationsBody.appendChild(item);
        }
        
        // Add unread messages notification
        if (parseInt(unreadMessages) > 0) {
            hasNotifications = true;
            const item = document.createElement('div');
            item.className = 'dropdown-item';
            item.innerHTML = `
                <div class="dropdown-item-icon" style="background: #3498db20; color: #3498db;">
                    <i class="fas fa-envelope"></i>
                </div>
                <div class="dropdown-item-content">
                    <div class="dropdown-item-title">Unread Messages</div>
                    <div class="dropdown-item-text">You have ${unreadMessages} unread message${parseInt(unreadMessages) > 1 ? 's' : ''}</div>
                    <div class="dropdown-item-time">Just now</div>
                </div>
            `;
            notificationsBody.appendChild(item);
        }
        
        // Show empty state if no notifications
        if (!hasNotifications) {
            notificationsBody.innerHTML = `
                <div class="dropdown-empty">
                    <i class="fas fa-bell-slash" style="font-size: 2rem; margin-bottom: 0.5rem; opacity: 0.5; color: #95a5a6;"></i>
                    <p>No new notifications</p>
                </div>
            `;
        }
        
        // Update badge
        updateNotificationBadge(hasNotifications ? (parseInt(pendingRequests) + parseInt(unreadMessages)) : 0);
    }
    
    // Update Notification Badge
    function updateNotificationBadge(count) {
        const bellIcon = document.querySelector('.header-icon .fa-bell')?.closest('.header-icon');
        if (!bellIcon) return;
        
        // Remove existing badge
        const existingBadge = bellIcon.querySelector('.notification-badge');
        if (existingBadge) {
            existingBadge.remove();
        }
        
        // Add badge if there are notifications
        if (count > 0) {
            const badge = document.createElement('span');
            badge.className = 'notification-badge';
            badge.textContent = count > 99 ? '99+' : count.toString();
            bellIcon.style.position = 'relative';
            bellIcon.appendChild(badge);
        }
    }
    
    // Make functions globally available
    window.toggleDropdown = toggleDropdown;
    window.closeDropdown = closeDropdown;
    window.toggleDarkMode = toggleDarkMode;
    
    // Initialize
    init();
})();
