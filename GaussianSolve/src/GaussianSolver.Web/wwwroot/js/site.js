(() => {
    const root = document.documentElement;
    const themeButton = document.getElementById("theme-toggle");
    root.lang = "en";
    root.dir = "ltr";

    const pageTitles = {
        Index: "Matrix solver", Solve: "Matrix solver",
        Equations: "Equation solver", SolveEquations: "Equation solver",
        Nonlinear: "Nonlinear solver", SolveNonlinear: "Nonlinear solver",
        Dashboard: "Dashboard", NewProblem: "New problem", UploadPdf: "Upload PDF",
        ReviewPdf: "Review extracted equations", MethodGuide: "Method guide", Settings: "Settings",
        History: "Problem history", Problem: "Problem details", Privacy: "Privacy"
    };
    const pageAction = document.getElementById("app-main")?.dataset.action;

    function applyEnglish() {
        document.querySelectorAll("[data-i18n-en]").forEach(element => {
            element.textContent = element.dataset.i18nEn;
        });
        document.querySelectorAll("[data-row][data-column]").forEach(input => {
            const row = Number(input.dataset.row) + 1;
            const column = Number(input.dataset.column) + 1;
            input.setAttribute("aria-label", `Row ${row}, column ${column}`);
        });
        document.querySelectorAll("[data-i18n-en-label]").forEach(element => {
            element.setAttribute("aria-label", element.dataset.i18nEnLabel);
        });
        document.querySelectorAll("[data-i18n-en-placeholder]").forEach(element => {
            element.placeholder = element.dataset.i18nEnPlaceholder;
        });
        const sidebarToggle = document.getElementById("sidebar-toggle");
        sidebarToggle?.setAttribute("aria-label", "Open navigation");
        themeButton?.setAttribute("aria-label", "Toggle appearance");
        if (pageTitles[pageAction]) {
            document.title = `${pageTitles[pageAction]} · Gaussian Solver`;
            const heading = document.getElementById("page-heading");
            if (heading) heading.textContent = pageTitles[pageAction];
        }
    }

    function setTheme(theme) {
        const selected = theme === "light" ? "light" : "dark";
        root.dataset.theme = selected;
        if (themeButton) themeButton.innerHTML = selected === "dark" ? '<span aria-hidden="true">☼</span>' : '<span aria-hidden="true">☾</span>';
        try { localStorage.setItem("gaussian-solver-theme", selected); } catch { /* storage may be disabled */ }
    }

    let theme = "dark";
    try { theme = localStorage.getItem("gaussian-solver-theme") || "dark"; } catch { /* storage may be disabled */ }
    setTheme(theme);
    applyEnglish();
    themeButton?.addEventListener("click", () => setTheme(root.dataset.theme === "dark" ? "light" : "dark"));
    document.querySelectorAll("[data-theme-choice]").forEach(choice => {
        choice.checked = choice.dataset.themeChoice === root.dataset.theme;
        choice.addEventListener("change", () => { if (choice.checked) setTheme(choice.dataset.themeChoice); });
    });

    const sidebar = document.getElementById("app-sidebar");
    const sidebarToggle = document.getElementById("sidebar-toggle");
    const sidebarScrim = document.getElementById("sidebar-scrim");
    function closeSidebar() {
        sidebar?.classList.remove("is-open");
        sidebarToggle?.setAttribute("aria-expanded", "false");
        if (sidebarScrim) sidebarScrim.hidden = true;
    }
    sidebarToggle?.addEventListener("click", () => {
        const opening = !sidebar?.classList.contains("is-open");
        sidebar?.classList.toggle("is-open", opening);
        sidebarToggle.setAttribute("aria-expanded", String(opening));
        if (sidebarScrim) sidebarScrim.hidden = !opening;
    });
    sidebarScrim?.addEventListener("click", closeSidebar);
    document.querySelectorAll("[data-action-link]").forEach(link => {
        const activeAction = { Solve: "Index", SolveEquations: "Equations", SolveNonlinear: "Nonlinear", ReviewPdf: "UploadPdf", UploadedPdf: "UploadPdf", Problem: "History", DeleteProblem: "History" }[pageAction] || pageAction;
        if (link.dataset.actionLink === activeAction) link.classList.add("active");
        link.addEventListener("click", closeSidebar);
    });

    document.addEventListener("click", event => {
        if (event.target.closest("[data-print-document]")) window.print();
        const stepButton = event.target.closest("[data-step-action]");
        if (!stepButton) return;
        const result = stepButton.closest(".result-panel");
        if (!result) return;
        const details = [...result.querySelectorAll(".step-item details")];
        const action = stepButton.dataset.stepAction;
        if (action === "all") {
            details.forEach(item => item.open = true);
            return;
        }
        if (action === "final") {
            details.forEach(item => item.open = false);
            result.scrollIntoView({ behavior: "smooth", block: "start" });
            return;
        }
        if (!details.length) return;
        const current = details.findIndex(item => item.open);
        const targetIndex = action === "next"
            ? Math.min(details.length - 1, current < 0 ? 0 : current + 1)
            : Math.max(0, current < 0 ? 0 : current - 1);
        details.forEach(item => item.open = false);
        details[targetIndex].open = true;
        details[targetIndex].scrollIntoView({ behavior: "smooth", block: "center" });
    });

    document.querySelectorAll("form").forEach(form => form.addEventListener("submit", event => {
        if (form.matches('[action*="DeleteProblem"]')) {
            if (!window.confirm("Delete this saved problem?")) event.preventDefault();
            return;
        }
        if (event.defaultPrevented || !form.checkValidity()) return;
        const button = form.querySelector('button[type="submit"]');
        if (!button || button.disabled) return;
        button.disabled = true;
        button.classList.add("is-loading");
        button.setAttribute("aria-busy", "true");
    }));

    const search = document.getElementById("history-search");
    if (search) {
        const rows = [...document.querySelectorAll("[data-history-row]")];
        const empty = document.getElementById("history-search-empty");
        search.addEventListener("input", () => {
            const term = search.value.trim().toLocaleLowerCase();
            let visible = 0;
            rows.forEach(row => {
                const matches = row.textContent.toLocaleLowerCase().includes(term);
                row.classList.toggle("history-row-hidden", !matches);
                if (matches) visible++;
            });
            if (empty) empty.hidden = visible !== 0 || rows.length === 0;
        });
    }

    const nonlinearMethod = document.getElementById("nonlinear-method");
    function updateNonlinearFields() {
        if (!nonlinearMethod) return;
        const method = nonlinearMethod.value;
        document.querySelectorAll("[data-method-field]").forEach(field => {
            const visible = field.dataset.methodField.split(" ").includes(method);
            field.hidden = !visible;
            field.querySelectorAll("input, select, textarea").forEach(input => input.disabled = !visible);
        });
    }
    nonlinearMethod?.addEventListener("change", updateNonlinearFields);
    updateNonlinearFields();
})();
