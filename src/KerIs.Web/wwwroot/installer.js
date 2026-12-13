// Les Sonneurs de Kêr-Is : l'aide à l'installation de la version navigateur.
// Un bandeau en bas de l'écran, hors de Blazor, qui propose d'installer le jeu comme une appli :
// le bouton du navigateur quand il existe (Android, Chrome, Edge), sinon les gestes à faire (iPhone, iPad, Safari).
// Il s'affiche quand on arrive de la page d'installation (?installer=1), ou une seule fois quand le navigateur
// propose de lui-même l'installation ; « Plus tard » s'en souvient.
(() => {
  const autonome = matchMedia('(display-mode: standalone)').matches
    || matchMedia('(display-mode: fullscreen)').matches
    || navigator.standalone === true;

  const params = new URLSearchParams(location.search);
  const demande = params.has('installer');
  if (demande) {
    params.delete('installer');
    const reste = params.toString();
    history.replaceState(history.state, '', location.pathname + (reste ? '?' + reste : '') + location.hash);
  }
  if (autonome) return;

  const ua = navigator.userAgent;
  const ios = /iPhone|iPod|iPad/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1);
  const android = /Android/i.test(ua);
  const integre = /FBAN|FBAV|FB_IAB|Instagram|Line\/|Snapchat|TikTok|musical_ly|LinkedInApp|GSA\/|; wv\)/.test(ua);
  const firefox = /Firefox\/|FxiOS\//.test(ua);
  const safariMac = !ios && !android && /Safari\//.test(ua) && !/Chrome\/|Chromium\//.test(ua);
  const CLE = 'keris.installer.plusTard';

  let invite = null;
  let bandeau = null;

  const icones = {
    points: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="5" cy="12" r="1.2"/><circle cx="12" cy="12" r="1.2"/><circle cx="19" cy="12" r="1.2"/></svg>',
    pointsVerticaux: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="5" r="1.2"/><circle cx="12" cy="12" r="1.2"/><circle cx="12" cy="19" r="1.2"/></svg>',
    partager: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 3v12M8 7l4-4 4 4"/><path d="M6 11H5v10h14V11h-1"/></svg>'
  };
  const geste = (icone, nom) => `<span class="installer-geste" role="img" aria-label="${nom}">${icone}</span>`;

  function styler() {
    if (document.getElementById('installer-style')) return;
    const style = document.createElement('style');
    style.id = 'installer-style';
    style.textContent = `
      .installer { position: fixed; z-index: 1000; left: 50%; bottom: 0; transform: translateX(-50%);
        width: min(100%, 36rem); padding: 1.1rem 1.25rem calc(1.1rem + env(safe-area-inset-bottom));
        background: linear-gradient(180deg, #0a1c33, #05101d 4.5rem); color: var(--nacre, #efe6d3); border: 1px solid rgba(212, 169, 79, .5); border-bottom: 0;
        border-radius: .9rem .9rem 0 0; box-shadow: 0 -12px 32px rgba(0, 0, 0, .45); font-family: var(--ui, system-ui, sans-serif);
        animation: installer-monte .5s cubic-bezier(.3, .08, .2, 1) both; }
      .installer h2 { margin: 0 0 .35rem; font: 700 1.3rem/1.15 var(--titre, Georgia, serif); color: var(--laiton-clair, #f3d98c); }
      .installer p, .installer ol { margin: .3rem 0; line-height: 1.45; }
      .installer ol { padding-left: 1.3rem; }
      .installer li { margin: .25rem 0; }
      .installer .installer-actions { display: flex; flex-wrap: wrap; gap: .6rem; margin-top: .8rem; }
      .installer-geste { display: inline-flex; align-items: center; justify-content: center; vertical-align: -.3em;
        width: 1.6em; height: 1.6em; border: 1px solid rgba(239, 230, 211, .45); border-radius: .35em; margin: 0 .1em; }
      .installer-geste svg { width: 1em; height: 1em; fill: none; stroke: currentColor; stroke-width: 1.8; stroke-linecap: round; stroke-linejoin: round; }
      @keyframes installer-monte { from { transform: translate(-50%, 110%); } }
      @media (prefers-reduced-motion: reduce) { .installer { animation: none; } }`;
    document.head.append(style);
  }

  function fermer(retenir) {
    if (bandeau) { bandeau.remove(); bandeau = null; }
    if (retenir) { try { localStorage.setItem(CLE, String(Date.now())); } catch { } }
  }

  function contenu(mode) {
    if (mode === 'invite') {
      return `<h2>Installer le jeu</h2>
        <p>Une icône sur l'écran d'accueil, le jeu en plein écran, et il marche ensuite sans internet.</p>
        <div class="installer-actions"><button type="button" class="bouton principal" data-action="installer">Installer</button>
        <button type="button" class="bouton discret" data-action="plus-tard">Plus tard</button></div>`;
    }
    if (integre) {
      return `<h2>Ouvrez ce lien dans votre navigateur</h2>
        <p>Le navigateur intégré à cette appli ne sait pas installer le jeu. Ouvrez la page dans ${ios ? 'Safari' : 'Chrome'} (menu de cette appli, « Ouvrir dans le navigateur »).</p>
        <div class="installer-actions"><button type="button" class="bouton discret" data-action="plus-tard">Compris</button></div>`;
    }
    if (ios) {
      return `<h2>Installer sur l'écran d'accueil</h2>
        <ol><li>Touchez ${geste(icones.points, 'trois points')} à côté de l'adresse, puis « Partager » ${geste(icones.partager, 'bouton Partager')}. Sur un iPhone plus ancien, le bouton Partager est en bas de l'écran.</li>
        <li>Touchez « Sur l'écran d'accueil ».</li>
        <li>Laissez « Ouvrir comme app web » activé, puis touchez « Ajouter ».</li></ol>
        <div class="installer-actions"><button type="button" class="bouton discret" data-action="plus-tard">C'est fait, ou plus tard</button></div>`;
    }
    if (safariMac) {
      return `<h2>Installer dans le Dock</h2>
        <p>Menu Fichier, puis « Ajouter au Dock ». Le jeu s'ouvre ensuite comme une appli, même sans internet.</p>
        <div class="installer-actions"><button type="button" class="bouton discret" data-action="plus-tard">Plus tard</button></div>`;
    }
    return `<h2>Installer le jeu</h2>
      <p>${android
        ? `Menu ${geste(icones.pointsVerticaux, 'trois points')} du navigateur, puis « Installer l'appli » ou « Ajouter à l'écran d'accueil ».`
        : `Touchez l'icône d'installation à droite de la barre d'adresse, ou passez par le menu ${geste(icones.pointsVerticaux, 'trois points')}, puis « Installer Les Sonneurs de Kêr-Is ».`}</p>
      <div class="installer-actions"><button type="button" class="bouton discret" data-action="plus-tard">Plus tard</button></div>`;
  }

  function afficher(mode) {
    styler();
    fermer(false);
    bandeau = document.createElement('aside');
    bandeau.className = 'installer';
    bandeau.setAttribute('aria-label', 'Installer Les Sonneurs de Kêr-Is');
    bandeau.innerHTML = contenu(mode);
    bandeau.addEventListener('click', async e => {
      const action = e.target.closest('[data-action]')?.dataset.action;
      if (action === 'plus-tard') fermer(true);
      if (action === 'installer' && invite) {
        const evenement = invite;
        invite = null;
        fermer(false);
        try {
          await evenement.prompt();
          const choix = await evenement.userChoice;
          if (choix.outcome !== 'accepted') fermer(true);
        } catch { }
      }
    });
    document.body.append(bandeau);
  }

  addEventListener('beforeinstallprompt', e => {
    e.preventDefault();
    invite = e;
    let plusTard = false;
    try { plusTard = !!localStorage.getItem(CLE); } catch { }
    if (demande || !plusTard) afficher('invite');
  });
  addEventListener('appinstalled', () => { invite = null; fermer(false); });

  // Arrivé de la page d'installation : sans bouton du navigateur, on montre les gestes.
  if (demande) {
    if (ios || integre) afficher('gestes');
    else if (!(firefox && !android)) setTimeout(() => { if (!invite && !bandeau) afficher('gestes'); }, 2500);
  }
})();
