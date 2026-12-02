// Day 17 - the charts (Chart.js). The colors come from site.css, so a new design changes them too.
(() => {
    const el = document.getElementById("chartData");
    if (!el) return;
    const d = JSON.parse(el.textContent);
    const css = (name) => getComputedStyle(document.documentElement).getPropertyValue(name).trim();

    // The same numbers as a table: for screen readers, and if the chart library can't load
    function table(box, labels, sets) {
        const details = document.createElement("details");
        details.innerHTML = "<summary>Show as a table</summary><div class='table-responsive'><table class='table table-sm mb-0'><thead><tr><th></th>" +
            sets.map(s => `<th>${ehEscape(s.label)}</th>`).join("") + "</tr></thead><tbody>" +
            labels.map((l, i) => `<tr><td>${ehEscape(l)}</td>${sets.map(s => `<td>${s.data[i] ?? "-"}</td>`).join("")}</tr>`).join("") +
            "</tbody></table></div>";
        box.append(details);
        if (!window.Chart) details.open = true;
    }

    function bars(id, labels, sets, horizontal) {
        const box = document.getElementById(id);
        if (!labels.length) { box.innerHTML = "<p class='eh-muted mb-0'>No data yet.</p>"; return; }

        if (window.Chart) {
            const holder = document.createElement("div");
            holder.style.height = (horizontal ? Math.max(120, labels.length * 34 + 50) : 260) + "px";
            const canvas = document.createElement("canvas");
            canvas.setAttribute("role", "img");
            canvas.setAttribute("aria-label", sets.map(s => s.label + ": " + labels.map((l, i) => `${l} ${s.data[i] ?? "no data"}`).join(", ")).join(". "));
            holder.append(canvas);
            box.append(holder);

            const value = { beginAtZero: true, stacked: sets.length > 1, ticks: { precision: 0 }, grid: { color: css("--chart-grid") || css("--line") }, border: { display: false } };
            const name = { stacked: sets.length > 1, grid: { display: false } };
            new Chart(canvas, {
                type: "bar",
                data: {
                    labels,
                    datasets: sets.map((s, i) => ({
                        label: s.label, data: s.data, backgroundColor: css(i === 0 ? "--chart-1" : "--chart-2"),
                        borderRadius: 4, maxBarThickness: 22, borderColor: css("--card"), borderWidth: sets.length > 1 ? 1 : 0
                    }))
                },
                options: {
                    indexAxis: horizontal ? "y" : "x",
                    maintainAspectRatio: false,
                    animation: false,
                    interaction: { mode: "index", axis: horizontal ? "y" : "x", intersect: false },
                    scales: horizontal ? { x: value, y: name } : { x: name, y: value },
                    plugins: { legend: { display: sets.length > 1, position: "bottom" } } // one series: the title already names it
                }
            });
        }
        table(box, labels, sets);
    }

    if (window.Chart) {
        Chart.defaults.font.family = css("--font-body");
        Chart.defaults.color = css("--chart-text") || css("--ink");
    }

    const names = (list) => list.map(x => x.name);
    const reports = (list) => [{ label: "Reports", data: list.map(x => x.count) }];

    bars("chartCategory", names(d.byCategory), reports(d.byCategory), true);
    bars("chartPriority", names(d.byPriority), reports(d.byPriority), true);
    bars("chartZone", names(d.byZone), reports(d.byZone), true);
    bars("chartHour", names(d.byHour), reports(d.byHour), false);
    bars("chartMonth", d.monthly.map(m => m.month), [
        { label: "Resolved", data: d.monthly.map(m => m.resolved) },
        { label: "Not resolved", data: d.monthly.map(m => m.total - m.resolved) }
    ], false);

    const teams = d.teams.filter(t => t.avgResponseMinutes !== null);
    bars("chartTeam", teams.map(t => t.teamName), [{ label: "Minutes", data: teams.map(t => t.avgResponseMinutes) }], true);
})();
