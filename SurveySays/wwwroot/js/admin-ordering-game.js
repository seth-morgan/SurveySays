const filterInput = document.getElementById("questionFilterInput");
const select = document.getElementById("eligibleQuestionSelect");
const activateBtn = document.getElementById("activateQuestionBtn");
const previewBox = document.getElementById("questionPreviewBox");
const previewTitle = document.getElementById("previewQuestionTitle");
const previewList = document.getElementById("previewCategoryList");

if (filterInput && select) {
    const allOptions = Array.from(select.querySelectorAll("option[value]"));
    let emptyOption = null;

    function updatePreview() {
        const selected = select.options[select.selectedIndex];
        const valid = selected && selected.value && !selected.disabled;

        if (activateBtn) activateBtn.disabled = !valid;
        previewBox.classList.toggle("d-none", !valid);
        if (!valid) return;

        previewTitle.textContent = selected.textContent.trim();
        const topFive = JSON.parse(selected.dataset.preview || "[]");
        previewList.innerHTML = topFive
            .map(c => `<li class="list-group-item d-flex justify-content-between">${c.categoryName}<span class="badge bg-secondary">${c.responseCount}</span></li>`)
            .join("");
    }

    function applyFilter() {
        const query = filterInput.value.trim().toLowerCase();
        if (emptyOption) { emptyOption.remove(); emptyOption = null; }
        allOptions.forEach(opt => opt.remove());

        const matches = allOptions.filter(opt => opt.textContent.toLowerCase().includes(query));
        if (matches.length === 0) {
            emptyOption = document.createElement("option");
            emptyOption.disabled = true;
            emptyOption.selected = true;
            emptyOption.textContent = "No approved questions match your filter.";
            select.append(emptyOption);
        } else {
            matches.forEach(opt => select.append(opt));
            if (!matches.includes(select.options[select.selectedIndex])) matches[0].selected = true;
        }
        updatePreview();
    }

    filterInput.addEventListener("input", applyFilter);
    select.addEventListener("change", updatePreview);
    applyFilter();
}