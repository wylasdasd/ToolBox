(function () {
    var KEY = 'app-theme';

    function current() {
        try {
            return localStorage.getItem(KEY) || 'auto';
        } catch (e) {
            return 'auto';
        }
    }

    function apply() {
        var theme = current();
        if (theme === 'auto') {
            document.documentElement.removeAttribute('data-theme');
        } else {
            document.documentElement.setAttribute('data-theme', theme);
        }
        document.querySelectorAll('[data-theme-option]').forEach(function (btn) {
            btn.classList.toggle('active', btn.getAttribute('data-theme-option') === theme);
        });
    }

    function set(theme) {
        if (theme === 'auto') {
            try { localStorage.removeItem(KEY); } catch (e) { }
        } else {
            try { localStorage.setItem(KEY, theme); } catch (e) { }
        }
        apply();
    }

    window.appTheme = { current: current, apply: apply, set: set };
    apply();
})();
