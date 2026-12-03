// A small helper to call the EventHero API from the browser (for the live parts: map, pop-ups).
// Day 15: after the real login, the page gives the token in <body data-token>.
// (The old small login box still works: then the token is kept in sessionStorage.)
const EH = (() => {
    const base = document.body.dataset.api || "https://localhost:7067/";
    const pageToken = document.body.dataset.token || null;
    const KEY = "eh.token";

    function token() {
        if (pageToken) return pageToken;
        try { return sessionStorage.getItem(KEY); } catch { return null; }
    }

    function saveToken(t) {
        try { t ? sessionStorage.setItem(KEY, t) : sessionStorage.removeItem(KEY); } catch { /* private mode */ }
    }

    async function call(method, path, body) {
        const headers = { "Accept": "application/json" };
        if (body !== undefined) headers["Content-Type"] = "application/json";
        const t = token();
        if (t) headers["Authorization"] = "Bearer " + t;

        const res = await fetch(base + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
        let data = null;
        try { data = await res.json(); } catch { /* empty answer */ }

        if (res.status === 401) {
            saveToken(null); // the token expired: ask to log in again
            if (pageToken) showLoginEnded();
        }
        if (res.status === 403 && !(data && data.error)) data = { error: "You are not allowed to do this." };
        if (!res.ok) {
            const msg = (data && (data.error || (data.errors && [].concat(data.errors).join(" ")) || data.title)) || ("Error " + res.status);
            const err = new Error(msg);
            err.status = res.status;
            err.fields = data && data.fields;
            throw err;
        }
        return data;
    }

    // Day 17: say it, but don't leave the page (the visitor may be in the middle of a form)
    function showLoginEnded() {
        if (document.getElementById("eh-login-ended")) return;
        const box = document.createElement("div");
        box.id = "eh-login-ended";
        box.className = "eh-alert eh-alert-bad";
        box.setAttribute("role", "alert");
        box.innerHTML = 'Live updates stopped. <a href="/">Open your start page again</a>';
        (document.querySelector("main") || document.body).prepend(box);
    }

    async function login(email, password) {
        const data = await call("POST", "api/auth/login", { email, password });
        saveToken(data.accessToken);
        return data;
    }

    return {
        base,
        token,
        call, // Day 19: the chat, the team tracking and the visitor map call it directly
        get: (p) => call("GET", p),
        post: (p, b) => call("POST", p, b),
        patch: (p, b) => call("PATCH", p, b),
        login,
        logout: () => saveToken(null),
        isLoggedIn: () => !!token()
    };
})();

// Escape text before putting it into HTML (report titles come from visitors)
function ehEscape(s) {
    return String(s ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

// The small login box used by both map pages
function ehLoginBox(boxId, onDone) {
    const box = document.getElementById(boxId);

    // Day 15: already logged in on the website -> no small login box, just start
    if (document.body.dataset.token) {
        box.hidden = true;
        setTimeout(() => onDone(null), 0);
        return;
    }

    const form = box.querySelector("form");
    const msg = box.querySelector(".eh-login-msg");

    function show(loggedIn) {
        box.querySelector(".eh-login-form").hidden = loggedIn;
        box.querySelector(".eh-login-done").hidden = !loggedIn;
    }

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        msg.textContent = "";
        try {
            const who = await EH.login(form.email.value.trim(), form.password.value);
            form.password.value = "";
            show(true);
            box.querySelector(".eh-login-name").textContent = who.fullName + " (" + who.roles.join(", ") + ")";
            if (window.EHNotify) EHNotify.start(); // Day 13: open the live pop-up line
            onDone(who);
        } catch (err) {
            msg.textContent = err.message;
        }
    });

    box.querySelector(".eh-logout").addEventListener("click", () => {
        EH.logout();
        if (window.EHNotify) EHNotify.stop();
        show(false);
    });

    show(false);
}
