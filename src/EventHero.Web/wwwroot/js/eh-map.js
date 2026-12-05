// Days 15-16: small map helpers for the pages (Leaflet + free OpenStreetMap tiles)
const EHMap = (() => {
    const TILES = "https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png";
    const OTHER = "#fffffe";
    const COLORS = {
        "Medical": "#613DC1", "Security": "#0d0d0d", "Cleaning": "#858ae3",
        "Lost Person": "#d7f204", "Fire or Smoke": "#ffffff"
    };
    const color = (category) => COLORS[category] || OTHER;
    // Only the 5 palette colors. "Other types" = white with a light-purple ring.

    function base(el, lat, lng, zoom, interactive = true) {
        const map = L.map(el, { zoomControl: interactive, dragging: interactive, scrollWheelZoom: false, tap: interactive })
            .setView([lat, lng], zoom);
        L.tileLayer(TILES, { maxZoom: 19, attribution: "&copy; OpenStreetMap" }).addTo(map);
        return map;
    }

    // A pass-style pin (a round dot with a white ring)
    function dot(lat, lng, c, big) {
        return L.circleMarker([lat, lng], { radius: big ? 11 : 8, color: c === OTHER ? "#858ae3" : "#0d0d0d", weight: big ? 4 : 3, fillColor: c, fillOpacity: 1 });
    }

    // One fixed spot (report details, a team's task)
    function spot(el, lat, lng, category) {
        const map = base(el, lat, lng, 17, true);
        dot(lat, lng, color(category), true).addTo(map);
        setTimeout(() => map.invalidateSize(), 50);
        return map;
    }

    // The visitor taps the map: fills the hidden lat/lng inputs and the place details (Nominatim)
    function picker(el, opts) {
        const map = base(el, opts.lat ?? 25.2854, opts.lng ?? 51.531, opts.zoom ?? 16, true);
        let marker = null, area = null;

        function setArea(ev) {
            if (area) area.remove();
            if (!ev) return;
            map.setView([ev.lat, ev.lng], 16);
            area = L.circle([ev.lat, ev.lng], { radius: ev.radius, color: "#613DC1", weight: 2, fillOpacity: 0.04, dashArray: "6 6" }).addTo(map);
        }

        async function address(lat, lng) {
            if (!opts.details) return;
            try {
                const r = await fetch(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${lat}&lon=${lng}&zoom=18`,
                    { headers: { "Accept-Language": "en" } });
                if (!r.ok) return;
                const d = await r.json();
                if (d.display_name && !opts.details.dataset.touched) opts.details.value = d.display_name.slice(0, 200);
            } catch { /* the visitor can type it */ }
        }

        function pick(lat, lng) {
            lat = +lat.toFixed(6); lng = +lng.toFixed(6);
            opts.latInput.value = lat;
            opts.lngInput.value = lng;
            if (marker) marker.setLatLng([lat, lng]);
            else marker = L.marker([lat, lng], { draggable: true }).addTo(map)
                .on("dragend", e => { const p = e.target.getLatLng(); pick(p.lat, p.lng); });
            if (opts.onPick) opts.onPick(lat, lng, map);
            address(lat, lng);
        }

        map.on("click", e => pick(e.latlng.lat, e.latlng.lng));
        if (opts.details) opts.details.addEventListener("input", () => { opts.details.dataset.touched = "1"; });

        // "Use my location" (the phone's GPS)
        if (opts.gpsButton) opts.gpsButton.addEventListener("click", () => {
            if (!navigator.geolocation) return;
            opts.gpsButton.disabled = true;
            navigator.geolocation.getCurrentPosition(
                p => { opts.gpsButton.disabled = false; map.setView([p.coords.latitude, p.coords.longitude], 18); pick(p.coords.latitude, p.coords.longitude); },
                () => { opts.gpsButton.disabled = false; alert("Your location is not available. Tap the map instead."); },
                { enableHighAccuracy: true, timeout: 10000 });
        });

        // Coming back to the form after an error: show the spot again
        if (opts.latInput.value && opts.lngInput.value) pick(parseFloat(opts.latInput.value), parseFloat(opts.lngInput.value));

        // Another event was chosen: the old spot is not valid there
        function clear() {
            if (marker) { marker.remove(); marker = null; }
            opts.latInput.value = opts.lngInput.value = "";
            if (opts.details && !opts.details.dataset.touched) opts.details.value = "";
        }

        setTimeout(() => map.invalidateSize(), 50);
        return { map, setArea, pick, clear };
    }

    // The control room map: all pins of the event + the heat layer
    async function board(el, eventId, onPin) {
        const data = await EH.get("api/reports/map?eventId=" + eventId);
        const map = base(el, data.centerLatitude, data.centerLongitude, 16, true);
        L.circle([data.centerLatitude, data.centerLongitude], { radius: data.radiusMeters, color: "#613DC1", weight: 2, fill: false, dashArray: "6 6" }).addTo(map);

        // Open reports glow with a short label; they go back to a normal dot once solved.
        const pins = L.layerGroup().addTo(map);
        const draw = list => {
            pins.clearLayers();
            list.filter(p => !ehIsDone(p.status)).forEach(p => ehGlowPin(p, () => onPin && onPin(p.incidentId)).addTo(pins));
        };
        draw(data.pins);
        ehFocusSos(map, data.pins); // on opening the page: zoom into an open SOS
        // A new report or a status change = redraw by itself (no page reload)
        let wait = null;
        document.addEventListener("eh:notification", () => {
            clearTimeout(wait);
            wait = setTimeout(async () => { try { draw((await EH.get("api/reports/map?eventId=" + eventId)).pins); } catch { } }, 600);
        });

        try {
            const heat = await EH.get(`api/reports/heatmap?eventId=${eventId}&minutes=30`);
            if (heat.points.length && L.heatLayer)
                L.heatLayer(heat.points.map(h => [h.latitude, h.longitude, h.weight]),
                    { radius: 35, blur: 25, minOpacity: 0.35, gradient: { 0.25: "#cfd1f7", 0.5: "#a48be8", 0.75: "#7046d6", 1.0: "#2a1660" } }).addTo(map);
        } catch { /* the pins are enough */ }

        setTimeout(() => map.invalidateSize(), 50);
        return map;
    }

    return { spot, picker, board, color };
})();

// Fill a zone <select> with the zones of an event
async function ehLoadZones(eventId, select, keep) {
    const first = select.options[0];
    select.innerHTML = "";
    select.append(first);
    if (!eventId) return;
    try {
        const zones = await EH.get(`api/events/${eventId}/zones`);
        zones.filter(z => z.isActive).forEach(z => {
            const o = new Option(z.zoneName, z.zoneId);
            if (String(z.zoneId) === String(keep)) o.selected = true;
            select.append(o);
        });
    } catch { /* zone is optional */ }
}

// Show the chosen photo before sending
function ehPhotoPreview(input, img, label) {
    input.addEventListener("change", () => {
        const f = input.files && input.files[0];
        if (!f) return;
        img.src = URL.createObjectURL(f);
        img.style.display = "block";
        label.textContent = f.name + " (" + Math.round(f.size / 1024) + " KB)";
    });
}

// Reports that are finished stop glowing
function ehIsDone(status) { return ["Resolved", "Closed", "Rejected"].includes(status); }

// An open report: a glowing ring around the spot + a short label, so the admin sees it before reading.
// Critical/SOS = lime glow, others = purple glow. Click = the full details.
function ehGlowPin(p, onClick) {
    const hot = p.priority === "Critical" || p.priority === "High";
    const icon = L.divIcon({
        className: "",
        html: `<span class="eh-glow ${p.priority === "Critical" ? "eh-glow-critical" : hot ? "eh-glow-high" : ""}" style="--pin:${EHMap.color(p.categoryName)}"><i></i></span>`,
        iconSize: [44, 44], iconAnchor: [22, 22]
    });
    const short = (p.title || "").length > 26 ? p.title.slice(0, 25) + "..." : (p.title || "");
    return L.marker([p.latitude, p.longitude], { icon, riseOnHover: true, zIndexOffset: hot ? 1000 : 0 })
        .bindTooltip(`<b>${ehEscape(p.categoryName)}</b> &middot; ${ehEscape(short)}`, { permanent: true, direction: "top", offset: [0, -18], className: "eh-glow-label" + (p.priority === "Critical" ? " critical" : "") })
        .bindPopup(`<strong>${ehEscape(p.title)}</strong><br><span style="font-family:var(--font-code)">${ehEscape(p.referenceNumber)}</span><br>${ehEscape(p.categoryName)} &middot; <b>${ehEscape(p.priority)}</b> &middot; ${ehEscape(p.status)}` + (p.zoneName ? `<br>Zone: ${ehEscape(p.zoneName)}` : ""))
        .on("click", () => onClick && onClick());
}

// When the admin opens the page and an SOS is still open, the map flies to it and opens its details
function ehFocusSos(map, pins) {
    const sos = pins.filter(p => !ehIsDone(p.status) && /^SOS/i.test(p.title || ""))
        .sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt))[0];
    if (!sos) return false;
    setTimeout(() => {
        map.flyTo([sos.latitude, sos.longitude], 19, { duration: 1.6 });
        map.once("moveend", () => L.popup({ className: "eh-sos-popup" }).setLatLng([sos.latitude, sos.longitude])
            .setContent(`<strong>SOS: urgent help needed here</strong><br>${ehEscape(sos.referenceNumber)}`).openOn(map));
    }, 700);
    return true;
}
