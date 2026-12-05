// Day 12 - Admin map: every report as a colored pin + the crowd heatmap
(() => {
    // Pin color = category
    const COLORS = {
        "Medical": "#613DC1",      // purple
        "Security": "#0d0d0d",     // black
        "Cleaning": "#858ae3",     // light purple
        "Lost Person": "#d7f204",  // lime
        "Fire or Smoke": "#ffffff" // white
    };
    const OTHER = "#fffffe";   // white with a light-purple ring

    const $ = (id) => document.getElementById(id);

    // The map with free OpenStreetMap tiles. It starts on Doha until the event loads.
    const map = L.map("map").setView([25.2854, 51.531], 15);
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; OpenStreetMap contributors"
    }).addTo(map);

    const pinLayer = L.layerGroup().addTo(map);
    const zoneLayer = L.layerGroup().addTo(map);
    let areaCircle = null;
    let heatLayer = null;
    let centeredOn = null;

    // ---------- Part 1: pins ----------
    async function loadPins(eventId) {
        const qs = new URLSearchParams({ eventId });
        if ($("priority").value) qs.set("priority", $("priority").value);
        if ($("status").value) qs.set("status", $("status").value);

        const data = await EH.get("api/reports/map?" + qs);

        // Center on the event once, and draw its area
        let firstLoad = false;
        if (centeredOn !== data.eventId) {
            map.setView([data.centerLatitude, data.centerLongitude], 16);
            centeredOn = data.eventId; firstLoad = true;
        }
        if (areaCircle) areaCircle.remove();
        areaCircle = L.circle([data.centerLatitude, data.centerLongitude], {
            radius: data.radiusMeters, color: "#613DC1", weight: 1, fill: false, dashArray: "4 4"
        }).addTo(map);

        zoneLayer.clearLayers();
        data.zones.forEach(z => {
            L.circleMarker([z.latitude, z.longitude], { radius: 4, color: "#0d0d0d", weight: 1, fillOpacity: 0.6 })
                .bindTooltip(ehEscape(z.zoneName), { direction: "top" })
                .addTo(zoneLayer);
        });

        pinLayer.clearLayers();
        data.pins.forEach(p => {
            // Open = glowing spot with a short label; solved = a normal small dot
            if (!ehIsDone(p.status)) { ehGlowPin(p).addTo(pinLayer); return; }
            const color = COLORS[p.categoryName] || OTHER;
            L.circleMarker([p.latitude, p.longitude], {
                radius: 7, color: color === OTHER ? "#858ae3" : "#0d0d0d", weight: 2, fillColor: color, fillOpacity: 0.6
            })
            .bindPopup(
                `<strong>${ehEscape(p.title)}</strong><br>` +
                `<span class="text-muted">${ehEscape(p.referenceNumber)}</span><br>` +
                `${ehEscape(p.categoryName)} &middot; <b>${ehEscape(p.priority)}</b> &middot; ${ehEscape(p.status)}<br>` +
                `<small>${new Date(p.createdAt).toLocaleString()}</small>`)
            .addTo(pinLayer);
        });

        if (firstLoad) ehFocusSos(map, data.pins); // only when the page opens, not on live refresh
        $("summary").textContent = data.pins.length + " report(s) on the map";
    }

    // ---------- Part 2: heatmap ----------
    async function loadHeat(eventId) {
        if (heatLayer) { heatLayer.remove(); heatLayer = null; }
        if (!$("heatOn").checked) return;

        const data = await EH.get(`api/reports/heatmap?eventId=${eventId}&minutes=${$("minutes").value || 30}`);
        heatLayer = L.heatLayer(
            data.points.map(p => [p.latitude, p.longitude, p.weight]),
            { radius: 35, blur: 25, maxZoom: 18, minOpacity: 0.35,
              gradient: { 0.25: "#cfd1f7", 0.5: "#a48be8", 0.75: "#7046d6", 1.0: "#2a1660" } }
        ).addTo(map);
    }

    async function reload() {
        $("mapError").textContent = "";
        if (!EH.isLoggedIn()) { $("mapError").textContent = "Please log in as Admin first."; return; }
        const eventId = parseInt($("eventId").value, 10);
        if (!eventId) { $("mapError").textContent = "Enter an event number."; return; }
        try {
            await loadPins(eventId);
            await loadHeat(eventId);
        } catch (err) {
            $("mapError").textContent = err.message;
        }
    }

    ["priority", "status", "heatOn"].forEach(id => $(id).addEventListener("change", reload));
    $("reload").addEventListener("click", reload);

    ehLoginBox("adminLogin", reload);

    // A new report or a status change = refresh at once
    let wait = null;
    document.addEventListener("eh:notification", () => { clearTimeout(wait); wait = setTimeout(() => { if (EH.isLoggedIn()) reload(); }, 600); });

    // Refresh by itself every 60 seconds, so the control room sees new reports
    setInterval(() => { if (EH.isLoggedIn()) reload(); }, 60000);
})();
