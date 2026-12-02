// Day 19: "Take a live photo" with the camera INSIDE the website (works on phones and on a laptop webcam).
// A live photo makes the report more trusted than a photo picked from the gallery (which could be old or made by AI).
// No extra library: the browser's own camera API (getUserMedia) and a <canvas>.
const EHCamera = (() => {
    function open(onPhoto) {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            alert("This browser can't open the camera here. Choose a photo from your device instead.");
            return;
        }

        const box = document.createElement("div");
        box.className = "eh-cam";
        box.setAttribute("role", "dialog");
        box.setAttribute("aria-modal", "true");
        box.setAttribute("aria-label", "Take a live photo");
        box.innerHTML =
            '<video playsinline autoplay muted></video>' +
            '<p class="eh-cam-msg">Point the camera at the problem</p>' +
            '<div class="eh-cam-bar">' +
            '<button type="button" class="eh-btn eh-btn-ghost eh-cam-cancel">Cancel</button>' +
            '<button type="button" class="eh-cam-shot" aria-label="Take the photo"><i class="ti ti-camera" aria-hidden="true"></i></button>' +
            '</div>';
        document.body.appendChild(box);
        const video = box.querySelector("video");
        const msg = box.querySelector(".eh-cam-msg");
        let stream = null;

        const close = () => {
            if (stream) stream.getTracks().forEach(t => t.stop());
            box.remove();
        };
        box.querySelector(".eh-cam-cancel").addEventListener("click", close);

        // The back camera on a phone, the webcam on a laptop
        navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: "environment" } }, audio: false })
            .then(s => { stream = s; video.srcObject = s; })
            .catch(() => { msg.textContent = "The camera is blocked or missing. Choose a photo from your device instead."; });

        box.querySelector(".eh-cam-shot").addEventListener("click", () => {
            if (!stream || !video.videoWidth) return;
            const canvas = document.createElement("canvas");
            canvas.width = video.videoWidth;
            canvas.height = video.videoHeight;
            canvas.getContext("2d").drawImage(video, 0, 0);
            canvas.toBlob(blob => {
                if (!blob) return;
                const file = new File([blob], "live-photo-" + Date.now() + ".jpg", { type: "image/jpeg" });
                close();
                onPhoto(file);
            }, "image/jpeg", 0.85);
        });
    }

    // Wires the two buttons to one file input. liveInput (hidden) says if the photo is live.
    function wire(fileInput, liveInput, cameraButton, galleryButton) {
        let fromCamera = false;
        fileInput.addEventListener("change", () => {
            liveInput.value = fromCamera ? "true" : "false";
            fromCamera = false;
        });
        cameraButton.addEventListener("click", () => open(file => {
            const dt = new DataTransfer();
            dt.items.add(file);
            fileInput.files = dt.files;
            fromCamera = true;
            fileInput.dispatchEvent(new Event("change", { bubbles: true }));
        }));
        galleryButton.addEventListener("click", () => fileInput.click());
    }

    return { open, wire };
})();
