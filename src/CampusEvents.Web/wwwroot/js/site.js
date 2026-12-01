(function () {
    "use strict";

    // =========================================================================
    // 1. Theme Toggle (Dark Mode & Soft Light Mode)
    // =========================================================================
    var themeBtn = document.getElementById("themeToggleBtn");
    if (themeBtn) {
        var syncThemeButton = function () {
            var current = document.documentElement.getAttribute("data-theme") || "light";
            themeBtn.setAttribute("aria-pressed", current === "dark" ? "true" : "false");
        };

        syncThemeButton();

        themeBtn.addEventListener("click", function () {
            var current = document.documentElement.getAttribute("data-theme") || "light";
            var next = current === "dark" ? "light" : "dark";
            document.documentElement.setAttribute("data-theme", next);
            try {
                localStorage.setItem("campus-theme", next);
            } catch (e) { }
            syncThemeButton();
        });
    }

    // =========================================================================
    // 2. Mobile Slide-Out Navigation Drawer
    // =========================================================================
    var drawer = document.getElementById("mobileDrawer");
    var drawerBackdrop = document.getElementById("drawerBackdrop");
    var drawerOpenBtn = document.getElementById("drawerOpenBtn");
    var drawerCloseBtn = document.getElementById("drawerCloseBtn");

    var closeDrawer = function () {
        if (!drawer || !drawerBackdrop) return;
        drawer.classList.remove("is-open");
        drawerBackdrop.classList.remove("is-open");
        drawer.setAttribute("aria-hidden", "true");
        drawerBackdrop.setAttribute("aria-hidden", "true");
        if (drawerOpenBtn) {
            drawerOpenBtn.setAttribute("aria-expanded", "false");
        }
    };

    var openDrawer = function () {
        if (!drawer || !drawerBackdrop) return;
        drawer.classList.add("is-open");
        drawerBackdrop.classList.add("is-open");
        drawer.setAttribute("aria-hidden", "false");
        drawerBackdrop.setAttribute("aria-hidden", "false");
        if (drawerOpenBtn) {
            drawerOpenBtn.setAttribute("aria-expanded", "true");
        }
        if (drawerCloseBtn) {
            drawerCloseBtn.focus();
        }
    };

    if (drawerOpenBtn) drawerOpenBtn.addEventListener("click", openDrawer);
    if (drawerCloseBtn) drawerCloseBtn.addEventListener("click", closeDrawer);
    if (drawerBackdrop) drawerBackdrop.addEventListener("click", closeDrawer);

    if (drawer) {
        drawer.querySelectorAll("a.nav-link").forEach(function (link) {
            link.addEventListener("click", closeDrawer);
        });
    }

    // =========================================================================
    // 3. Floating Toast Notifications (4s Auto-Dismiss)
    // =========================================================================
    var dismissToast = function (toast) {
        if (!toast || toast.dataset.dismissing === "true") return;
        toast.dataset.dismissing = "true";
        toast.classList.add("is-hiding");
        window.setTimeout(function () {
            toast.remove();
        }, 250);
    };

    document.querySelectorAll(".toast").forEach(function (toast) {
        var closeBtn = toast.querySelector(".toast-close");
        if (closeBtn) {
            closeBtn.addEventListener("click", function () {
                dismissToast(toast);
            });
        }

        var delay = parseInt(toast.getAttribute("data-auto-dismiss") || "4000", 10);
        if (!isNaN(delay) && delay > 0) {
            window.setTimeout(function () {
                dismissToast(toast);
            }, delay);
        }
    });

    // =========================================================================
    // 4. Unified Custom Confirmation Modal
    // =========================================================================
    var confirmModal = document.getElementById("confirmModal");
    var confirmTitle = document.getElementById("confirmModalTitle");
    var confirmMessage = document.getElementById("confirmModalMessage");
    var confirmCancel = document.getElementById("confirmModalCancel");
    var confirmAccept = document.getElementById("confirmModalAccept");

    var pendingForm = null;
    var pendingSubmitter = null;

    var closeModal = function () {
        if (!confirmModal) return;
        confirmModal.classList.remove("is-open");
        confirmModal.setAttribute("aria-hidden", "true");
        pendingForm = null;
        pendingSubmitter = null;
    };

    var openModal = function (form, submitter) {
        if (!confirmModal || !confirmTitle || !confirmMessage || !confirmAccept) return;

        pendingForm = form;
        pendingSubmitter = submitter || null;

        confirmTitle.textContent = form.getAttribute("data-confirm-title") || "Confirm Action";
        confirmMessage.textContent = form.getAttribute("data-confirm-message") || "Are you sure you want to proceed?";
        confirmAccept.textContent = form.getAttribute("data-confirm-button") || "Confirm";

        confirmModal.classList.add("is-open");
        confirmModal.setAttribute("aria-hidden", "false");
        confirmCancel.focus();
    };

    if (confirmCancel) confirmCancel.addEventListener("click", closeModal);

    if (confirmModal) {
        confirmModal.addEventListener("click", function (e) {
            if (e.target === confirmModal) {
                closeModal();
            }
        });
    }

    if (confirmAccept) {
        confirmAccept.addEventListener("click", function () {
            if (!pendingForm) return;
            var formToSubmit = pendingForm;
            var submitterToUse = pendingSubmitter;
            formToSubmit.dataset.confirmed = "true";
            closeModal();

            if (typeof formToSubmit.requestSubmit === "function") {
                if (submitterToUse && formToSubmit.contains(submitterToUse)) {
                    formToSubmit.requestSubmit(submitterToUse);
                } else {
                    formToSubmit.requestSubmit();
                }
            } else {
                lockFormSubmit(formToSubmit, submitterToUse);
                formToSubmit.submit();
            }
        });
    }

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") {
            if (confirmModal && confirmModal.classList.contains("is-open")) {
                closeModal();
            }
            if (drawer && drawer.classList.contains("is-open")) {
                closeDrawer();
            }
        }
    });

    // =========================================================================
    // 5. Double-Submit Guard on Valid Forms
    // =========================================================================
    function lockFormSubmit(form, submitter) {
        form.dataset.submitting = "true";
        var buttons = form.querySelectorAll('button[type="submit"], input[type="submit"]');
        var targetBtn = submitter && form.contains(submitter) ? submitter : buttons[0];

        buttons.forEach(function (btn) {
            if (!btn.dataset.originalText) {
                btn.dataset.originalText = btn.tagName === "INPUT" ? btn.value : btn.textContent;
            }
            btn.disabled = true;
            btn.classList.add("is-loading");
        });

        if (targetBtn) {
            if (targetBtn.tagName === "INPUT") {
                targetBtn.value = "Processing...";
            } else {
                targetBtn.textContent = "Processing...";
            }
        }
    }

    document.addEventListener("submit", function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement)) return;

        // Require custom confirmation modal before submitting sensitive actions
        if (form.hasAttribute("data-confirm-message") && form.dataset.confirmed !== "true") {
            e.preventDefault();
            openModal(form, e.submitter || null);
            return;
        }

        if (typeof form.checkValidity === "function" && !form.checkValidity()) {
            return;
        }

        if (form.dataset.submitting === "true") {
            e.preventDefault();
            return;
        }

        lockFormSubmit(form, e.submitter || null);
    });

    // Restore button states if user returns via browser back button (bfcache)
    window.addEventListener("pageshow", function (e) {
        if (!e.persisted) return;
        document.querySelectorAll("form").forEach(function (form) {
            delete form.dataset.submitting;
            delete form.dataset.confirmed;
            form.querySelectorAll('button[type="submit"], input[type="submit"]').forEach(function (btn) {
                btn.disabled = false;
                btn.classList.remove("is-loading");
                if (btn.dataset.originalText) {
                    if (btn.tagName === "INPUT") {
                        btn.value = btn.dataset.originalText;
                    } else {
                        btn.textContent = btn.dataset.originalText;
                    }
                }
            });
        });
    });
})();

