// Speak instead of typing: the browser's own speech-to-text (Chrome and Edge). No extra library.
// EHVoice.wire(button, field, stateElement) - used by the report form and by every chat box.
const EHVoice = (() => {
    const Speech = window.SpeechRecognition || window.webkitSpeechRecognition;

    function wire(btn, field, state) {
        if (!btn || !field) return;
        btn.hidden = false;
        if (state) state.hidden = false;
        const say = t => { if (state) state.textContent = t; else btn.title = t; };

        if (!Speech) {
            // The button stays visible, so the feature is never "missing"; it explains why it can't work here
            btn.addEventListener("click", () => say("Voice typing works in Chrome or Edge. Please open the site there."));
            return;
        }

        const rec = new Speech();
        rec.lang = document.documentElement.lang === "ar" ? "ar-SA" : "en-US";
        rec.interimResults = true;
        rec.continuous = true;
        let before = "", listening = false;

        rec.onresult = e => {
            let text = "";
            for (let i = 0; i < e.results.length; i++) text += e.results[i][0].transcript;
            field.value = (before ? before + " " : "") + text.trim();
            field.dispatchEvent(new Event("input", { bubbles: true }));
        };
        rec.onend = () => {
            listening = false;
            btn.classList.remove("on"); btn.setAttribute("aria-pressed", "false");
            say("Done. You can fix the text, or tap the microphone again.");
        };
        rec.onerror = e => {
            say(e.error === "not-allowed"
                ? "Allow the microphone in the browser, then try again."
                : "Could not hear you. Check the internet and try again.");
        };
        btn.addEventListener("click", () => {
            if (listening) { rec.stop(); return; }
            before = field.value.trim();
            try { rec.start(); } catch { return; }
            listening = true;
            btn.classList.add("on"); btn.setAttribute("aria-pressed", "true");
            say("Listening... speak now. Tap again to stop.");
        });
    }

    return { wire };
})();
