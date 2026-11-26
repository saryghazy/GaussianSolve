(() => {
    const input = document.getElementById("pdf-file");
    const zone = document.getElementById("pdf-drop-zone");
    const selected = document.getElementById("selected-pdf");
    if (!input || !zone || !selected) return;

    const maxBytes = 20 * 1024 * 1024;
    function showFile(file) {
        if (!file) return;
        if (!file.name.toLowerCase().endsWith(".pdf") || file.size > maxBytes) {
            selected.textContent = file.size > maxBytes ? "This file exceeds the 20 MB limit." : "Choose a PDF file.";
            input.value = "";
            return;
        }
        selected.textContent = `${file.name} · ${(file.size / (1024 * 1024)).toFixed(2)} MB`;
    }

    input.addEventListener("change", () => showFile(input.files?.[0]));
    ["dragenter", "dragover"].forEach(name => zone.addEventListener(name, event => {
        event.preventDefault();
        zone.classList.add("is-dragging");
    }));
    ["dragleave", "drop"].forEach(name => zone.addEventListener(name, event => {
        event.preventDefault();
        zone.classList.remove("is-dragging");
    }));
    zone.addEventListener("drop", event => {
        const file = event.dataTransfer?.files?.[0];
        if (!file) return;
        const transfer = new DataTransfer();
        transfer.items.add(file);
        input.files = transfer.files;
        showFile(file);
    });
})();