(function () {
    "use strict";

    // =========================================================================
    // 6. Show / Hide Password Toggle
    // =========================================================================
    document.querySelectorAll(".password-toggle").forEach(function (toggleBtn) {
        toggleBtn.addEventListener("click", function () {
            var wrapper = toggleBtn.closest(".password-field");
            if (!wrapper) return;

            var input = wrapper.querySelector("input");
            if (!input) return;

            var isCurrentlyHidden = input.type === "password";
            input.type = isCurrentlyHidden ? "text" : "password";
            toggleBtn.classList.toggle("is-visible", isCurrentlyHidden);
            toggleBtn.setAttribute("aria-pressed", isCurrentlyHidden ? "true" : "false");
            toggleBtn.setAttribute("aria-label", isCurrentlyHidden ? "Hide password" : "Show password");
        });
    });

    // =========================================================================
    // 7. Forgot Password Informational Modal
    // =========================================================================
    var forgotBtn = document.getElementById("forgotPasswordBtn");
    var forgotModal = document.getElementById("forgotPasswordModal");
    var forgotCloseBtn = document.getElementById("forgotModalClose");

    var closeForgotModal = function () {
        if (!forgotModal) return;
        forgotModal.classList.remove("is-open");
        forgotModal.setAttribute("aria-hidden", "true");
    };

    var openForgotModal = function () {
        if (!forgotModal) return;
        forgotModal.classList.add("is-open");
        forgotModal.setAttribute("aria-hidden", "false");
        if (forgotCloseBtn) forgotCloseBtn.focus();
    };

    if (forgotBtn) forgotBtn.addEventListener("click", openForgotModal);
    if (forgotCloseBtn) forgotCloseBtn.addEventListener("click", closeForgotModal);

    if (forgotModal) {
        forgotModal.addEventListener("click", function (e) {
            if (e.target === forgotModal) {
                closeForgotModal();
            }
        });
    }

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape" && forgotModal && forgotModal.classList.contains("is-open")) {
            closeForgotModal();
        }
    });
})();
