// Day 19: the group chat of a report (visitor + control room + team).
// Reads and sends through the API with the login token; new messages arrive live over SignalR ("chat").
(() => {
    const boxes = [...document.querySelectorAll(".eh-chat[data-incident]")];
    if (boxes.length === 0 || typeof EH === "undefined") return;
    const T = window.ehT || (s => s);

    function time(d) { return new Date(d).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" }); }

    function add(box, m) {
        const list = box.querySelector(".eh-chat-list");
        if (list.querySelector(`[data-id="${m.messageId}"]`)) return; // already shown
        list.querySelector(".eh-chat-empty")?.remove();
        const li = document.createElement("li");
        const mine = String(m.userId) === box.dataset.me;
        li.className = "eh-msg eh-msg-" + (m.role || "Admin").toLowerCase() + (mine ? " eh-msg-mine" : "");
        li.dataset.id = m.messageId;
        li.innerHTML = `<small>${mine ? T("You") : ehEscape(m.from)} &middot; ${time(m.createdAt)}</small><span dir="auto">${ehEscape(m.text)}</span>`;
        list.append(li);
        list.scrollTop = list.scrollHeight;
        const count = box.closest(".eh-chat-fold")?.querySelector(".eh-chat-count");
        if (count) { count.hidden = false; count.textContent = list.querySelectorAll(".eh-msg").length; }
    }

    async function load(box) {
        if (box.dataset.loaded) return;
        box.dataset.loaded = "1";
        const list = box.querySelector(".eh-chat-list");
        try {
            const msgs = await EH.call("GET", `api/incidents/${box.dataset.incident}/messages`);
            list.innerHTML = "";
            if (msgs.length === 0) list.innerHTML = `<li class="eh-chat-empty">${T("No messages yet. Ask or tell the team anything here.")}</li>`;
            msgs.forEach(m => add(box, m));
        } catch (e) {
            list.innerHTML = `<li class="eh-chat-empty">${ehEscape(e.message)}</li>`;
            delete box.dataset.loaded;
        }
    }

    for (const box of boxes) {
        const fold = box.closest(".eh-chat-fold");
        if (fold) fold.addEventListener("toggle", () => fold.open && load(box));
        else load(box);

        const form = box.querySelector(".eh-chat-form");
        if (!form) continue;
        if (typeof EHVoice !== "undefined") EHVoice.wire(form.querySelector(".eh-chat-mic"), form.querySelector("input"), box.querySelector(".eh-chat-error"));
        form.addEventListener("submit", async e => {
            e.preventDefault();
            const input = form.querySelector("input");
            const err = box.querySelector(".eh-chat-error");
            const text = input.value.trim();
            if (!text) return;
            const btn = form.querySelector("button[type=submit]");
            btn.disabled = true;
            try {
                add(box, await EH.call("POST", `api/incidents/${box.dataset.incident}/messages`, { text }));
                input.value = "";
                err.hidden = true;
            } catch (ex) {
                err.textContent = ex.message;
                err.hidden = false;
            } finally { btn.disabled = false; input.focus(); }
        });
    }

    // A new message from someone else
    document.addEventListener("eh:chat", e => {
        const m = e.detail;
        for (const box of boxes.filter(b => b.dataset.incident === String(m.incidentId))) {
            if (box.dataset.loaded) add(box, m);
            else { // folded and not opened yet: show a dot on the "Chat" button
                const count = box.closest(".eh-chat-fold")?.querySelector(".eh-chat-count");
                if (count) { count.hidden = false; count.textContent = T("new"); }
            }
        }
    });
    // Back online: load again to catch what came while offline
    document.addEventListener("eh:reconnected", () => boxes.forEach(b => { if (b.dataset.loaded) { delete b.dataset.loaded; load(b); } }));
})();
