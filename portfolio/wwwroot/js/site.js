// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.


/* Reusable accessibility preferences. Saved locally; no account or database required. */
(() => {
    const root = document.documentElement;
    const panel = document.getElementById("accessibilityPanel");
    const toggle = document.getElementById("accessibilityToggle");
    if (!panel || !toggle) return;

    const defaults = { textSize: "normal", highContrast: false, dyslexiaFont: false, reduceMotion: false, lightTheme: false };
    const key = "portfolio-accessibility-settings";
    let settings = { ...defaults };
    try { settings = { ...defaults, ...JSON.parse(localStorage.getItem(key) || "{}") }; } catch { settings = { ...defaults }; }

    const status = document.getElementById("accessibilityStatus");
    const setStatus = message => { if (status) status.textContent = message; };
    const save = () => {
        try { localStorage.setItem(key, JSON.stringify(settings)); setStatus("Settings are saved on this device."); }
        catch { setStatus("Settings apply for this visit but could not be saved."); }
    };
    const apply = () => {
        root.dataset.textSize = settings.textSize;
        root.classList.toggle("access-high-contrast", settings.highContrast);
        root.classList.toggle("access-dyslexia", settings.dyslexiaFont);
        root.classList.toggle("access-reduce-motion", settings.reduceMotion);
        root.classList.toggle("access-light", settings.lightTheme);
        document.querySelectorAll("[data-text-size]").forEach(button => {
            button.setAttribute("aria-pressed", String(button.dataset.textSize === settings.textSize));
        });
        document.getElementById("accessHighContrast").checked = settings.highContrast;
        document.getElementById("accessDyslexiaFont").checked = settings.dyslexiaFont;
        document.getElementById("accessReduceMotion").checked = settings.reduceMotion;
        document.getElementById("accessLightTheme").checked = settings.lightTheme;
    };
    const update = (name, value) => { settings[name] = value; apply(); save(); };

    toggle.addEventListener("click", () => {
        const opening = panel.hidden;
        panel.hidden = !opening;
        toggle.setAttribute("aria-expanded", String(opening));
        if (opening) document.getElementById("accessibilityClose").focus();
    });
    document.getElementById("accessibilityClose").addEventListener("click", () => {
        panel.hidden = true; toggle.setAttribute("aria-expanded", "false"); toggle.focus();
    });
    panel.querySelectorAll("[data-text-size]").forEach(button =>
        button.addEventListener("click", () => update("textSize", button.dataset.textSize)));
    document.getElementById("accessHighContrast").addEventListener("change", e => update("highContrast", e.target.checked));
    document.getElementById("accessDyslexiaFont").addEventListener("change", e => update("dyslexiaFont", e.target.checked));
    document.getElementById("accessReduceMotion").addEventListener("change", e => update("reduceMotion", e.target.checked));
    document.getElementById("accessLightTheme").addEventListener("change", e => update("lightTheme", e.target.checked));
    document.getElementById("accessibilityReset").addEventListener("click", () => {
        settings = { ...defaults }; apply(); save(); setStatus("Accessibility settings have been reset.");
    });
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && !panel.hidden) {
            panel.hidden = true; toggle.setAttribute("aria-expanded", "false"); toggle.focus();
        }
    });
    apply();
})();
