// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Day 19: a form came back with problems: jump to the list at the top, so it never looks like nothing happened
(() => {
    const fix = document.getElementById("fixList");
    if (fix) { fix.scrollIntoView({ behavior: "smooth", block: "start" }); fix.focus({ preventScroll: true }); }
})();

// Day 19: parts marked data-live-incident="N" refresh by themselves when a pop-up about report N arrives
// (the page is fetched again and only those parts are swapped, so nothing jumps and nothing is typed away)
(() => {
    const live = () => [...document.querySelectorAll("[data-live-incident][id]")];
    if (live().length === 0) return;
    let soon = null;
    document.addEventListener("eh:notification", e => {
        const id = String(e.detail && e.detail.incidentId);
        if (!live().some(el => el.dataset.liveIncident === id)) return;
        clearTimeout(soon);
        soon = setTimeout(async () => {
            try {
                const html = await (await fetch(location.pathname + location.search, { credentials: "same-origin" })).text();
                const doc = new DOMParser().parseFromString(html, "text/html");
                for (const el of live()) {
                    const fresh = doc.getElementById(el.id);
                    if (fresh) { el.replaceWith(fresh); fresh.classList.add("eh-just-updated"); }
                }
            } catch { /* offline: the next pop-up tries again */ }
        }, 800);
    });
})();
