const list = document.getElementById("sortable-categories");

if (list) {
    function updateRanks() {
        const rows = list.querySelectorAll(".category-row");
        rows.forEach((row, index) => {
            row.querySelector(".rank-badge").textContent = `#${index + 1}`;
            row.querySelector(".move-up-btn").disabled = index === 0;
            row.querySelector(".move-down-btn").disabled = index === rows.length - 1;
        });
    }

    list.addEventListener("click", (e) => {
        const row = e.target.closest(".category-row");
        if (!row) return;

        if (e.target.closest(".move-up-btn") && row.previousElementSibling) {
            row.previousElementSibling.before(row);
            updateRanks();
        } else if (e.target.closest(".move-down-btn") && row.nextElementSibling) {
            row.nextElementSibling.after(row);
            updateRanks();
        }
    });

    updateRanks();
}