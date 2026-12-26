(() => {
    const storageKey = 'wichtly-theme';

    function updateButtons(theme) {
        const nextLabel = theme === 'dark'
            ? 'Zum hellen Design wechseln'
            : 'Zum dunklen Design wechseln';

        document.querySelectorAll('[data-theme-toggle]').forEach(button => {
            button.setAttribute('aria-label', nextLabel);
            button.setAttribute('title', nextLabel);
            button.setAttribute('aria-pressed', String(theme === 'dark'));

            const icon = button.querySelector('i');
            if (icon) {
                icon.className = theme === 'dark' ? 'bi bi-sun' : 'bi bi-moon-stars';
            }

            const text = button.querySelector('span');
            if (text) {
                text.textContent = theme === 'dark' ? 'Helles Design' : 'Dunkles Design';
            }
        });
    }

    function applyTheme(theme, save = false) {
        document.documentElement.dataset.theme = theme;
        updateButtons(theme);

        if (save) {
            try {
                localStorage.setItem(storageKey, theme);
            } catch {
                // Theme remains active for the current page if storage is unavailable.
            }
        }
    }

    function restoreSavedTheme() {
        let storedTheme = null;
        try {
            storedTheme = localStorage.getItem(storageKey);
        } catch {
            // Fall back to the browser preference if storage is unavailable.
        }

        const preferredTheme = window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
        applyTheme(storedTheme === 'dark' || storedTheme === 'light' ? storedTheme : preferredTheme);
    }

    restoreSavedTheme();

    function registerEnhancedNavigationHandler() {
        if (window.Blazor?.addEventListener) {
            window.Blazor.addEventListener('enhancedload', restoreSavedTheme);
            return;
        }

        document.addEventListener('DOMContentLoaded', () => {
            window.Blazor?.addEventListener?.('enhancedload', restoreSavedTheme);
        }, { once: true });
    }

    registerEnhancedNavigationHandler();

    document.addEventListener('click', event => {
        const button = event.target.closest('[data-theme-toggle]');
        if (!button) return;

        const currentTheme = document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light';
        applyTheme(currentTheme === 'dark' ? 'light' : 'dark', true);
    });
})();
