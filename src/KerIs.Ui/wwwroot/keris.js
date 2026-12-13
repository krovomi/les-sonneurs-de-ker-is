// Les petits services du navigateur pour Les Sonneurs de Kêr-Is : la voix, la mémoire, l'écran qui reste allumé.
// Chargé par la version navigateur et par l'appli Android et iPhone ; chaque fonction se tait si l'appareil ne sait pas faire.
(() => {
  let verrou = null;

  async function garderEveille() {
    try {
      if (!('wakeLock' in navigator)) return;
      verrou = await navigator.wakeLock.request('screen');
    } catch { /* refusé ou indisponible : la partie continue */ }
  }

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible' && verrou !== null) garderEveille();
  });

  function voixFrancaise() {
    const voix = window.speechSynthesis ? speechSynthesis.getVoices() : [];
    return voix.find(v => v.lang === 'fr-FR' && v.localService)
      || voix.find(v => v.lang === 'fr-FR')
      || voix.find(v => (v.lang || '').toLowerCase().startsWith('fr'))
      || null;
  }

  function parler(texte) {
    return new Promise(resolve => {
      try {
        if (!('speechSynthesis' in window) || !texte) return resolve();
        const u = new SpeechSynthesisUtterance(texte);
        u.lang = 'fr-FR';
        const v = voixFrancaise();
        if (v) u.voice = v;
        u.rate = 0.96;
        u.onend = () => resolve();
        u.onerror = () => resolve();
        speechSynthesis.speak(u);
      } catch { resolve(); }
    });
  }

  function taire() {
    try { if ('speechSynthesis' in window) speechSynthesis.cancel(); } catch { }
  }

  function lire(cle) {
    try { return localStorage.getItem(cle); } catch { return null; }
  }

  function ecrire(cle, valeur) {
    try {
      if (valeur === null || valeur === undefined) localStorage.removeItem(cle);
      else localStorage.setItem(cle, valeur);
    } catch { }
  }

  // Après un changement d'écran : on revient en haut et le titre prend le focus, pour les lecteurs d'écran
  // et pour la personne qui reçoit la tablette.
  function nouvelEcran() {
    try {
      window.scrollTo({ top: 0, behavior: 'instant' });
      const titre = document.querySelector('#scene h1');
      if (titre) {
        titre.setAttribute('tabindex', '-1');
        titre.focus({ preventScroll: true });
      }
    } catch { }
  }

  function ouvrirPanneau() {
    try {
      const titre = document.getElementById('panneau-titre');
      if (titre) titre.focus({ preventScroll: true });
      const corps = document.querySelector('.panneau-corps[data-fin]');
      if (corps) corps.scrollTop = corps.scrollHeight;
    } catch { }
  }

  // Certaines voix arrivent après le chargement de la page.
  try { if ('speechSynthesis' in window) speechSynthesis.onvoiceschanged = () => voixFrancaise(); } catch { }

  window.keris = { garderEveille, parler, taire, lire, ecrire, nouvelEcran, ouvrirPanneau };
})();
