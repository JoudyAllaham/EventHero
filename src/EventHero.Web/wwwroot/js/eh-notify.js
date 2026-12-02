// Day 13 - live pop-ups with SignalR + the notification bell.
// After login, the page opens ONE live connection to the API hub and waits.
// When the server sends "notification":
//   - a pop-up (toast) shows in the corner (max 3 at once, the rest go to "+N more")
//   - Critical pop-ups stay until someone closes them (a lost child can't be missed)
//   - the bell number goes up; the bell lists every unread notification
const EHNotify = (() => {
    const MAX_TOASTS = 3;
    const $ = (id) => document.getElementById(id);
    let connection = null;
    let hiddenCount = 0; // pop-ups that did not fit on the screen

    const isCritical = (n) => /\(Critical\)/.test(n.title || "");

    // ---------- pop-ups ----------
    function toast(n) {
        const box = $("eh-toasts");
        if (!box) return;

        // Too many on the screen: remove the oldest one that is not critical
        const shown = box.querySelectorAll(".eh-toast");
        if (shown.length >= MAX_TOASTS) {
            const oldNormal = [...shown].reverse().find(t => !t.classList.contains("eh-critical"));
            if (oldNormal) oldNormal.remove();
            else { hiddenCount++; showMore(); return; } // all 3 are critical: keep them, count this one
        }

        const el = document.createElement("div");
        el.className = "toast show eh-toast eh-toast-" + (n.type || "info") + (isCritical(n) ? " eh-critical" : "");
        el.setAttribute("role", "alert");
        el.innerHTML =
            `<div class="toast-header">
                <strong class="me-auto">${isCritical(n) ? "<i class=\"ti ti-alert-triangle\" aria-hidden=\"true\"></i> " : ""}${ehEscape(n.title)}</strong>
                <small>${new Date(n.createdAt).toLocaleTimeString()}</small>
                <button type="button" class="btn-close ms-2" aria-label="Close"></button>
             </div>
             <div class="toast-body">${ehEscape(n.message)}
                <div class="mt-2"><button type="button" class="btn btn-sm btn-outline-secondary eh-read">Mark as read</button></div>
             </div>`;

        el.querySelector(".btn-close").addEventListener("click", () => el.remove());
        el.querySelector(".eh-read").addEventListener("click", async () => {
            await markRead(n.notificationId);
            el.remove();
        });

        // Day 14: the lost child's photo. The photo address needs the token, so we download it and show it.
        if (n.imageUrl) showPhoto(el.querySelector(".toast-body"), n.imageUrl);

        box.prepend(el);

        // Normal pop-ups go away after 15 seconds; Critical ones stay until closed.
        // Either way, the notification stays in the bell until it is read.
        if (!isCritical(n)) setTimeout(() => el.remove(), 15000);
    }

    async function showPhoto(container, url) {
        try {
            const res = await fetch(EH.base + url, { headers: { "Authorization": "Bearer " + EH.token() } });
            if (!res.ok) return;
            const img = document.createElement("img");
            img.src = URL.createObjectURL(await res.blob());
            img.alt = "Photo";
            img.className = "eh-toast-photo";
            container.prepend(img);
        } catch { /* no photo: the text is still there */ }
    }

    // "+N more" button: opens the bell
    function showMore() {
        const box = $("eh-toasts");
        let more = $("eh-more");
        if (!more) {
            more = document.createElement("button");
            more.id = "eh-more";
            more.type = "button";
            more.className = "btn btn-dark btn-sm eh-more";
            more.addEventListener("click", () => { hiddenCount = 0; more.remove(); openPanel(true); });
            box.append(more);
        }
        more.textContent = `+${hiddenCount} more - open the bell`;
    }

    // ---------- the bell ----------
    async function refreshBell() {
        if (!EH.isLoggedIn() || !$("eh-bell-count")) return;
        try {
            const list = await EH.get("api/notifications?unreadOnly=true");
            const count = $("eh-bell-count");
            count.textContent = list.length > 99 ? "99+" : list.length;
            count.hidden = list.length === 0;

            $("eh-bell-list").innerHTML = list.length === 0
                ? `<div class="list-group-item small text-muted">No unread notifications.</div>`
                : list.map(n => `
                    <button type="button" class="list-group-item list-group-item-action small eh-bell-item${isCritical(n) ? " eh-critical" : ""}" data-id="${n.notificationId}">
                        <div class="d-flex justify-content-between">
                            <strong>${ehEscape(n.title)}</strong>
                            <span class="text-muted ms-2">${new Date(n.createdAt).toLocaleTimeString()}</span>
                        </div>
                        <div>${ehEscape(n.message)}</div>
                    </button>`).join("");
        } catch { /* the bell is not important enough to show an error */ }
    }

    async function markRead(id) {
        try { await EH.patch(`api/notifications/${id}/read`); } catch { /* ignore */ }
        refreshBell();
    }

    function openPanel(open) {
        const panel = $("eh-bell-panel");
        if (!panel) return;
        panel.hidden = !open;
        if (open) refreshBell();
    }

    function wireBell() {
        if (!$("eh-bell")) return; // an old page without the bell: pop-ups still work
        $("eh-bell").addEventListener("click", () => openPanel($("eh-bell-panel").hidden));
        $("eh-read-all").addEventListener("click", async () => {
            try { await EH.patch("api/notifications/read-all"); } catch { /* ignore */ }
            document.querySelectorAll(".eh-toast").forEach(t => t.remove());
            refreshBell();
        });
        // Click one notification in the list = mark it as read
        $("eh-bell-list").addEventListener("click", (e) => {
            const item = e.target.closest(".eh-bell-item");
            if (item) markRead(item.dataset.id);
        });
        // Click outside = close the list
        document.addEventListener("click", (e) => {
            if (!e.target.closest("#eh-bell-wrap")) $("eh-bell-panel").hidden = true;
        });
    }

    // ---------- the live line ----------
    async function start() {
        if (!window.signalR || !EH.isLoggedIn()) return;
        await stop();

        if ($("eh-bell-wrap")) $("eh-bell-wrap").hidden = false;
        refreshBell();

        connection = new signalR.HubConnectionBuilder()
            .withUrl(EH.base + "hubs/notifications", { accessTokenFactory: () => EH.token() })
            .withAutomaticReconnect() // the Wi-Fi at a crowded event is weak: reconnect by itself
            .build();

        connection.on("notification", (n) => {
            toast(n);
            refreshBell();
            // Day 16: pages can react (the control room shows "new activity")
            document.dispatchEvent(new CustomEvent("eh:notification", { detail: n }));
        });
        // Day 19: a chat message: the open chat box shows it (no pop-up)
        connection.on("chat", (m) => document.dispatchEvent(new CustomEvent("eh:chat", { detail: m })));
        connection.onreconnected(() => { refreshBell(); document.dispatchEvent(new CustomEvent("eh:reconnected")); }); // catch up on what came while offline

        try {
            await connection.start();
        } catch (err) {
            console.warn("Live notifications are off:", err);
        }
    }

    async function stop() {
        if (connection) {
            try { await connection.stop(); } catch { /* ignore */ }
            connection = null;
        }
        const wrap = $("eh-bell-wrap");
        if (wrap) wrap.hidden = true;
    }

    document.addEventListener("DOMContentLoaded", () => { wireBell(); start(); });

    return { start, stop };
})();
