/**
 * Global Dark Mode Toggle
 * Centralized theme management with localStorage persistence
 * Uses theme-dark class on <html> for global dark mode
 */

(function() {
    'use strict';

    // Get initial theme: localStorage only (light is default)
    function getInitialTheme() {
        const saved = localStorage.getItem('theme');
        if (saved === 'light' || saved === 'dark') {
            return saved;
        }
        // Default to light mode
        return 'light';
    }

    // Initialize theme on page load (early, before body renders)
    function initTheme() {
        const theme = getInitialTheme();
        const html = document.documentElement;
        
        // Remove all theme classes
        html.classList.remove('theme-dark', 'dark-mode');
        document.body.classList.remove('dark-mode');
        
        // Apply theme-dark class for dark mode
        if (theme === 'dark') {
            html.classList.add('theme-dark');
        }
        
        // Also set data-theme for CSS variable support
        html.setAttribute('data-theme', theme);
        
        // Update toggle button icon if it exists
        updateToggleIcon(theme);
    }

    // Update toggle button icon based on current theme
    function updateToggleIcon(theme) {
        const toggleBtn = document.getElementById('themeToggle');
        if (!toggleBtn) return;
        
        const icon = toggleBtn.querySelector('i');
        if (!icon) return;
        
        if (theme === 'dark') {
            // Dark mode active: show sun icon (☀️) - user wants to switch to light
            icon.className = 'fas fa-sun';
            toggleBtn.setAttribute('aria-label', 'Switch to light mode');
            toggleBtn.setAttribute('title', 'Switch to light mode');
        } else {
            // Light mode active: show moon icon (🌙) - user wants to switch to dark
            icon.className = 'far fa-moon';
            toggleBtn.setAttribute('aria-label', 'Switch to dark mode');
            toggleBtn.setAttribute('title', 'Switch to dark mode');
        }
    }

    // Toggle theme
    function toggleTheme() {
        const html = document.documentElement;
        const currentTheme = html.classList.contains('theme-dark') ? 'dark' : 'light';
        const newTheme = currentTheme === 'dark' ? 'light' : 'dark';
        
        // Remove all theme classes
        html.classList.remove('theme-dark', 'dark-mode');
        document.body.classList.remove('dark-mode');
        
        // Apply theme-dark class for dark mode
        if (newTheme === 'dark') {
            html.classList.add('theme-dark');
        }
        
        // Update data-theme attribute
        html.setAttribute('data-theme', newTheme);
        
        // Save to localStorage
        localStorage.setItem('theme', newTheme);
        
        // Update toggle icon
        updateToggleIcon(newTheme);
    }

    // Initialize immediately (before DOM ready for early application)
    initTheme();

    // Also initialize on DOM ready (in case DOM wasn't ready)
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function() {
            initTheme();
            attachToggleHandler();
        });
    } else {
        attachToggleHandler();
    }

    // Attach click handler to toggle button
    function attachToggleHandler() {
        const toggleBtn = document.getElementById('themeToggle');
        if (toggleBtn) {
            // Remove any existing listeners by cloning
            const newBtn = toggleBtn.cloneNode(true);
            if (toggleBtn.parentNode) {
                toggleBtn.parentNode.replaceChild(newBtn, toggleBtn);
            }
            
            // Attach click handler
            newBtn.addEventListener('click', function(e) {
                e.preventDefault();
                e.stopPropagation();
                toggleTheme();
            });
            
            // Also handle touch events for mobile
            newBtn.addEventListener('touchend', function(e) {
                e.preventDefault();
                e.stopPropagation();
                toggleTheme();
            });
        }
    }

    // Expose toggle function globally
    window.toggleTheme = toggleTheme;
})();

