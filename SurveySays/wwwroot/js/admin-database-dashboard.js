document.addEventListener("DOMContentLoaded", () => {
    const table = document.querySelector("#usersTable");

    if (!table) {
        return;
    }

    const tbody = table.querySelector("tbody");
    const headers = table.querySelectorAll("thead th.sortable");

    headers.forEach((header, columnIndex) => {
        header.dataset.sortDirection = "1";

        header.addEventListener("click", () => {
            const direction = Number(header.dataset.sortDirection);

            const rows = Array.from(tbody.querySelectorAll("tr"));

            rows.sort((rowA, rowB) => {
                const valueA = rowA.cells[columnIndex].textContent.trim().toLowerCase();
                const valueB = rowB.cells[columnIndex].textContent.trim().toLowerCase();

                return valueA.localeCompare(valueB) * direction;
            });

            rows.forEach(row => {
                tbody.append(row);
            });

            header.dataset.sortDirection = String(direction * -1);
        });
    });
});