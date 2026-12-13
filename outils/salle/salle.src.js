// Les Sonneurs de Kêr-Is : le canal de la salle, entre la tablette et les téléphones.
// En réseau, les appareils se parlent directement en WebRTC ; pour se trouver, ils passent par des relais Nostr publics
// et gratuits (bibliothèque Trystero, licence MIT). Aucun serveur à nous, aucun compte. Le code de la salle sert aussi
// de mot de passe : les offres de connexion sont chiffrées avec lui.
// En local (?canal=local), les onglets d'un même navigateur se parlent par BroadcastChannel : pour les essais.
import { joinRoom } from 'trystero'

const APPLI = 'io.github.krovomi.keris'

let courant = null

/**
 * Pour les essais sur une seule machine : ?relais=ws://127.0.0.1:7777 fait passer la rencontre par un relais local.
 * Seule une adresse de cette machine est acceptée ; sinon, les relais publics de Trystero.
 */
function relaisDEssai() {
  const r = new URLSearchParams(location.search).get('relais')
  return r && /^ws:\/\/(127\.0\.0\.1|localhost)(:\d+)?\/?$/.test(r) ? r : null
}

/** La même interface pour les deux canaux : arrivées, départs, messages, erreurs. */
function canalReseau(code, rappels) {
  const essai = relaisDEssai()
  const salle = joinRoom({
    appId: APPLI,
    password: code,
    identity: 'none',
    maxUsers: 16,
    relayConfig: essai ? { warnOnRelayFailure: false, urls: [essai], redundancy: 1 } : { warnOnRelayFailure: false }
  }, 'salle-' + code)
  const action = salle.makeAction('m')
  salle.onUserJoin(({ userId }) => rappels.arrivee(userId))
  salle.onUserLeave(({ userId }) => rappels.depart(userId))
  salle.onError(e => rappels.erreur(e.code || 'erreur', e.message || ''))
  action.onMessage((donnees, { userId }) => rappels.message(userId, typeof donnees === 'string' ? donnees : JSON.stringify(donnees)))
  return {
    moi: async () => (await salle.getSelf()).userId,
    envoyer: (texte, cible) => action.send(texte, cible ? { target: cible } : undefined),
    // Un appareil parti ne répond jamais : au bout de 3 secondes, on le dit muet.
    mesurer: async cible => {
      try {
        const delai = new Promise(resolve => setTimeout(() => resolve(-1), 3000))
        const ms = await Promise.race([salle.ping(cible), delai])
        return ms < 0 ? -1 : Math.round(ms)
      } catch { return -1 }
    },
    fermer: () => salle.leave()
  }
}

function canalLocal(code, rappels) {
  const id = 'local-' + Math.random().toString(36).slice(2, 10)
  const bc = new BroadcastChannel('keris-salle-' + code)
  const connus = new Set()
  const connu = de => { if (!connus.has(de)) { connus.add(de); rappels.arrivee(de) } }
  bc.onmessage = ({ data: m }) => {
    if (!m || m.de === id || (m.pour && m.pour !== id)) return
    if (m.t === 'arrive') { connu(m.de); bc.postMessage({ t: 'present', de: id, pour: m.de }) }
    else if (m.t === 'present') connu(m.de)
    else if (m.t === 'part') { if (connus.delete(m.de)) rappels.depart(m.de) }
    else if (m.t === 'msg') { connu(m.de); rappels.message(m.de, m.d) }
  }
  const partir = () => bc.postMessage({ t: 'part', de: id })
  addEventListener('pagehide', partir)
  bc.postMessage({ t: 'arrive', de: id })
  return {
    moi: async () => id,
    envoyer: async (texte, cible) => bc.postMessage({ t: 'msg', de: id, pour: cible || undefined, d: texte }),
    mesurer: async () => 1,
    fermer: async () => { removeEventListener('pagehide', partir); partir(); bc.close() }
  }
}

