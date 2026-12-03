(() => {
    const updatePasswordMatch = (form) => {
        const password = form.elements.namedItem("password");
        const confirmPassword = form.elements.namedItem("confirmPassword");

        if (!(password instanceof HTMLInputElement) || !(confirmPassword instanceof HTMLInputElement)) {
            return;
        }

        const mismatch = confirmPassword.value.length > 0 && password.value !== confirmPassword.value;
        confirmPassword.setCustomValidity(mismatch ? "Passwords do not match." : "");
    };

    document.addEventListener("input", (event) => {
        const input = event.target;

        if (!(input instanceof HTMLInputElement) ||
            (input.name !== "password" && input.name !== "confirmPassword") ||
            !input.form) {
            return;
        }

        updatePasswordMatch(input.form);
    });

    document.addEventListener("submit", (event) => {
        const form = event.target;

        if (!(form instanceof HTMLFormElement) || form.id !== "registrationForm") {
            return;
        }

        updatePasswordMatch(form);
        if (!form.reportValidity()) {
            event.preventDefault();
        }
    });
})();
