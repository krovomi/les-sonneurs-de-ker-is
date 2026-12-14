// La lecture des signes : la carte révélée montre, à côté de son signe, un petit code imprimé dans la même encre.
// On filme la carte, on lit le code, on rend son texte au jeu. Rien ne quitte l'appareil.
import jsQR from "jsqr";

let flux = null;
let enCours = false;

async function detecteurNatif() {
  if (!("BarcodeDetector" in window)) return null;
  try {
    const formats = await window.BarcodeDetector.getSupportedFormats();
    return formats.includes("qr_code") ? new window.BarcodeDetector({ formats: ["qr_code"] }) : null;
  } catch { return null; }
}

function arreter() {
  enCours = false;
  if (flux) { flux.getTracks().forEach(t => t.stop()); flux = null; }
}

async function lire(video, dotnet) {
  arreter();
  if (!navigator.mediaDevices?.getUserMedia) { await dotnet.invokeMethodAsync("Impossible", "Cet appareil ne prête pas son appareil photo à l'appli."); return; }
  try {
    flux = await navigator.mediaDevices.getUserMedia({ video: { facingMode: { ideal: "environment" } }, audio: false });
  } catch (e) {
    await dotnet.invokeMethodAsync("Impossible", e?.name === "NotAllowedError"
      ? "L'appareil photo a été refusé. Vous pouvez toucher le signe à la main."
      : "Aucun appareil photo n'a répondu. Vous pouvez toucher le signe à la main.");
    return;
  }
  video.srcObject = flux;
  video.setAttribute("playsinline", "");
  video.muted = true;
  await video.play().catch(() => {});
  enCours = true;
  const natif = await detecteurNatif();
  const toile = document.createElement("canvas");
  const ctx = toile.getContext("2d", { willReadFrequently: true });

  const tour = async () => {
    if (!enCours) return;
    let texte = null;
    if (video.readyState >= 2 && video.videoWidth > 0) {
      if (natif) {
        try { texte = (await natif.detect(video))[0]?.rawValue ?? null; } catch { texte = null; }
      } else {
        const l = Math.min(640, video.videoWidth), h = Math.round(video.videoHeight * l / video.videoWidth);
        toile.width = l; toile.height = h;
        ctx.drawImage(video, 0, 0, l, h);
        texte = jsQR(ctx.getImageData(0, 0, l, h).data, l, h, { inversionAttempts: "attemptBoth" })?.data ?? null;
      }
    }
    if (texte && enCours) {
      const garde = await dotnet.invokeMethodAsync("Lu", texte);
      if (garde) { arreter(); return; }
    }
    setTimeout(tour, natif ? 120 : 200);
  };
  tour();
}

window.kerisCamera = { lire, arreter };
