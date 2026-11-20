const API_BASE = "/api/v1/demographic-explorer";

let demographicChart = null;
let questionChart = null;

// Get all currently selected demographic filters
function getSelectedFilters() {
    return {
        country: document.getElementById("countryFilter").value,
        ageRange: document.getElementById("ageFilter").value,
        education: document.getElementById("educationFilter").value,
        gender: document.getElementById("genderFilter").value,
        hairColor: document.getElementById("hairColorFilter").value,
        communityType: document.getElementById("communityFilter").value,
        currentStudent: document.getElementById("studentFilter").value,
        userOS: document.getElementById("osFilter").value,
        gamer: document.getElementById("gamerFilter").value
    };
}

// Add selected filters to request parameters
function addFiltersToParams(params) {
    const filters = getSelectedFilters();

    for (const [key, value] of Object.entries(filters)) {
        if (value !== "") {
            params.append(key, value);
        }
    }
}

// Destroy an existing chart
function clearChart(chart) {
    if (chart) {
        chart.destroy();
    }

    return null;
}

// Create a bar chart
function displayChart(canvasId, existingChart, buckets, datasetLabel, axisTitle) {
    existingChart = clearChart(existingChart);

    const labels = buckets.map(bucket =>
        bucket.isSuppressed ? `${bucket.label} (Suppressed)` : bucket.label
    );

    const counts = buckets.map(bucket => bucket.count ?? 0);

    return new Chart(document.getElementById(canvasId), {
        type: "bar",
        data: {
            labels: labels,
            datasets: [{
                label: datasetLabel,
                data: counts
            }]
        },
        options: {
            responsive: true,
            scales: {
                y: {
                    beginAtZero: true,
                    title: {
                        display: true,
                        text: axisTitle
                    }
                }
            }
        }
    });
}

// Test the API and load the first chart
async function testApi() {
    const status = document.getElementById("demographicStatus");

    try {
        status.textContent = "Connecting to the server...";

        const response = await fetch(`${API_BASE}/ping`);

        if (!response.ok) {
            throw new Error(`Server returned status ${response.status}`);
        }

        const data = await response.json();

        status.textContent = `Connected successfully! API status: ${data.status}`;

        await loadDemographicChart();
    } catch (error) {
        status.textContent = `Could not connect to the API: ${error.message}`;
        demographicChart = clearChart(demographicChart);
        console.error("API error:", error);
    }
}

// Load demographic data from the backend
async function loadDemographicChart() {
    const status = document.getElementById("demographicStatus");
    const groupBy = document.getElementById("groupByFilter").value;

    try {
        status.textContent = "Loading demographic data...";

        const params = new URLSearchParams();
        params.append("groupBy", groupBy);
        addFiltersToParams(params);

        const response = await fetch(
            `${API_BASE}/demographics?${params.toString()}`
        );

        if (!response.ok) {
            throw new Error(`Server returned status ${response.status}`);
        }

        const data = await response.json();

        if (data.isPopulationSuppressed) {
            status.textContent =
                `Not enough users to display this chart. At least ${data.suppressionThreshold} users are required.`;

            demographicChart = clearChart(demographicChart);
            return;
        }

        if (!data.buckets || data.buckets.length === 0) {
            status.textContent = "No demographic data is available.";

            demographicChart = clearChart(demographicChart);
            return;
        }

        demographicChart = displayChart(
            "demographicChart",
            demographicChart,
            data.buckets,
            "Number of Users",
            "Number of Users"
        );

        status.textContent =
            `Showing ${data.totalMatchingUsers} matching users.`;

    } catch (error) {
        status.textContent = `Could not load demographic data: ${error.message}`;
        demographicChart = clearChart(demographicChart);
        console.error("Chart error:", error);
    }
}

// Load available countries from the backend
async function loadCountryOptions() {
    const countryFilter = document.getElementById("countryFilter");

    try {
        const response = await fetch(`${API_BASE}/demographics?groupBy=country`);

        if (!response.ok) {
            throw new Error(`Server returned status ${response.status}`);
        }

        const data = await response.json();

        if (data.isPopulationSuppressed || !data.buckets) {
            return;
        }

        for (const bucket of data.buckets) {
            const option = document.createElement("option");
            option.value = bucket.label;
            option.textContent = bucket.label;
            countryFilter.appendChild(option);
        }
    } catch (error) {
        console.error("Could not load countries:", error);
    }
}

// Load approved survey questions from the backend
async function loadApprovedQuestions() {
    const questionFilter = document.getElementById("questionFilter");

    try {
        const response = await fetch(`${API_BASE}/approved-questions`);

        if (!response.ok) {
            throw new Error(`Server returned status ${response.status}`);
        }

        const questions = await response.json();

        for (const question of questions) {
            const option = document.createElement("option");

            option.value = question.id;
            option.textContent = question.prompt;

            questionFilter.appendChild(option);
        }
    } catch (error) {
        console.error("Could not load approved questions:", error);
    }
}

// Load answers for the selected survey question
async function loadQuestionAnswers() {
    const status = document.getElementById("questionStatus");
    const questionId = document.getElementById("questionFilter").value;

    if (!questionId) {
        status.textContent = "Select a question to view its answers.";
        questionChart = clearChart(questionChart);
        return;
    }

    try {
        status.textContent = "Loading survey answers...";

        const params = new URLSearchParams();
        params.append("questionId", questionId);
        addFiltersToParams(params);

        const response = await fetch(
            `${API_BASE}/question-answers?${params.toString()}`
        );

        if (!response.ok) {
            throw new Error(`Server returned status ${response.status}`);
        }

        const data = await response.json();

        if (data.isPopulationSuppressed) {
            status.textContent =
                `Not enough users to display these answers. At least ${data.suppressionThreshold} users are required.`;

            questionChart = clearChart(questionChart);
            return;
        }

        if (!data.buckets || data.buckets.length === 0) {
            status.textContent = "No answers are available for this question.";

            questionChart = clearChart(questionChart);
            return;
        }

        questionChart = displayChart(
            "questionChart",
            questionChart,
            data.buckets,
            "Number of Responses",
            "Number of Responses"
        );

        status.textContent = `Showing answers for: ${data.title}`;

    } catch (error) {
        status.textContent = `Could not load survey answers: ${error.message}`;
        questionChart = clearChart(questionChart);
        console.error("Survey answers error:", error);
    }
}

// Run when the page loads
document.addEventListener("DOMContentLoaded", () => {
    testApi();
    loadCountryOptions();
    loadApprovedQuestions();

    document.getElementById("questionFilter").addEventListener("change", () => {
        loadQuestionAnswers();
    });

    document.getElementById("groupByFilter").addEventListener("change", () => {
        loadDemographicChart();
    });

    document.getElementById("applyFilters").addEventListener("click", () => {
        loadDemographicChart();
        loadQuestionAnswers();
    });
});