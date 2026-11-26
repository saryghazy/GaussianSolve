(() => {
    const rowsInput = document.getElementById("rows-count");
    const variablesInput = document.getElementById("variables-count");
    const applyButton = document.getElementById("apply-dimensions");
    const undoButton = document.getElementById("matrix-undo");
    const redoButton = document.getElementById("matrix-redo");
    const loadExampleButton = document.querySelector("[data-load-example]");
    const systemPreview = document.getElementById("system-equations");
    const matrixSummary = document.getElementById("matrix-summary");
    const table = document.querySelector(".matrix-grid");
    const body = document.getElementById("matrix-body");
    if (!rowsInput || !variablesInput || !applyButton || !undoButton || !redoButton || !table || !body) return;

    const undo = [];
    const redo = [];
    let current = capture();

    function capture(rowsOverride, variablesOverride) {
        return {
            rows: rowsOverride ?? (Number.parseInt(rowsInput.value, 10) || 1),
            variables: variablesOverride ?? (Number.parseInt(variablesInput.value, 10) || 1),
            values: [...body.querySelectorAll("input[name]")].map(input => [input.name, input.value])
        };
    }

    function updateButtons() {
        undoButton.disabled = undo.length === 0;
        redoButton.disabled = redo.length === 0;
    }

    function renderSystemPreview() {
        if (!systemPreview) return;
        const equations = [...body.rows].map(row => {
            const cells = [...row.querySelectorAll("input[name]")].map(input => input.value.trim());
            const coefficients = cells.slice(0, Number.parseInt(variablesInput.value, 10));
            const terms = [];
            coefficients.forEach((coefficient, index) => {
                if (!coefficient || Number(coefficient) === 0) return;
                const negative = coefficient.startsWith("-");
                const absolute = coefficient.replace(/^[+-]/, "");
                const numeric = Number(coefficient);
                const magnitude = Math.abs(numeric);
                const coefficientText = Number.isFinite(numeric)
                    ? (magnitude === 1 ? "" : String(magnitude))
                    : (/^\+?1(?:\.0+)?$/.test(absolute) ? "" : absolute);
                const term = `${coefficientText}x${index + 1}`;
                if (terms.length === 0) terms.push(negative ? `−${term}` : term);
                else terms.push(`${negative ? "−" : "+"} ${term}`);
            });
            const rightHandSide = cells[cells.length - 1] || "0";
            return `${terms.length ? terms.join(" ") : "0"} = ${rightHandSide}`;
        });
        systemPreview.replaceChildren(...equations.map(equation => {
            const line = document.createElement("div");
            line.textContent = equation;
            return line;
        }));
        if (matrixSummary) matrixSummary.textContent = `${body.rows.length} equations · ${variablesInput.value} unknowns`;
    }

    function updateMethodCards() {
        document.querySelectorAll(".method-option").forEach(option => {
            option.classList.toggle("selected", Boolean(option.querySelector('input[type="radio"]')?.checked));
        });
    }

    function remember(previous, next) {
        undo.push(previous);
        if (undo.length > 100) undo.shift();
        redo.length = 0;
        current = next;
        updateButtons();
    }

    function render(state) {
        const rows = Math.max(1, Math.min(10, state.rows));
        const variables = Math.max(1, Math.min(10, state.variables));
        const previousValues = new Map(state.values);
        rowsInput.value = rows;
        variablesInput.value = variables;

        const header = table.tHead.rows[0];
        header.replaceChildren();
        const numberHeading = document.createElement("th");
        numberHeading.scope = "col";
        numberHeading.textContent = "#";
        header.append(numberHeading);
        for (let column = 0; column < variables; column++) {
            const heading = document.createElement("th");
            heading.scope = "col";
            heading.textContent = `x${column + 1}`;
            header.append(heading);
        }
        const rhsHeading = document.createElement("th");
        rhsHeading.scope = "col";
        rhsHeading.className = "rhs-heading";
        rhsHeading.textContent = "b";
        header.append(rhsHeading);

        body.replaceChildren();
        for (let row = 0; row < rows; row++) {
            const tr = document.createElement("tr");
            const rowHeading = document.createElement("th");
            rowHeading.scope = "row";
            rowHeading.textContent = String(row + 1);
            tr.append(rowHeading);
            for (let column = 0; column <= variables; column++) {
                const td = document.createElement("td");
                if (column === variables) td.className = "rhs-cell";
                const input = document.createElement("input");
                input.className = "matrix-cell";
                input.name = `Values[${row}][${column}]`;
                input.dataset.row = String(row);
                input.dataset.column = String(column);
                input.value = previousValues.get(input.name) ?? "";
                input.inputMode = "decimal";
                input.autocomplete = "off";
                input.placeholder = "0";
                input.setAttribute("aria-label", document.documentElement.lang === "en"
                    ? `Row ${row + 1}, column ${column + 1}`
                    : `الصف ${row + 1}، العمود ${column + 1}`);
                td.append(input);
                tr.append(td);
            }
            body.append(tr);
        }
        current = capture(rows, variables);
        updateButtons();
        renderSystemPreview();
    }

    body.addEventListener("input", event => {
        if (!event.target.matches("input[name]")) return;
        const next = capture(current.rows, current.variables);
        if (JSON.stringify(next.values) !== JSON.stringify(current.values)) remember(current, next);
        renderSystemPreview();
    });

    body.addEventListener("keydown", event => {
        if (!event.target.matches("input[name]") || (!event.key.startsWith("Arrow") && event.key !== "Enter")) return;
        const row = Number(event.target.dataset.row);
        const column = Number(event.target.dataset.column);
        const delta = event.key === "Enter"
            ? [event.shiftKey ? -1 : 1, 0]
            : { ArrowUp: [-1, 0], ArrowDown: [1, 0], ArrowLeft: [0, -1], ArrowRight: [0, 1] }[event.key];
        if (!delta) return;
        const next = body.querySelector(`[data-row="${row + delta[0]}"][data-column="${column + delta[1]}"]`);
        if (next) {
            event.preventDefault();
            next.focus();
            next.select();
        }
    });

    applyButton.addEventListener("click", () => {
        const rows = Math.max(1, Math.min(10, Number.parseInt(rowsInput.value, 10) || 1));
        const variables = Math.max(1, Math.min(10, Number.parseInt(variablesInput.value, 10) || 1));
        const next = capture(rows, variables);
        if (next.rows === current.rows && next.variables === current.variables) return;
        undo.push(current);
        if (undo.length > 100) undo.shift();
        redo.length = 0;
        render(next);
    });

    loadExampleButton?.addEventListener("click", () => {
        const values = [
            ["2", "1", "-1", "8"],
            ["-3", "-1", "2", "-11"],
            ["-2", "1", "2", "-3"]
        ].flatMap((row, rowIndex) => row.map((value, columnIndex) => [`Values[${rowIndex}][${columnIndex}]`, value]));
        const previous = capture(current.rows, current.variables);
        undo.push(previous);
        if (undo.length > 100) undo.shift();
        redo.length = 0;
        render({ rows: 3, variables: 3, values });
    });

    document.querySelectorAll('.method-option input[type="radio"]').forEach(input => {
        input.addEventListener("change", updateMethodCards);
    });

    undoButton.addEventListener("click", () => {
        if (!undo.length) return;
        redo.push(capture(current.rows, current.variables));
        render(undo.pop());
    });

    redoButton.addEventListener("click", () => {
        if (!redo.length) return;
        undo.push(capture(current.rows, current.variables));
        render(redo.pop());
    });

    updateButtons();
    updateMethodCards();
    renderSystemPreview();
})();