/** Ce que l'on peut dire de cet appareil, sans rien demander à personne. */
async function decrire() {
  const ua = navigator.userAgent
  const ipad = /iPad/.test(ua) || (/Macintosh/.test(ua) && navigator.maxTouchPoints > 1)
  const iphone = /iPhone|iPod/.test(ua)
  const android = /Android/.test(ua)
  let modele = 'Ordinateur', systeme = '', type = 'ordinateur'
  if (iphone || ipad) {
    const v = /OS (\d+)[._](\d+)/.exec(ua)
    modele = ipad ? 'iPad' : 'iPhone'
    systeme = (ipad ? 'iPadOS' : 'iOS') + (v ? ' ' + v[1] + (v[2] !== '0' ? '.' + v[2] : '') : '')
    type = ipad ? 'tablette' : 'telephone'
  } else if (android) {
    const v = /Android (\d+(?:\.\d+)?)/.exec(ua)
    const m = /Android [^;)]*;\s*([^;)]+?)(?:\s+Build\/[^;)]*)?\)/.exec(ua)
    type = /Mobile/.test(ua) ? 'telephone' : 'tablette'
    modele = m && m[1] && m[1] !== 'K' ? m[1].trim() : (type === 'telephone' ? 'Téléphone Android' : 'Tablette Android')
    systeme = 'Android' + (v ? ' ' + v[1] : '')
  } else if (/CrOS/.test(ua)) { modele = 'Chromebook'; systeme = 'ChromeOS' }
  else if (/Windows/.test(ua)) systeme = 'Windows'
  else if (/Macintosh/.test(ua)) { modele = 'Mac'; systeme = 'macOS' }
  else if (/Linux/.test(ua)) systeme = 'Linux'
  try {
    // Chrome et Edge cachent le modèle dans l'agent : ils le donnent sur demande, sans autorisation.
    if (navigator.userAgentData?.getHighEntropyValues && android) {
      const d = await navigator.userAgentData.getHighEntropyValues(['model', 'platformVersion'])
      if (d.model) modele = d.model
      if (d.platformVersion) systeme = 'Android ' + d.platformVersion.split('.')[0]
    }
  } catch { }
  const webview = /; wv\)/.test(ua)
  let logiciel = webview ? 'appli' : /EdgA?\/|EdgiOS/.test(ua) ? 'Edge' : /SamsungBrowser/.test(ua) ? 'Samsung Internet'
    : /Firefox\/|FxiOS/.test(ua) ? 'Firefox' : /OPR\//.test(ua) ? 'Opera' : /CriOS|Chrome\//.test(ua) ? 'Chrome'
    : /Safari\//.test(ua) ? 'Safari' : 'navigateur'
  const installe = matchMedia('(display-mode: standalone)').matches || navigator.standalone === true
  if (installe && !webview) logiciel += ', installé'
  return { modele, systeme, logiciel, type }
}

window.kerisSalle = {
  /** Ouvre la salle et rend l'identifiant de cet appareil. `ref` reçoit SurArrivee, SurDepart, SurMessage et SurErreur. */
  async ouvrir(code, ref, local) {
    await this.fermer()
    const appeler = (nom, ...args) => ref.invokeMethodAsync(nom, ...args).catch(() => { })
    const rappels = {
      arrivee: id => appeler('SurArrivee', id),
      depart: id => appeler('SurDepart', id),
      message: (id, texte) => appeler('SurMessage', id, texte),
      erreur: (code, message) => appeler('SurErreur', code, message)
    }
    if (!local && typeof RTCPeerConnection === 'undefined') throw new Error('Ce navigateur ne sait pas relier les appareils entre eux. Essayez Chrome, Safari, Edge ou Firefox à jour.')
    const canal = local ? canalLocal(code, rappels) : canalReseau(code, rappels)
    courant = canal
    return await canal.moi()
  },
  async envoyer(texte, cible) { if (courant) await courant.envoyer(texte, cible) },
  async mesurer(cible) { return courant ? await courant.mesurer(cible) : -1 },
  async fermer() {
    const c = courant
    courant = null
    if (c) { try { await c.fermer() } catch { } }
  },
  /** La description de cet appareil, en texte JSON : modèle, système, logiciel et sorte d'appareil. */
  async decrire() { return JSON.stringify(await decrire()) },
  /**
   * Le jeton qui reconnaît cet appareil quand il revient dans la salle. Gardé sur l'appareil ; en local, par onglet,
   * pour que plusieurs onglets d'un même navigateur jouent chacun un appareil.
   */
  jeton(local) {
    const lieu = local ? sessionStorage : localStorage
    let j = null
    try { j = lieu.getItem('keris.jeton') } catch { }
    if (!j) {
      j = Array.from(crypto.getRandomValues(new Uint8Array(12)), o => o.toString(16).padStart(2, '0')).join('')
      try { lieu.setItem('keris.jeton', j) } catch { }
    }
    return j
  },
  /** Le code de la salle dans l'adresse (?salle=…), s'il y en a un. */
  salleDemandee() { return new URLSearchParams(location.search).get('salle') },
  /** Vrai si l'adresse demande le canal local (?canal=local), pour les essais dans un seul navigateur. */
  canalLocal() { return new URLSearchParams(location.search).get('canal') === 'local' },
  vibrer(ms) { try { navigator.vibrate?.(ms) } catch { } }
}
