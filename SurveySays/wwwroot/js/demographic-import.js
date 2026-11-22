// Show immediate feedback after the browser submits the selected JSON file.
(() => {
    "use strict";

    const form = document.querySelector("#importForm");
    const fileInput = document.querySelector("#demographicFile");
    const button = document.querySelector("#importButton");
    const spinner = document.querySelector("#importSpinner");
    const buttonText = document.querySelector("#importButtonText");
    const progress = document.querySelector("#importProgress");

    if (!form || !fileInput || !button || !spinner || !buttonText || !progress) {
        return;
    }

    const updateSubmitButton = () => {
        button.disabled = fileInput.files.length === 0;
    };

    fileInput.addEventListener("change", updateSubmitButton);

    form.addEventListener("submit", () => {
        if (!form.checkValidity()) {
            return;
        }

        button.disabled = true;
        spinner.hidden = false;
        buttonText.textContent = "Processing…";
        progress.hidden = false;
    });
})();
