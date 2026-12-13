# Les Sonneurs de Kêr-Is

L'appli de la table de jeu des **Sonneurs de Kêr-Is**, un jeu de plateau coopératif inspiré de la légende bretonne de la ville d'Is : la marée monte, la ville oublie, et les Sonneurs doivent retrouver le chant des cloches avant la dernière marée. L'appli tient la mer, les murmures, les pas joués en secret, le glas et la voix du conteur, de 1 à 10 joueurs.

Le même jeu tourne sur trois supports, avec les mêmes écrans :

- une appli **Android** (téléphones et tablettes) ;
- une appli **iPhone et iPad** ;
- une **version navigateur**, installable comme une appli et jouable sans réseau.

## Installer

Le plus simple, sur tout appareil : ouvrez **[krovomi.github.io/les-sonneurs-de-ker-is](https://krovomi.github.io/les-sonneurs-de-ker-is/)**, ou scannez ce code avec l'appareil photo du téléphone. La page reconnaît l'appareil et propose l'installation en un geste ; le jeu se joue ensuite sans réseau.

<img src="docs/qr-installer.svg" alt="Code QR vers la page d'installation" width="180">

| Appareil | Ce qu'il faut | En un geste (conseillé) | Autre façon |
|---|---|---|---|
| Android, téléphone ou tablette | Android 7.0 ou plus récent, Chrome, Edge ou Samsung Internet | « Ouvrir le jeu », puis « Installer » dans le bandeau | [KerIs.apk](https://github.com/krovomi/les-sonneurs-de-ker-is/releases/latest/download/KerIs.apk) : l'ouvrir sur l'appareil, puis Installer. La première fois, Android demande d'autoriser l'installation depuis le navigateur. |
| iPhone et iPad | iOS ou iPadOS 16.4 ou plus récent | Dans Safari, « Ouvrir le jeu », puis ⋯, Partager, « Sur l'écran d'accueil », Ajouter | [KerIs.ipa](https://github.com/krovomi/les-sonneurs-de-ker-is/releases/latest/download/KerIs.ipa) avec [Sideloadly](https://sideloadly.io/) ou AltStore depuis un ordinateur ; avec un identifiant Apple gratuit, à réinstaller tous les 7 jours. |
| Ordinateur (Windows, Mac, Linux, Chromebook) | Chrome, Edge, Firefox ou Safari à jour | « Jouer dans ce navigateur », puis l'icône d'installation de la barre d'adresse (Safari : Fichier, Ajouter au Dock) | |

Une carte « Installer la table de jeu » au format des cartes du jeu (63 × 88 mm) se fabrique avec le même code QR.

Toutes les versions publiées sont dans [Releases](https://github.com/krovomi/les-sonneurs-de-ker-is/releases). Aucun compte payant n'est nécessaire, ni chez Apple, ni chez Google, ni pour l'IA.

Le site se compose de la page d'installation (dossier `site/`, assemblée par `outils/preparer-accueil.py`) et du jeu, servi dans `jouer/`.

## Les téléphones des joueurs

La tablette reste la table de tous. Chaque joueur peut en plus suivre la nuit sur son téléphone, ou sur tout autre appareil :

1. Sur la tablette, à l'accueil, touchez « Ouvrir la salle des téléphones ». Un code QR et un code de six signes s'affichent.
2. Chaque joueur scanne le code QR avec l'appareil photo de son téléphone (ou ouvre le jeu, touche « Rejoindre une table » et tape le code), puis prend sa place autour de la table.
3. Pendant la nuit, chaque téléphone montre en secret le vœu de son joueur, ses murmures et ses signes lus, et tous choisissent leurs pas **en même temps**, avec 90 secondes de sablier. La tablette fait choisir les joueurs sans téléphone pendant ce temps.

Le bouton « Téléphones » de la tablette montre chaque appareil relié (modèle, système, ce qu'il fait, sa latence) et permet de changer les places. Un téléphone qui s'éteint retrouve sa place en revenant ; s'il se tait trop longtemps, la tablette peut reprendre son tour.

Les appareils se parlent directement entre eux (WebRTC), sans serveur à nous ni compte : pour se trouver, ils passent par des relais publics et gratuits du réseau Nostr, avec la bibliothèque [Trystero](https://github.com/dmotz/trystero). Le code de la salle sert de mot de passe et chiffre ces échanges. Il faut internet pour se trouver, et le même Wi-Fi est conseillé : sans serveur relais de secours (TURN), deux appareils sur des réseaux très fermés peuvent ne pas se joindre.

## Le conteur

Par défaut, le conteur est **écrit** : il raconte chaque marée sans IA et sans réseau. On peut aussi le confier à une **IA gratuite**, au choix de la table, depuis l'écran d'accueil :

- un modèle installé sur un ordinateur de la maison, avec [Ollama](https://ollama.com/) (adresse `http://<ordinateur>:11434/v1`) ou [LM Studio](https://lmstudio.ai/) (adresse `http://<ordinateur>:1234/v1`) ;
- ou une offre gratuite en ligne compatible avec l'API d'OpenAI.

Le moteur du jeu calcule toujours les règles ; l'IA ne fait que raconter. Si elle ne répond pas, le conteur écrit reprend la main tout seul.

Dans un navigateur, le service d'IA doit accepter les appels venant d'une page web (CORS). Pour Ollama, il suffit de lancer le service avec `OLLAMA_ORIGINS=*`.

## Ce que contient la version 0.1

- La **nuit 1** complète, de 1 à 10 joueurs (en duos dès 6 joueurs) : le prologue raconté, les vœux secrets, les murmures, le Pas joué en secret (la tablette passe de main en main, sablier de 90 à 45 secondes selon le nombre de Sonneurs) puis le dévoilement, le Ressac en trois paquets (Calme, Houle, Tempête), la Bascule au troisième Ressac, le glas et le Dernier Glas.
- **Un don par Sonneur**, tiré au hasard : le Veilleur, la Brodeuse, le Passeur, la Chanteuse et le Pêcheur.
- **Le dernier mot** au Ressac : un habitant menacé dit le début de son souvenir, la table a 10 secondes pour le sauver d'une perle.
- **Les trois premières nuits** de campagne : la nuit 1 sans vœux, sans Bascule ni Dernier Glas ; les vœux à la nuit 2 ; toutes les règles dès la nuit 3 (« 3+ » à l'accueil). Une nuit gagnée fait passer à la suivante.
- Les signes sous l'encre des cartes noyées et de braise : chaque grève fouillée donne une lecture, on touche le signe apparu, l'appli dit le secret de la nuit.
- Les **règles en 2 minutes** et les **règles détaillées**, dans l'appli.
- La voix du conteur, la mémoire des réglages, l'écran qui reste allumé pendant la partie.

- La **salle des téléphones** : chaque joueur peut jouer sa part sur son propre téléphone, relié à la tablette (voir plus haut).

Pas encore là : les nuits 2 à 12 et leurs coffrets, Plonger, les clés et les Revenants, les pactes d'Ahès (dès la nuit 3) et la lecture des signes par l'appareil photo.

## Fabriquer soi-même

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
# Les règles du jeu
dotnet test tests/KerIs.Domain.Tests/KerIs.Domain.Tests.csproj
dotnet test tests/KerIs.Presentation.Tests/KerIs.Presentation.Tests.csproj

# La version navigateur, sur http://localhost:5000
dotnet run --project src/KerIs.Web

# L'appli Android (Java 21 et kit Android nécessaires)
dotnet workload install maui-android
dotnet publish src/KerIs.App -f net10.0-android -c Release -p:Cible=android

# L'appli iPhone et iPad (sur un Mac avec Xcode)
dotnet workload install maui-ios
bash outils/fabriquer-ios.sh
```

Sans kit mobile, `dotnet build src/KerIs.App -p:VerifSansSdkMobile=true` vérifie que le code de l'appli compile.

Le canal de la salle des téléphones (`src/KerIs.Ui/wwwroot/salle.js`) est fabriqué depuis `outils/salle` avec Node.js : `cd outils/salle && npm ci && npm run build`. Le fichier fabriqué est dans le dépôt, la fabrication de l'appli n'a donc pas besoin de Node. Pour essayer sur un seul ordinateur, ajoutez `?canal=local` à l'adresse du jeu : les onglets d'un même navigateur se relient alors entre eux, sans réseau.

À chaque envoi sur `main`, [le flux GitHub Actions](.github/workflows/appli.yml) lance les tests, met la version navigateur en ligne sur GitHub Pages, fabrique l'APK et l'IPA, puis publie une nouvelle version dans Releases. Tout passe par les machines gratuites de GitHub pour les dépôts publics.

### Signature Android, facultative

Sans réglage, l'APK est signé avec une clé de test qui change à chaque fabrication : pour mettre à jour l'appli, il faut alors désinstaller l'ancienne version. Pour des mises à jour qui s'installent par-dessus, ajouter dans Settings, Secrets and variables, Actions, deux secrets : `KERIS_CLE_ANDROID` (le fichier de clé, alias `keris`, encodé en base64) et `KERIS_MOT_DE_PASSE`. Le fichier de clé ne doit jamais être mis dans le dépôt.

## Architecture

Une architecture propre, en couches, avec un seul jeu d'écrans pour tous les supports :

| Projet | Rôle |
|---|---|
| `KerIs.Domain` | Les règles de la nuit : marée, Pas, Ressac, Bascule, glas, signes, vœux. Aucune dépendance. |
| `KerIs.Application` | Le service de la nuit et le port du conteur. |
| `KerIs.Infrastructure` | Le conteur écrit et le conteur IA (Microsoft.Extensions.AI, tout service compatible OpenAI). |
| `KerIs.Presentation` | Le modèle de la table (états, actions, textes des règles), les ports de la voix et de la mémoire, et la salle des téléphones : la tablette tient la partie (`SalleHote`) et n'envoie à chaque téléphone que ce qu'il doit voir ; le téléphone (`TelephoneViewModel`) ne fait qu'afficher et demander. |
| `KerIs.Ui` | Les écrans Razor (table et téléphone), la charte graphique, les polices et le canal de la salle, communs à l'appli et au navigateur. |
| `KerIs.Web` | L'hôte Blazor WebAssembly : version navigateur installable et hors ligne. |
| `KerIs.App` | L'hôte .NET MAUI Blazor Hybrid : appli Android et iPhone/iPad, avec la voix et la mémoire de l'appareil. |

## Licences

Les polices Alegreya, Alegreya Sans et Cormorant Unicase sont sous [SIL Open Font License 1.1](src/KerIs.Ui/wwwroot/fonts). Le canal de la salle contient Trystero et noble-secp256k1, sous licence MIT ([salle.LICENCES.txt](src/KerIs.Ui/wwwroot/salle.LICENCES.txt)) ; les codes QR de l'appli sont faits avec QRCoder (MIT). Le code, les textes et l'univers du jeu ne sont pas sous licence libre : tous droits réservés.
