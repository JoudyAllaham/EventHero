// Day 12 - Visitor: choose the exact spot on the map, then send the report
(() => {
    const $ = (id) => document.getElementById(id);
    const NOMINATIM = "https://nominatim.openstreetmap.org/";

    const map = L.map("map").setView([25.2854, 51.531], 15);
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; OpenStreetMap contributors"
    }).addTo(map);

    let events = [];
    let marker = null;
    let areaCircle = null;
    let picked = null; // { lat, lng }

    // ---------- the event area ----------
    function showEvent() {
        const ev = events.find(e => e.eventId == $("eventId").value);
        if (!ev) return;
        map.setView([ev.centerLatitude, ev.centerLongitude], 16);
        if (areaCircle) areaCircle.remove();
        areaCircle = L.circle([ev.centerLatitude, ev.centerLongitude], {
            radius: ev.radiusMeters, color: "#613DC1", weight: 1, fillOpacity: 0.05
        }).addTo(map);
    }

    // ---------- pick a spot ----------
    function pick(lat, lng) {
        picked = { lat: +lat.toFixed(6), lng: +lng.toFixed(6) };
        if (marker) marker.setLatLng([lat, lng]);
        else marker = L.marker([lat, lng], { draggable: true }).addTo(map)
            .on("dragend", e => { const p = e.target.getLatLng(); pick(p.lat, p.lng); });

        $("spot").textContent = `Chosen spot: ${picked.lat}, ${picked.lng}`;
        $("send").disabled = false;
        reverseGeocode(picked.lat, picked.lng);
    }

    map.on("click", e => pick(e.latlng.lat, e.latlng.lng));

    // Nominatim: coordinates -> address (only once per click, as its free rules ask)
    async function reverseGeocode(lat, lng) {
        try {
            const res = await fetch(`${NOMINATIM}reverse?format=jsonv2&lat=${lat}&lon=${lng}&zoom=18`, {
                headers: { "Accept-Language": "en" }
            });
            if (!res.ok) return;
            const data = await res.json();
            if (data.display_name) $("locationDetails").value = data.display_name.slice(0, 200);
        } catch { /* no address: the visitor can type it */ }
    }

    // Nominatim: address -> coordinates (search box)
    async function search() {
        const q = $("search").value.trim();
        if (!q) return;
        const ev = events.find(e => e.eventId == $("eventId").value);
        const qs = new URLSearchParams({ format: "jsonv2", q, limit: "1" });
        if (ev) {
            // Look near the venue first (about 2 km around it)
            const d = 0.02;
            qs.set("viewbox", [ev.centerLongitude - d, ev.centerLatitude + d, ev.centerLongitude + d, ev.centerLatitude - d].join(","));
        }
        try {
            const res = await fetch(`${NOMINATIM}search?${qs}`, { headers: { "Accept-Language": "en" } });
            const list = res.ok ? await res.json() : [];
            if (!list.length) { $("spot").textContent = "Place not found. Click the map instead."; return; }
            map.setView([+list[0].lat, +list[0].lon], 18);
            pick(+list[0].lat, +list[0].lon);
        } catch {
            $("spot").textContent = "Search is not available now. Click the map instead.";
        }
    }

    $("searchBtn").addEventListener("click", search);
    $("search").addEventListener("keydown", e => { if (e.key === "Enter") { e.preventDefault(); search(); } });

    // ---------- send ----------
    $("reportForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const msg = $("formMsg");
        msg.className = "small mt-2";
        if (!EH.isLoggedIn()) { msg.textContent = "Please log in as a visitor first."; msg.classList.add("text-danger"); return; }
        if (!picked) { msg.textContent = "Click the map to choose the spot."; msg.classList.add("text-danger"); return; }

        $("send").disabled = true;
        try {
            const r = await EH.post("api/incidents", {
                eventId: +$("eventId").value,
                categoryId: +$("categoryId").value,
                title: $("title").value.trim(),
                description: $("description").value.trim(),
                latitude: picked.lat,
                longitude: picked.lng,
                locationDetails: $("locationDetails").value.trim() || null
            });
            msg.textContent = `Sent! Your reference number is ${r.referenceNumber}.`;
            msg.classList.add("text-success");
            $("title").value = $("description").value = "";
        } catch (err) {
            const fields = err.fields ? " " + Object.values(err.fields).flat().join(" ") : "";
            msg.textContent = err.message + fields;
            msg.classList.add("text-danger");
        } finally {
            $("send").disabled = false;
        }
    });

    // ---------- start ----------
    async function loadLists() {
        try {
            events = (await EH.get("api/events")).filter(e => e.isActive);
            $("eventId").innerHTML = events.map(e => `<option value="${e.eventId}">${ehEscape(e.eventName)}</option>`).join("");
            const cats = (await EH.get("api/categories")).filter(c => c.isActive);
            $("categoryId").innerHTML = cats.map(c => `<option value="${c.categoryId}">${ehEscape(c.categoryName)}</option>`).join("");
            showEvent();
        } catch (err) {
            $("formMsg").textContent = err.message;
        }
    }

    $("eventId").addEventListener("change", showEvent);
    ehLoginBox("visitorLogin", loadLists);
})();
