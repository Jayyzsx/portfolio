// Portfolio interactions: accessible image viewer, safe delete confirmation, and submit feedback.
(() => {
    "use strict";

    // Project gallery: open images in an accessible dialog with keyboard navigation.
    const galleryLinks = () => Array.from(document.querySelectorAll(".pf-lightbox-trigger"));
    let galleryIndex = 0;
    let lightbox;

    function buildLightbox() {
        if (lightbox) return lightbox;

        const dialog = document.createElement("dialog");
        dialog.className = "pf-lightbox";
        dialog.setAttribute("aria-label", "Project image viewer");

        const close = document.createElement("button");
        close.type = "button";
        close.className = "pf-lightbox-close";
        close.textContent = "×";
        close.setAttribute("aria-label", "Close image viewer");

        const previous = document.createElement("button");
        previous.type = "button";
        previous.className = "pf-lightbox-prev";
        previous.textContent = "‹";
        previous.setAttribute("aria-label", "Previous image");

        const next = document.createElement("button");
        next.type = "button";
        next.className = "pf-lightbox-next";
        next.textContent = "›";
        next.setAttribute("aria-label", "Next image");

        const image = document.createElement("img");
        image.className = "pf-lightbox-image";
        image.alt = "";

        const caption = document.createElement("p");
        caption.className = "pf-lightbox-caption";

        dialog.append(close, previous, image, next, caption);
        document.body.append(dialog);

        const show = (index) => {
            const links = galleryLinks();
            if (!links.length) return;
            galleryIndex = (index + links.length) % links.length;
            const thumbnail = links[galleryIndex].querySelector("img");
            image.src = thumbnail.currentSrc || thumbnail.src;
            image.alt = thumbnail.alt || "Project image";
            caption.textContent = (galleryIndex + 1) + " / " + links.length;
            previous.hidden = links.length < 2;
            next.hidden = links.length < 2;
        };

        close.addEventListener("click", () => dialog.close());
        previous.addEventListener("click", () => show(galleryIndex - 1));
        next.addEventListener("click", () => show(galleryIndex + 1));
        dialog.addEventListener("click", (event) => {
            if (event.target === dialog) dialog.close();
        });
        dialog.addEventListener("keydown", (event) => {
            if (event.key === "ArrowLeft") { event.preventDefault(); show(galleryIndex - 1); }
            if (event.key === "ArrowRight") { event.preventDefault(); show(galleryIndex + 1); }
        });

        dialog.openImage = show;
        lightbox = dialog;
        return dialog;
    }

    document.addEventListener("click", (event) => {
        const link = event.target.closest(".pf-lightbox-trigger");
        if (!link) return;
        const links = galleryLinks();
        const index = links.indexOf(link);
        if (index < 0) return;
        event.preventDefault();
        const dialog = buildLightbox();
        dialog.openImage(index);
        if (!dialog.open) dialog.showModal();
    });

    // Confirm destructive actions before their POST request is sent.
    // Disable submit controls after a valid submit to prevent accidental double posts.
    document.addEventListener("submit", (event) => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) return;

        if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) {
            event.preventDefault();
            return;
        }

        if (form.dataset.submitting === "true") {
            event.preventDefault();
            return;
        }
        form.dataset.submitting = "true";

        form.querySelectorAll('button[type="submit"], input[type="submit"]').forEach((button) => {
            button.disabled = true;
            if (button instanceof HTMLButtonElement) {
                button.dataset.originalText = button.textContent;
                button.textContent = "Please wait…";
            } else {
                button.dataset.originalValue = button.value;
                button.value = "Please wait…";
            }
        });
    });
})();
