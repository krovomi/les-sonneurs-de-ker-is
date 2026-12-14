using KerIs.Application;
using KerIs.Domain;
using KerIs.Presentation.Salle;

namespace KerIs.Presentation;

/// <summary>Les écrans de la nuit, dans l'ordre où la table les traverse.</summary>
public enum Ecran { Accueil, Prologue, Voeux, Murmure, PasPassage, PasChoix, Devoilement, Glas, DernierMot, Fin }

/// <summary>Ce qui peut s'ouvrir par-dessus l'écran : le récit, le carnet, les signes, les règles.</summary>
public enum Panneau { Aucun, Recit, Carnet, Signes, Regles, Appareils }

/// <summary>Une action proposée pendant le choix secret.</summary>
public sealed record OptionAction(TypeAction Type, string Cible, string Libelle, int Cout, bool Possible, int Souvenir = -1);

/// <summary>Une action déjà prévue dans le plan secret, avec sa place pour pouvoir la retirer.</summary>
public sealed record PasPrevu(int Index, string Libelle, int Cout);

/// <summary>Un vœu dévoilé à la fin de la nuit.</summary>
public sealed record VoeuDevoile(string Joueur, string Voeu, bool Accompli);

/// <summary>Une page du carnet : le souvenir mot pour mot, et ce que la Bascule a démenti.</summary>
public sealed record PageDeCarnet(string Habitant, string Texte, string? Dementi);

/// <summary>
/// La table de jeu des Sonneurs de Kêr-Is : ce que montre la tablette, le téléphone ou le navigateur, et ce que chaque bouton fait.
/// Elle ne garde aucune règle à elle : tout vient du moteur, à travers le service de la nuit.
/// Un clic pour commencer ; le sablier avance quand l'hôte appelle <see cref="TicAsync"/> chaque seconde.
/// Les joueurs dont le téléphone est relié lisent leur vœu, leur murmure et choisissent leurs pas sur leur téléphone :
/// la tablette les saute quand elle passe de main en main, et attend leurs réponses.
/// </summary>
public sealed class TableViewModel(NuitService service, IVoix voix, IMemoire memoire)
{
    /// <summary>Le sablier d'un Sonneur seul ou à deux. La tablette passe de main en main : plus on est de Sonneurs, plus il est court.</summary>
    public const int SecondesDuSablier = 90;

    /// <summary>90 secondes à un ou deux Sonneurs, 60 à trois, 45 à quatre ou cinq : le Pas de toute la table tient en 3 minutes.</summary>
    public static int SablierPour(int sonneurs) => sonneurs switch { <= 2 => SecondesDuSablier, 3 => 60, _ => 45 };

    /// <summary>La durée du sablier pour cette nuit.</summary>
    public int DureeDuSablier => SablierPour(Nuit?.Sonneurs.Count ?? 1);
    public const string CleUrl = "keris.ia.url", CleModele = "keris.ia.modele", CleCle = "keris.ia.cle";
    public const string CleVoix = "keris.voix", CleNoms = "keris.noms", CleNombre = "keris.joueurs", CleNuit = "keris.nuit", CleCampagne = "keris.campagne";

    /// <summary>Le temps qu'a la table pour sauver un dernier mot.</summary>
    public const int SecondesDuDernierMot = 10;

    private readonly string[] _noms = Enumerable.Repeat("", Nuit.JoueursMax).ToArray();
    private Note?[] _dernierGlas = new Note?[5];
    private IReadOnlyList<LigneDeRecit> _ouverture = [];
    private CancellationTokenSource? _parole;

    // Les téléphones reliés : qui a lu son vœu, ce que la tablette a repris, et le Sonneur qui tient la tablette.
    private readonly HashSet<int> _relies = [];
    private readonly HashSet<int> _voeuxLus = [];
    private readonly HashSet<int> _pasRepris = [];
    private (int Maree, int Murmure)? _murmureRepris;
    private int? _voeuRattrape;
    private int? _sonneurALaTablette;

    /// <summary>L'écran a changé : l'hôte redessine.</summary>
    public event Action? Change;

    // ------------------------------------------------------------------ Accueil

    public int NombreDeJoueurs { get; private set; } = 4;

    /// <summary>La nuit de la campagne, de 1 à 12 : chaque nuit a sa ville, ses souvenirs, et les coffrets ajoutent des règles.</summary>
    public int NuitDeLaCampagne { get; private set; } = 1;

    /// <summary>Ce que la campagne a gardé : nuits gagnées, faubourgs noyés.</summary>
    public EtatCampagne EtatCampagne { get; private set; } = EtatCampagne.Vierge;

    public void ChoisirNuit(int nuit)
    {
        NuitDeLaCampagne = Math.Clamp(nuit, 1, Campagne.NombreDeNuits);
        Notifier();
    }

    /// <summary>Le titre de la nuit choisie : « Nuit 4 · Le marché des épices ».</summary>
    public string TitreDeLaNuit => Campagne.Nuit(NuitDeLaCampagne).Titre;

    /// <summary>Ce qu'apporte la nuit choisie, en une phrase.</summary>
    public string ReglesDeLaNuit => Campagne.Regles(NuitDeLaCampagne);

    /// <summary>Où en est la campagne, en une phrase, pour l'accueil.</summary>
    public string TexteCampagne
    {
        get
        {
            var g = EtatCampagne.Gagnees.Count;
            var noyes = EtatCampagne.Noyes.Select(id => Campagne.Nuit(1).Lieux().Concat(Campagne.Nuit(8).Lieux()).FirstOrDefault(l => l.Id == id)?.Nom ?? id).Distinct().ToList();
            if (g == 0 && noyes.Count == 0) return "Une campagne neuve : douze nuits, cinq coffrets scellés.";
            var texte = $"{g} nuit{S(g)} gagnée{S(g)} sur {Campagne.NombreDeNuits}.";
            return noyes.Count == 0 ? texte : $"{texte} La mer garde {string.Join(", ", noyes.Select(Grammaire.Dans))}.";
        }
    }

    /// <summary>Recommencer la campagne de zéro : nuit 1, aucun faubourg noyé.</summary>
    public async Task NouvelleCampagneAsync()
    {
        EtatCampagne = EtatCampagne.Vierge;
        NuitDeLaCampagne = 1;
        await memoire.EcrireAsync(CleCampagne, EtatCampagne.Ecrire());
        await memoire.EcrireAsync(CleNuit, "1");
        Notifier();
    }
    public IReadOnlyList<string> Noms => _noms[..NombreDeJoueurs];
    public bool AfficherIa { get; private set; }
    public string IaUrl { get; set; } = "";
    public string IaModele { get; set; } = "";
    public string IaCle { get; set; } = "";
    public bool VoixActive { get; private set; } = true;

    /// <summary>Graine du hasard de la nuit ; fixée par les tests, tirée au sort sinon.</summary>
    public int? Graine { get; set; }

    public string Composition
    {
        get
        {
            var n = NombreDeJoueurs;
            if (n < Nuit.SeuilDesDuos) return n == 1 ? $"1 joueur, 1 Sonneur, {Nuit.SoufflesParMaree(1)} souffles par marée." : $"{n} joueurs, {n} Sonneurs, {Nuit.SoufflesParMaree(n)} souffles chacun par marée.";
            var sonneurs = Nuit.SonneursPour(n);
            var seul = n % 2 == 1 ? " et 1 Sonneur seul" : "";
            return $"{n} joueurs : {n / 2} duos{seul}, soit {sonneurs} Sonneurs à {Nuit.SoufflesParMaree(sonneurs)} souffles.";
        }
    }

    public string ConteurChoisi => ReglagesConteur.Depuis(IaUrl, IaModele, IaCle) is null
        ? "Conteur écrit, sans IA ni réseau."
        : $"Conteur IA : {IaModele.Trim()}. S'il se tait, le conteur écrit prend le relais.";

    public async Task InitialiserAsync()
    {
        IaUrl = await memoire.LireAsync(CleUrl) ?? "";
        IaModele = await memoire.LireAsync(CleModele) ?? "";
        IaCle = await memoire.LireAsync(CleCle) ?? "";
        VoixActive = await memoire.LireAsync(CleVoix) != "non";
        if (int.TryParse(await memoire.LireAsync(CleNombre), out var nombre)) NombreDeJoueurs = Math.Clamp(nombre, 1, Nuit.JoueursMax);
        if (int.TryParse(await memoire.LireAsync(CleNuit), out var nuit)) NuitDeLaCampagne = Math.Clamp(nuit, 1, Campagne.NombreDeNuits);
        EtatCampagne = EtatCampagne.Lire(await memoire.LireAsync(CleCampagne));
        var noms = (await memoire.LireAsync(CleNoms) ?? "").Split('|');
        for (var i = 0; i < Math.Min(noms.Length, _noms.Length); i++) _noms[i] = noms[i];
        Notifier();
    }

    public void ChoisirNombre(int nombre)
    {
        NombreDeJoueurs = Math.Clamp(nombre, 1, Nuit.JoueursMax);
        Notifier();
    }

    public void Nommer(int index, string? nom)
    {
        if (index is >= 0 and < Nuit.JoueursMax) _noms[index] = (nom ?? "").Replace("|", " ");
    }

    /// <summary>Ce que l'on écrit dans la case vide : le Sonneur ou le joueur qu'il sera.</summary>
    public string Indication(int index) => NombreDeJoueurs >= Nuit.SeuilDesDuos ? $"Joueur {index + 1}" : $"Sonneur {index + 1}";

    public void BasculerIa() { AfficherIa = !AfficherIa; Notifier(); }

    public async Task BasculerVoixAsync()
    {
        VoixActive = !VoixActive;
        if (!VoixActive) _parole?.Cancel();
        await memoire.EcrireAsync(CleVoix, VoixActive ? "oui" : "non");
        Notifier();
    }

    // ------------------------------------------------------------------ État

    public Ecran Ecran { get; private set; } = Ecran.Accueil;
    public Panneau Panneau { get; private set; }
    public bool ReglesDetaillees { get; private set; }
    public string? Erreur { get; private set; }
    public bool Occupe { get; private set; }
    public Nuit? Nuit => service.Nuit;

    /// <summary>Tout le récit de la nuit, du plus ancien au plus récent.</summary>
    public IReadOnlyList<LigneDeRecit> Recit => service.Recit;

    /// <summary>Les lignes de la dernière action : sous-titres pendant que le conteur les lit.</summary>
    public IReadOnlyList<LigneDeRecit> Derniers { get; private set; } = [];

    public string TexteMaree => Nuit is { } n ? $"Marée {n.Maree} sur {Nuit.MareeFatale}" : "";

    /// <summary>Hauteur de la mer sur l'écran, de 0 à 1.</summary>
    public double NiveauMaree => Nuit is { } n ? Math.Clamp((double)n.Maree / Nuit.MareeFatale, 0, 1) : 0;

    /// <summary>Plus que deux marées : la ligne passe au safran.</summary>
    public bool MareeHaute => Nuit is { } n && n.Maree >= Nuit.MareeFatale - 2;

    public string TextePaquet => Nuit is { } n ? n.PaquetCourant switch
    {
        PaquetRessac.Calme => "Ressac : paquet Calme",
        PaquetRessac.Houle => "Ressac : paquet Houle",
        _ => "Ressac : paquet Tempête",
    } : "";

    public string TexteBascule => Nuit is { } n
        ? !n.AvecBascule ? "Pas de Bascule avant la troisième nuit"
        : n.BasculeFaite ? $"Bascule : {n.Bascule.Titre}" : "La Bascule viendra au troisième Ressac, ou avant si la marée atteint 5"
        : "";

    public string Reserves => Nuit is { } n
        ? $"{n.Perles} perle{S(n.Perles)} · {n.Cloches} jeton{S(n.Cloches)} cloche" + (n.Phase == Phase.Glas ? $" · {n.SoufflesGardes} souffle{S(n.SoufflesGardes)} gardé{S(n.SoufflesGardes)}" : "")
        : "";

    public string NotesTrouvees
    {
        get
        {
            if (Nuit is not { } n) return "";
            var t = n.NotesRetrouvees;
            return t.Count == 0
                ? "Aucune note du fragment retrouvée pour l'instant."
                : $"Notes retrouvées, {t.Count} sur {n.Fragment.Notes.Count} : " + string.Join(", ", t.Select(e => $"{Notes.Nom(e.Souvenir.Note!.Value)} ({e.Habitant.Nom})"));
        }
    }

    public IReadOnlyList<PageDeCarnet> Carnet => Nuit is { } n
        ? n.Carnet.Select(e => new PageDeCarnet(e.Habitant.Nom, e.Souvenir.Texte, e.Souvenir.Dementi)).Reverse().ToList()
        : [];

    // ------------------------------------------------------------------ Début de la nuit

    public async Task CommencerAsync()
    {
        if (Occupe) return;
        Occupe = true;
        Erreur = null;
        try
        {
            await memoire.EcrireAsync(CleUrl, IaUrl);
            await memoire.EcrireAsync(CleModele, IaModele);
            await memoire.EcrireAsync(CleCle, IaCle);
            await memoire.EcrireAsync(CleNombre, NombreDeJoueurs.ToString());
            await memoire.EcrireAsync(CleNoms, string.Join('|', _noms));
            await memoire.EcrireAsync(CleNuit, NuitDeLaCampagne.ToString());
            await memoire.EcrireAsync(CleCampagne, EtatCampagne.Ecrire());
            var reglages = ReglagesConteur.Depuis(IaUrl, IaModele, IaCle);
            _ouverture = await service.CommencerAsync(Noms, Graine ?? Random.Shared.Next(), reglages, NuitDeLaCampagne, campagne: EtatCampagne);
            OublierLesTelephones();
            _dernierGlas = new Note?[service.Nuit!.Fragment.Notes.Count];
            AccordEnCours = null;
            Derniers = [];
            Panneau = Panneau.Aucun;
            Ecran = Ecran.Prologue;
            Dire(Prologue);
        }
        catch (KerIsException e) { Erreur = e.Message; }
        finally { Occupe = false; Notifier(); }
    }

    public void ReecouterLePrologue() => Dire(Prologue);

    /// <summary>
    /// Ce que le conteur lit avant d'ouvrir la nuit : la légende à la première nuit, puis, aux nuits suivantes, le coffret qui s'ouvre
    /// (ou une phrase de rappel). L'histoire d'ouverture de la nuit vient juste après, au début de la marée.
    /// </summary>
    public IReadOnlyList<string> Prologue => Nuit is not { } n || n.Contenu.Numero == 1
        ? Nuit1.Prologue
        : Campagne.CoffretDe(n.Contenu.Numero) is { } c
            ? [$"Un coffret scellé attend sur la table : {c.Nom}.", c.Texte]
            : [$"{n.Contenu.Numeral}. Kêr-Is remonte encore, un peu autrement. Les habitants se souviennent d'autres choses, cette nuit…"];

    /// <summary>Le coffret qui s'ouvre cette nuit, s'il y en a un.</summary>
    public Coffret? CoffretDeLaNuit => Nuit is { } n ? Campagne.CoffretDe(n.Contenu.Numero) : null;

    /// <summary>Après le prologue, chaque joueur lit son vœu secret.</summary>
    public void OuvrirLaNuit()
    {
        if (Nuit is not { } n) return;
        IndexVoeu = -1;
        VoeuVisible = false;
        _voeuxLus.Clear();
        _voeuRattrape = null;
        Ecran = Ecran.Voeux;
        // La première nuit n'a pas de vœux : on entre tout de suite dans la nuit.
        if (!n.AvecVoeux) { IndexVoeu = n.Joueurs.Count; FinirLesVoeux(); }
        else AvancerVoeu();
        Notifier();
    }

    // ------------------------------------------------------------------ Les dons

    /// <summary>Le don d'un Sonneur, en une ligne : « Le Passeur : il connaît les ponts… ».</summary>
    public static string Don(Sonneur s) => $"{Dons.Titre(s.Don)} : {Dons.Texte(s.Don)}";

    /// <summary>Ce que voit le Veilleur : la prochaine carte de ressac. Rien pour les autres Sonneurs.</summary>
    public string? Vision(Sonneur s) => Nuit?.VisionDuVeilleur(s) is { } c
        ? $"Le Veilleur voit venir la mer : le prochain ressac sera « {c.Titre} ». {c.Texte}"
        : null;

    // ------------------------------------------------------------------ Les vœux

    /// <summary>La place du joueur à qui la tablette passe pour son vœu ; au-delà du dernier, la tablette attend les téléphones.</summary>
    public int IndexVoeu { get; private set; }
    public bool VoeuVisible { get; private set; }

    /// <summary>Le joueur qui lit son vœu sur la tablette : celui du tour de table, ou un joueur rattrapé dont le téléphone s'est tu.</summary>
    public Joueur? JoueurDuVoeu => Nuit is { } n && Ecran == Ecran.Voeux
        ? _voeuRattrape is { } r ? n.Joueurs[r] : IndexVoeu >= 0 && IndexVoeu < n.Joueurs.Count ? n.Joueurs[IndexVoeu] : null
        : null;

    /// <summary>Le rang du vœu affiché, compté à partir de 1.</summary>
    public int NumeroDuVoeu => (_voeuRattrape ?? IndexVoeu) + 1;

    public IReadOnlySet<int> VoeuxLus => _voeuxLus;

    /// <summary>Le tour de table de la tablette est fini : il ne reste que des vœux lus sur les téléphones.</summary>
    public bool TourDesVoeuxFini => Nuit is { } n && IndexVoeu >= n.Joueurs.Count && _voeuRattrape is null;

    /// <summary>Les joueurs dont la tablette attend le vœu : sur leur téléphone, ou sautés puis partis.</summary>
    public IReadOnlyList<int> VoeuxEnAttente => Nuit is { } n && Ecran == Ecran.Voeux
        ? Enumerable.Range(0, n.Joueurs.Count).Where(j => !_voeuxLus.Contains(j) && j != _voeuRattrape && (_relies.Contains(j) || j < IndexVoeu)).ToList()
        : [];

    public void VoirVoeu() { VoeuVisible = true; Notifier(); }

    public void VoeuSuivant()
    {
        if (Nuit is not { } n || Ecran != Ecran.Voeux) return;
        VoeuVisible = false;
        if (_voeuRattrape is { } r)
        {
            _voeuxLus.Add(r);
            _voeuRattrape = null;
            VerifierLesVoeux();
        }
        else if (IndexVoeu < n.Joueurs.Count)
        {
            _voeuxLus.Add(IndexVoeu);
            AvancerVoeu();
        }
        Notifier();
    }

    /// <summary>Un téléphone dit que son joueur a lu son vœu.</summary>
    public void MarquerVoeuLu(int joueur)
    {
        if (Nuit is not { } n || Ecran != Ecran.Voeux || joueur < 0 || joueur >= n.Joueurs.Count || !_voeuxLus.Add(joueur)) return;
        VerifierLesVoeux();
        Notifier();
    }

    /// <summary>Un téléphone ne répond plus : son joueur lit son vœu sur la tablette.</summary>
    public void LireVoeuSurLaTablette(int joueur)
    {
        if (!TourDesVoeuxFini || !VoeuxEnAttente.Contains(joueur)) return;
        _voeuRattrape = joueur;
        VoeuVisible = false;
        Notifier();
    }

    /// <summary>La table n'attend plus les téléphones : la nuit commence.</summary>
    public void ContinuerSansAttendre()
    {
        if (!TourDesVoeuxFini || Ecran != Ecran.Voeux) return;
        FinirLesVoeux();
        Notifier();
    }

    /// <summary>La tablette passe au joueur suivant qui n'a ni téléphone relié ni vœu déjà lu.</summary>
    private void AvancerVoeu()
    {
        var n = Nuit!;
        do IndexVoeu++;
        while (IndexVoeu < n.Joueurs.Count && (_relies.Contains(IndexVoeu) || _voeuxLus.Contains(IndexVoeu)));
        VerifierLesVoeux();
    }

    private void VerifierLesVoeux()
    {
        if (Nuit is { } n && Ecran == Ecran.Voeux && TourDesVoeuxFini && Enumerable.Range(0, n.Joueurs.Count).All(_voeuxLus.Contains))
            FinirLesVoeux();
    }

    private void FinirLesVoeux()
    {
        VoeuVisible = false;
        _voeuRattrape = null;
        Derniers = _ouverture;
        Dire(_ouverture.Select(l => l.Texte));
        Suivre();
    }

    // ------------------------------------------------------------------ Les murmures

    public bool MurmureVisible { get; private set; }

    public void VoirMurmure() { MurmureVisible = true; Notifier(); }

    public Task GarderMurmureAsync() => Faire(() => service.RecevoirMurmureAsync(garder: true), parler: false);

    public Task DireMurmureAsync() => Faire(() => service.RecevoirMurmureAsync(garder: false));

    /// <summary>Le pacte qu'Ahès propose, en secret, au Sonneur qui lit son murmure. Il faut y répondre avant le murmure.</summary>
    public Pacte? PacteDuMurmure => Nuit is { SonneurDuMurmure: { } s } n && MurmureVisible ? n.PacteEnAttente(s) : null;

    /// <summary>Ce qu'Ahès a soufflé à celui qui vient de signer : il le lit, seul, avant de passer la tablette.</summary>
    public string? SecretDuPacte { get; private set; }

    public void RepondreAuPacte(bool signer)
    {
        if (Nuit is not { SonneurDuMurmure: { } s } n || n.PacteEnAttente(s) is null) return;
        try
        {
            service.RepondreAuPacte(s.Numero, signer);
            SecretDuPacte = signer ? n.PacteDe(s)!.Secret : null;
        }
        catch (KerIsException e) { Erreur = e.Message; }
        Notifier();
    }

    /// <summary>Un joueur répond au pacte depuis son téléphone : la tablette n'en montre rien.</summary>
    public string? RepondreAuPacteDuTelephone(int joueur, bool signer)
    {
        if (Nuit is not { } n || SonneurDuJoueur(joueur) is not { } s || n.PacteEnAttente(s) is null) return null;
        try { service.RepondreAuPacte(s.Numero, signer); }
        catch (KerIsException e) { return e.Message; }
        Notifier();
        return signer ? n.PacteDe(s)!.Secret : null;
    }

    /// <summary>Le murmure s'affiche sur le téléphone de son Sonneur, sauf si la tablette l'a repris.</summary>
    public bool MurmureSurTelephone => Nuit is { SonneurDuMurmure: { } s } n && SonneurRelie(s) && _murmureRepris != (n.Maree, n.MurmureCourant);

    /// <summary>Le téléphone tarde : la tablette reprend ce murmure.</summary>
    public void ReprendreLeMurmure()
    {
        if (Nuit is { SonneurDuMurmure: not null } n) _murmureRepris = (n.Maree, n.MurmureCourant);
        Notifier();
    }

    /// <summary>Un joueur garde ou dit son murmure depuis son téléphone.</summary>
    public async Task RecevoirMurmureDuTelephoneAsync(int joueur, bool garder)
    {
        await AttendreLibreAsync();
        if (!MurmureSurTelephone || SonneurDuJoueur(joueur) is not { } s || Nuit?.SonneurDuMurmure?.Numero != s.Numero) return;
        await Faire(() => service.RecevoirMurmureAsync(garder), parler: !garder);
    }

    // ------------------------------------------------------------------ Le Pas, choisi en secret

    /// <summary>
    /// Le Sonneur qui a la tablette pour choisir, dans l'ordre de la marée. Les Sonneurs qui choisissent sur leur téléphone
    /// ne passent pas par la tablette. Celui qui tient la tablette la garde jusqu'à ce qu'il valide.
    /// </summary>
    public Sonneur? SonneurQuiChoisit
    {
        get
        {
            if (Nuit is not { Phase: Phase.Pas } n) return null;
            if (Ecran == Ecran.PasChoix && _sonneurALaTablette is { } k && !n.AChoisi(k)) return n.SonneurDe(k);
            return n.OrdreDeMaree().FirstOrDefault(s => !n.AChoisi(s.Numero) && !ChoisitSurTelephone(s));
        }
    }

    public int SecondesRestantes { get; private set; }

    /// <summary>Qui fait quoi dans ce Sonneur : seul, ou le Pas et l'Oreille d'un duo. Sur les téléphones, chacun voit le même plan sur le sien.</summary>
    public string Roles(Sonneur s, bool telephone = false)
    {
        var n = Nuit!;
        var tient = telephone ? "" : "il tient la tablette, ";
        return n.OreilleDe(s) is { } oreille
            ? $"{n.PasDe(s).Nom} est le Pas : {tient}choisit où aller, que fouiller, quoi ancrer. {oreille.Nom} est l'Oreille : qui écouter, à qui parler, qui convaincre."
            : $"{s.Nom} choisit seul ses pas.";
    }

    public void PretAChoisir()
    {
        if (SonneurQuiChoisit is not { } s) return;
        _sonneurALaTablette = s.Numero;
        SecondesRestantes = DureeDuSablier;
        Erreur = null;
        Ecran = Ecran.PasChoix;
        Notifier();
    }

    public int SoufflesRestants(Sonneur s) => s.Souffles - Nuit!.SoufflesPrevus(s.Numero);

    public string LieuPrevu(Sonneur s) => Nuit!.LieuDe(Nuit.LieuPrevu(s.Numero)).Nom;

    public IReadOnlyList<PasPrevu> Plan(Sonneur s) => Nuit!.PlanDe(s.Numero).Select((a, i) => new PasPrevu(i, Libelle(a), Nuit.CoutPrevu(s.Numero, i))).ToList();

    /// <summary>Le prix d'une marche pour le Sonneur qui choisit : 0 si c'est la marche offerte du Passeur.</summary>
    public int CoutDeMarche(Sonneur s) => Nuit!.CoutDe(s.Numero, TypeAction.Marcher);

    public string Libelle(ActionPrevue a)
    {
        var n = Nuit!;
        string Qui() => n.HabitantDe(a.Cible).Nom;
        return a.Type switch
        {
            TypeAction.Marcher => $"Marcher jusqu'{Grammaire.A(n.LieuDe(a.Cible).Nom)}",
            TypeAction.Parler => $"Parler {Grammaire.A(Qui())}",
            TypeAction.Convaincre => $"Convaincre {Grammaire.Dans(Qui())} aux dés",
            TypeAction.Ancrer => a.Souvenir >= 0 ? $"Ancrer le {Rang(a.Souvenir)} souvenir {Grammaire.De(Qui())}" : $"Ancrer un souvenir {Grammaire.De(Qui())}",
            TypeAction.Fouiller => "Fouiller la grève",
            TypeAction.Plonger => "Plonger dans la ville engloutie",
            TypeAction.Remonter => "Remonter à la surface",
            TypeAction.Repecher => $"Repêcher un souvenir {Grammaire.De(Qui())}",
            TypeAction.Aider => $"Aider {n.SonneurDe(int.Parse(a.Cible)).Nom}",
            TypeAction.PoserCle => $"Poser {Cles.Nom(Cles.Depuis(a.Cible)!.Value)}",
            _ => $"L'Oreille écoute {Grammaire.Dans(Qui())}",
        };
    }

    public bool PeutMarcherVers(Lieu l) => SonneurQuiChoisit is { } s && Ecran == Ecran.PasChoix && PeutMarcherVers(l, s);

    public bool PeutMarcherVers(Lieu l, Sonneur s) =>
        !l.Englouti && Nuit!.LieuPrevu(s.Numero) != l.Id && !Nuit.SousLeauPrevu(s.Numero) && SoufflesRestants(s) >= CoutDeMarche(s);

    public bool PeutFouiller => SonneurQuiChoisit is { } s && Ecran == Ecran.PasChoix && PeutFouillerPour(s);

    public bool PeutFouillerPour(Sonneur s) => SoufflesRestants(s) >= 1 && !s.Revenant && !Nuit!.SousLeauPrevu(s.Numero);

    /// <summary>Où en est le Sonneur, s'il n'est pas un simple vivant à la surface : sous l'eau avec son Air, ou Revenant.</summary>
    public string? EtatDe(Sonneur s)
    {
        var n = Nuit!;
        if (s.Revenant) return $"{s.Nom} est un Revenant : il marche et repêche les souvenirs perdus, mais ne parle plus aux vivants. L'Appel le rappellera.";
        if (n.SousLeauPrevu(s.Numero)) return $"Sous l'eau, {s.Air} Air : un de moins à chaque marée. À zéro, on devient un Revenant.";
        return n.AvecPlongee ? $"{s.Air} Air pour plonger." : null;
    }

    /// <summary>Les actions du Sonneur qui ne visent pas un habitant : plonger, remonter, aider, poser une clé.</summary>
    public IReadOnlyList<OptionAction> AutresOptions(Sonneur s)
    {
        var n = Nuit!;
        var reste = SoufflesRestants(s);
        var sous = n.SousLeauPrevu(s.Numero);
        var lieu = n.LieuDe(n.LieuPrevu(s.Numero));
        var options = new List<OptionAction>();
        if (n.AvecPlongee && !s.Revenant)
        {
            if (sous) options.Add(new(TypeAction.Remonter, "", "Remonter à la surface", 1, reste >= 1));
            else if (lieu.Eau > 0) options.Add(new(TypeAction.Plonger, "", $"Plonger {Grammaire.De(lieu.Nom)}, 1 Air par marée sous l'eau", 2, reste >= 2 && s.Air > 0));
            foreach (var autre in n.Sonneurs.Where(x => x != s && x.LieuId == s.LieuId && !x.Revenant))
                options.Add(new(TypeAction.Aider, autre.Numero.ToString(),
                    autre.SousLeau ? $"Aider {autre.Nom} : 2 Air" : $"Aider {autre.Nom} : 1 souffle à la prochaine marée", 1, reste >= 1));
        }
        if (n.AvecCles && !sous && !s.Revenant)
            foreach (var c in Cles.Toutes.Where(n.CleDisponible))
            {
                var deja = n.PlanDe(s.Numero).Any(a => a.Type == TypeAction.PoserCle && a.Cible == Cles.Id(c));
                var ici = c switch { Cle.Ecluse => lieu.Id is "ecluse" or "port", Cle.Porte => lieu.Eau > 0, _ => true };
                options.Add(new(TypeAction.PoserCle, Cles.Id(c), $"Poser {Cles.Nom(c)} : {Cles.Texte(c)}", 1, ici && !deja && reste >= 1));
            }
        return options;
    }

    /// <summary>Les actions possibles sur un habitant pour le Sonneur qui choisit, selon là où il sera et ce qu'il lui reste.</summary>
    public IReadOnlyList<OptionAction> OptionsPour(Habitant h) =>
        SonneurQuiChoisit is { } s && Ecran == Ecran.PasChoix ? OptionsPour(h, s) : [];

    public IReadOnlyList<OptionAction> OptionsPour(Habitant h, Sonneur s)
    {
        var n = Nuit!;
        var reste = SoufflesRestants(s);
        var options = new List<OptionAction>();
        var sous = n.SousLeauPrevu(s.Numero);
        // Sous l'eau ou en Revenant, on ne parle plus aux vivants : on repêche ce que la mer leur a pris, où qu'ils soient.
        if (n.AvecPlongee && (sous || s.Revenant))
        {
            if (h.Souvenirs.Any(x => x.Etat == EtatSouvenir.Oublie))
                options.Add(new(TypeAction.Repecher, h.Id, "Repêcher un souvenir perdu", 1, reste >= 1));
            return options;
        }
        if (n.EstDuo(s) && h.LieuId == s.LieuId && h.Mefiance > 0 && n.PlanDe(s.Numero).All(a => a.Type != TypeAction.Ecouter))
            options.Add(new(TypeAction.Ecouter, h.Id, "Écouter (l'Oreille, gratuit)", 0, true));
        if (h.LieuId != n.LieuPrevu(s.Numero) || h.Restants == 0) return options;
        options.Add(new(TypeAction.Parler, h.Id, "Parler", 1, reste >= 1));
        var des = n.DesPour(h);
        var requis = Nuit.SuccesRequis(h);
        options.Add(new(TypeAction.Convaincre, h.Id, $"Convaincre : {des} dé{S(des)}, {requis} succès", 2, reste >= 2));
        // Une perle par souvenir encore menacé : on choisit lequel protéger, du plus ancien (1er) au plus récent (5e).
        // La Brodeuse peut ancrer sans perle une fois par nuit : son fil suffit.
        var fil = n.FilDisponible(s.Numero);
        foreach (var souvenir in h.Souvenirs.Where(x => x.Etat == EtatSouvenir.Present))
        {
            var dejaPrevu = n.PlanDe(s.Numero).Any(a => a.Type == TypeAction.Ancrer && a.Cible == h.Id && a.Souvenir == souvenir.Index);
            options.Add(new(TypeAction.Ancrer, h.Id, $"Ancrer le {Rang(souvenir.Index)}", 1, !dejaPrevu && reste >= 1 && (n.Perles > 0 || fil), souvenir.Index));
        }
        return options;
    }

    /// <summary>« 1er », « 2e »… : la place d'un souvenir, du plus ancien au plus récent.</summary>
    public static string Rang(int index) => index == 0 ? "1er" : $"{index + 1}e";

    public void Prevoir(TypeAction type, string cible = "", int souvenir = -1)
    {
        if (SonneurQuiChoisit is not { } s) return;
        try { service.Prevoir(s.Numero, type, cible, souvenir); Erreur = null; }
        catch (KerIsException e) { Erreur = e.Message; }
        Notifier();
    }

    public void Retirer(int index)
    {
        if (SonneurQuiChoisit is not { } s) return;
        try { service.Retirer(s.Numero, index); Erreur = null; }
        catch (KerIsException e) { Erreur = e.Message; }
        Notifier();
    }

    public async Task ValiderMesPasAsync()
    {
        if (SonneurQuiChoisit is not { } s) return;
        await Faire(() => service.ChoisirEnSecretAsync(s.Numero), parler: false, montrer: false);
    }

    /// <summary>Une seconde de sablier. À zéro, les pas prévus sont validés tels quels.</summary>
    public async Task TicAsync()
    {
        if (Ecran == Ecran.DernierMot && !Occupe)
        {
            SecondesDuMot = Math.Max(0, SecondesDuMot - 1);
            if (SecondesDuMot == 0) await LaisserPartirAsync();
            else Notifier();
            return;
        }
        if (Ecran != Ecran.PasChoix || Occupe) return;
        SecondesRestantes = Math.Max(0, SecondesRestantes - 1);
        if (SecondesRestantes == 0) await ValiderMesPasAsync();
        else Notifier();
    }

    /// <summary>Tout le plan secret d'un Sonneur, tel que le montre l'écran du choix, sur la tablette comme sur un téléphone.</summary>
    public PasVue VuePas(Sonneur s, bool telephone = false)
    {
        var n = Nuit!;
        var prevu = n.LieuPrevu(s.Numero);
        var lieux = n.Lieux.OrderByDescending(l => l.Altitude).Select(l => new LieuVue(
            l.Id, l.Nom, l.Eau, l.Englouti, l.Id == prevu, l.Id == s.LieuId, PeutMarcherVers(l, s),
            n.Sonneurs.Where(x => x.LieuId == l.Id).Select(x => x.Nom).ToList(),
            n.Habitants.Where(h => h.LieuId == l.Id)
                .Select(h => new HabitantVue(h.Id, h.Nom, h.Metier, h.Mefiance, h.Restants, OptionsPour(h, s))).ToList(), l.Altitude)).ToList();
        return new PasVue(s.Numero, s.Nom, n.EstDuo(s), Roles(s, telephone), s.Souffles, SoufflesRestants(s), n.AChoisi(s.Numero),
            n.LieuDe(s.LieuId).Nom, LieuPrevu(s), lieux, Plan(s), PeutFouillerPour(s), Don(s), Vision(s), CoutDeMarche(s) == 0, n.Maree,
            AutresOptions(s), EtatDe(s));
    }

    // ------------------------------------------------------------------ Le Pas sur les téléphones

    /// <summary>Le sablier partagé des téléphones : 90 secondes pour tous ceux qui choisissent sur leur téléphone.</summary>
    public int SecondesTelephones { get; private set; }

    /// <summary>Ce Sonneur choisit sur le téléphone d'un de ses joueurs, sauf si la tablette l'a repris ou le tient déjà.</summary>
    public bool ChoisitSurTelephone(Sonneur s) =>
        SonneurRelie(s) && !_pasRepris.Contains(s.Numero) && !(Ecran == Ecran.PasChoix && _sonneurALaTablette == s.Numero);

    public IReadOnlyList<Sonneur> SonneursSurTelephone =>
        Nuit is { Phase: Phase.Pas } n ? n.OrdreDeMaree().Where(ChoisitSurTelephone).ToList() : [];

    /// <summary>Les Sonneurs qui choisissent encore sur leur téléphone.</summary>
    public IReadOnlyList<Sonneur> TelephonesEnAttente =>
        Nuit is { Phase: Phase.Pas } n ? SonneursSurTelephone.Where(s => !n.AChoisi(s.Numero)).ToList() : [];

    /// <summary>Le téléphone d'un Sonneur se tait : la tablette le reprend dans son tour, avec ce qu'il avait déjà prévu.</summary>
    public void ReprendreLePas(int sonneur)
    {
        if (Nuit is { Phase: Phase.Pas }) _pasRepris.Add(sonneur);
        Notifier();
    }

    public string? PrevoirPour(Sonneur s, TypeAction type, string cible, int souvenir = -1)
    {
        if (!ChoisitSurTelephone(s) || Nuit!.AChoisi(s.Numero)) return "Ce n'est plus le moment de choisir.";
        try { service.Prevoir(s.Numero, type, cible, souvenir); }
        catch (KerIsException e) { return e.Message; }
        Notifier();
        return null;
    }

    public string? RetirerPour(Sonneur s, int index)
    {
        if (!ChoisitSurTelephone(s) || Nuit!.AChoisi(s.Numero)) return "Ce n'est plus le moment de choisir.";
        try { service.Retirer(s.Numero, index); }
        catch (KerIsException e) { return e.Message; }
        Notifier();
        return null;
    }

    public async Task<string?> ValiderPourAsync(Sonneur s)
    {
        if (!ChoisitSurTelephone(s)) return "Ce n'est plus le moment de choisir.";
        if (Nuit!.AChoisi(s.Numero)) return null;
        await AttendreLibreAsync();
        await Faire(() => service.ChoisirEnSecretAsync(s.Numero), parler: false, montrer: false);
        return null;
    }

    /// <summary>Une seconde du sablier des téléphones. À zéro, les pas prévus sur les téléphones sont validés tels quels.</summary>
    public async Task TicTelephonesAsync()
    {
        if (Nuit is not { Phase: Phase.Pas } || Ecran is not (Ecran.PasPassage or Ecran.PasChoix)) return;
        if (TelephonesEnAttente.Count == 0 || SecondesTelephones == 0) return;
        SecondesTelephones--;
        if (SecondesTelephones > 0) { Notifier(); return; }
        await AttendreLibreAsync();
        await Faire(async () =>
        {
            var lignes = new List<LigneDeRecit>();
            foreach (var s in TelephonesEnAttente) lignes.AddRange(await service.ChoisirEnSecretAsync(s.Numero));
            return (IReadOnlyList<LigneDeRecit>)lignes;
        }, parler: false, montrer: false);
    }

    // ------------------------------------------------------------------ Le dévoilement

    /// <summary>Faux tant que la table n'a pas encore touché « Dévoiler ».</summary>
    public bool Devoile { get; private set; }

    public async Task DevoilerAsync()
    {
        if (Ecran != Ecran.Devoilement || Devoile) return;
        await Faire(() => service.DevoilerAsync(), apres: () => { Devoile = true; Ecran = Ecran.Devoilement; });
    }

    public void MonterAuClocher()
    {
        Suivre();
        Notifier();
    }

    // ------------------------------------------------------------------ Le glas

    /// <summary>Vrai si un Sonneur offre encore cette note à ce glas.</summary>
    public bool NoteOfferte(Note note) => Nuit is { } n && n.Sonneurs.Any(s => s.NoteDeNaissance == note && !s.NoteOfferteJouee);

    public string Suite => Nuit is { } n && n.Suite.Count > 0 ? Notes.Partition(n.Suite) : "";

    public Task JouerNoteAsync(Note note)
    {
        if (!ModeAccord) return Faire(() => service.JouerNoteAsync(note));
        // En mode accord, la première cloche touchée attend la seconde : les deux sonnent ensemble.
        if (AccordEnCours is not { } premiere || premiere == note)
        {
            AccordEnCours = AccordEnCours == note ? null : note;
            Notifier();
            return Task.CompletedTask;
        }
        AccordEnCours = null;
        ModeAccord = false;
        return Faire(() => service.JouerAccordAsync(premiere, note));
    }

    /// <summary>Le prochain coup de cloche sera un accord : deux cloches touchées l'une après l'autre sonnent ensemble.</summary>
    public bool ModeAccord { get; private set; }

    /// <summary>La première cloche de l'accord, qui attend la seconde.</summary>
    public Note? AccordEnCours { get; private set; }

    public void BasculerAccord()
    {
        ModeAccord = !ModeAccord && Nuit is { AvecAccords: true, Phase: Phase.Glas };
        AccordEnCours = null;
        Notifier();
    }

    /// <summary>La partition du fragment telle que la table la voit : les places, et un trait d'union où deux notes se frappent ensemble.</summary>
    public string FormeDuFragment => Nuit is { } n
        ? string.Join(" ", n.Fragment.Frappes.Select(f => f.Count == 2 ? "○+○" : "○"))
        : "";

    public Task LaisserMonterAsync() => Faire(() => service.LaisserMonterLaMareeAsync());

    public bool ComposeurOuvert { get; private set; }
    public IReadOnlyList<Note?> DernierGlas => _dernierGlas;
    public bool DernierGlasPret => _dernierGlas.All(n => n is not null);

    public void OuvrirComposeur() { ComposeurOuvert = Nuit?.DernierGlasPossible == true; Notifier(); }

    public void FermerComposeur() { ComposeurOuvert = false; Notifier(); }

    public void ComposerNote(int place, Note note)
    {
        if (place >= 0 && place < _dernierGlas.Length) _dernierGlas[place] = _dernierGlas[place] == note ? null : note;
        Notifier();
    }

    public async Task TenterLeDernierGlasAsync()
    {
        if (!DernierGlasPret) { Erreur = $"Choisissez les {(_dernierGlas.Length == 5 ? "cinq" : _dernierGlas.Length == 7 ? "sept" : _dernierGlas.Length.ToString())} notes avant de sonner."; Notifier(); return; }
        var notes = _dernierGlas.Select(n => n!.Value).ToList();
        ComposeurOuvert = false;
        await Faire(() => service.TenterLeDernierGlasAsync(notes));
    }

    // ------------------------------------------------------------------ Le dernier mot

    public DernierMot? DernierMot => Nuit?.DernierMotEnCours;

    /// <summary>Les secondes qui restent pour poser une perle. À zéro, le souvenir part.</summary>
    public int SecondesDuMot { get; private set; }

    public Task SauverLeDernierMotAsync() => Faire(() => service.RepondreAuDernierMotAsync(sauver: true));

    public Task LaisserPartirAsync() => Faire(() => service.RepondreAuDernierMotAsync(sauver: false));

    // ------------------------------------------------------------------ Les signes sous l'encre

    public Signe? SigneLu { get; private set; }
    public string? SecretLu { get; private set; }

    /// <summary>Signes que la table peut encore lire : un par grève fouillée.</summary>
    public int Lectures => Nuit?.LecturesDeSignes ?? 0;

    /// <summary>
    /// On peut lire un signe quand la table a fouillé la grève (une lecture par fouille), sauf pendant un choix secret ou un murmure affiché.
    /// </summary>
    public bool SignesPossibles => Nuit is { Finie: false } && Lectures > 0
                                   && Ecran is Ecran.Murmure or Ecran.PasPassage or Ecran.Devoilement or Ecran.Glas && !MurmureVisible;

    public void LireSigne(Signe signe)
    {
        try
        {
            SecretLu = service.LireSigne(signe);
            SigneLu = signe;
            Erreur = null;
        }
        catch (KerIsException e) { Erreur = e.Message; }
        Notifier();
    }

    public async Task DireLeSecretAsync()
    {
        if (SecretLu is not { } texte) return;
        SecretLu = null;
        SigneLu = null;
        Panneau = Panneau.Aucun;
        await Faire(() => service.DireALaTableAsync(texte), apres: () => { });
    }

    public void GarderLeSecret()
    {
        SecretLu = null;
        SigneLu = null;
        Panneau = Panneau.Aucun;
        Notifier();
    }

    /// <summary>
    /// Sur un téléphone, on lit les signes à tout moment de la nuit après les vœux, l'écran est à soi ;
    /// il faut toujours une carte gagnée en fouillant la grève, et les lectures sont celles de toute la table.
    /// </summary>
    public bool SignesPossiblesAuxTelephones =>
        Nuit is { Finie: false } && Lectures > 0 && Ecran is Ecran.Murmure or Ecran.PasPassage or Ecran.PasChoix or Ecran.Devoilement or Ecran.Glas;

    /// <summary>Ce que cache un signe, lu sur un téléphone : seul ce téléphone le voit.</summary>
    public (string? Texte, string? Erreur) LireSignePour(Signe signe)
    {
        if (Lectures == 0) return (null, "Aucune carte à lire : fouillez d'abord la grève pendant le Pas.");
        if (!SignesPossiblesAuxTelephones) return (null, "On lit les signes pendant les murmures, les pas, le dévoilement ou le glas.");
        try { var texte = service.LireSigne(signe); Notifier(); return (texte, null); }
        catch (KerIsException e) { return (null, e.Message); }
    }

    /// <summary>Un joueur dit à la table le secret lu sur son téléphone : il entre au journal, le conteur le lit.</summary>
    public async Task PartagerSecretAsync(string texte)
    {
        await AttendreLibreAsync();
        var murmureVisible = MurmureVisible;
        await Faire(() => service.DireALaTableAsync(texte), apres: () => MurmureVisible = murmureVisible);
    }

    // ------------------------------------------------------------------ Panneaux

    public void Ouvrir(Panneau panneau)
    {
        Panneau = Panneau == panneau ? Panneau.Aucun : panneau;
        SecretLu = null;
        SigneLu = null;
        Notifier();
    }

    public void OuvrirRegles(bool detaillees)
    {
        Panneau = Panneau.Regles;
        ReglesDetaillees = detaillees;
        Notifier();
    }

    public void Fermer()
    {
        Panneau = Panneau.Aucun;
        SecretLu = null;
        SigneLu = null;
        Notifier();
    }

    public void EffacerErreur() { Erreur = null; Notifier(); }

    // ------------------------------------------------------------------ Fin

    public bool Gagnee => Nuit?.Phase == Phase.Gagnee;

    public string FinTitre => Gagnee ? "La mer recule." : "Kêr-Is redescend sous la mer.";

    public string FinTexte
    {
        get
        {
            if (Nuit is not { } n) return "";
            var total = n.Fragment.Notes.Count;
            if (Gagnee)
            {
                if (n.Contenu.Numero == Campagne.Finale)
                    return $"Le Chant de Kêr-Is roule sur la baie, sept notes, deux accords. La mer recule, recule… et la ville reste. Kêr-Is est sauvée. La campagne est finie : {EtatCampagne.Gagner(Campagne.Finale).Gagnees.Count} nuits gagnées sur {Campagne.NombreDeNuits}.";
                var suite = Campagne.CoffretDe(n.Contenu.Numero + 1) is { } c ? $" La prochaine nuit, on ouvre {Grammaire.Dans(c.Nom)} : {c.Regle}." : "";
                return $"Vous avez sonné le fragment à la marée {n.Maree}. Kêr-Is respire jusqu'à la prochaine nuit, et la finale gardera une note de plus pour vous.{suite}";
            }
            var t = n.NotesRetrouvees.Count;
            return $"La marée a atteint 8 avec {t} note{S(t)} sur {total}. Vous pouvez rejouer la nuit : les souvenirs seront les mêmes, la mer, la Bascule et les vœux changeront. " +
                   (n.Contenu.Numero < Campagne.NombreDeNuits ? $"Ou continuer la campagne, en laissant {Grammaire.Dans(n.Faubourg.Nom)} à la mer pour toujours : ses habitants y perdront des souvenirs à chaque nuit." : "");
        }
    }

    public IReadOnlyList<VoeuDevoile> Voeux => Nuit is { AvecVoeux: true } n ? n.Joueurs.Select(j => new VoeuDevoile(j.Nom, j.Voeu.Texte, j.Accompli)).ToList() : [];

    /// <summary>Les pactes d'Ahès, dévoilés à la fin : qui avait signé, et si la mer a donné à Ahès ses deux notes.</summary>
    public IReadOnlyList<string> PactesDevoiles => Nuit is { Finie: true } n
        ? n.Pactes.Select(p => p.Signe switch
        {
            true => n.PacteTenu(p)
                ? $"{p.Sonneur.Nom} avait signé le pacte d'Ahès… et la mer a pris {n.NotesOubliees} notes du Chant. Ahès a eu ce qu'elle voulait."
                : $"{p.Sonneur.Nom} avait signé le pacte d'Ahès, mais la mer n'a pris que {n.NotesOubliees} note{S(n.NotesOubliees)} du Chant. Ahès repart les mains vides.",
            false => $"Ahès avait proposé un pacte à {p.Sonneur.Nom}, qui a refusé.",
            _ => $"Ahès avait proposé un pacte à {p.Sonneur.Nom}, resté sans réponse.",
        }).ToList()
        : [];

    /// <summary>Après une nuit perdue, on peut continuer la campagne : le faubourg de la nuit reste à la mer.</summary>
    public bool PeutContinuerApresDefaite => Nuit is { Phase: Phase.Perdue } n && n.Contenu.Numero < Campagne.NombreDeNuits;

    /// <summary>
    /// Retour à l'accueil. Une nuit gagnée entre dans la campagne et fait passer à la suivante ; une nuit perdue se rejoue,
    /// sauf si la table choisit de continuer (<see cref="ContinuerLaCampagneAsync"/>).
    /// </summary>
    public void Rejouer()
    {
        if (Gagnee && Nuit is { } n)
        {
            EtatCampagne = EtatCampagne.Gagner(n.Contenu.Numero);
            if (NuitDeLaCampagne < Campagne.NombreDeNuits) NuitDeLaCampagne++;
            _ = Memoriser();
        }
        RevenirALAccueil();
    }

    /// <summary>La nuit est perdue, et la table continue : le faubourg de la nuit passe sur sa face noyée pour toute la campagne.</summary>
    public async Task ContinuerLaCampagneAsync()
    {
        if (!PeutContinuerApresDefaite || Nuit is not { } n) return;
        EtatCampagne = EtatCampagne.Noyer(n.Faubourg.Id);
        NuitDeLaCampagne++;
        await Memoriser();
        RevenirALAccueil();
    }

    private async Task Memoriser()
    {
        await memoire.EcrireAsync(CleCampagne, EtatCampagne.Ecrire());
        await memoire.EcrireAsync(CleNuit, NuitDeLaCampagne.ToString());
    }

    private void RevenirALAccueil()
    {
        _parole?.Cancel();
        OublierLesTelephones();
        Derniers = [];
        Erreur = null;
        Panneau = Panneau.Aucun;
        ComposeurOuvert = false;
        ModeAccord = false;
        AccordEnCours = null;
        Ecran = Ecran.Accueil;
        Notifier();
    }

    // ------------------------------------------------------------------ Les téléphones reliés

    /// <summary>Les joueurs, par place autour de la table, dont le téléphone est relié en ce moment.</summary>
    public IReadOnlySet<int> JoueursRelies => _relies;

    public bool JoueurRelie(int joueur) => _relies.Contains(joueur);

    /// <summary>La salle annonce les places tenues par un téléphone présent.</summary>
    public void DefinirJoueursRelies(IEnumerable<int> joueurs)
    {
        var nouveaux = joueurs.Where(j => j is >= 0 and < Nuit.JoueursMax).ToHashSet();
        if (nouveaux.SetEquals(_relies)) return;
        _relies.Clear();
        _relies.UnionWith(nouveaux);
        if (Ecran is Ecran.PasPassage or Ecran.PasChoix && SecondesTelephones == 0 && TelephonesEnAttente.Count > 0)
            SecondesTelephones = SecondesDuSablier;
        Notifier();
    }

    /// <summary>Le Sonneur que fait vivre le joueur assis à cette place.</summary>
    public Sonneur? SonneurDuJoueur(int joueur) =>
        Nuit is { } n && joueur >= 0 && joueur < n.Joueurs.Count ? n.SonneurDe(n.Joueurs[joueur].Sonneur) : null;

    /// <summary>Vrai si au moins un joueur de ce Sonneur a son téléphone relié.</summary>
    public bool SonneurRelie(Sonneur s) =>
        Nuit is { } n && Enumerable.Range(0, n.Joueurs.Count).Any(j => n.Joueurs[j].Sonneur == s.Numero && _relies.Contains(j));

    /// <summary>Un joueur donne son prénom depuis son téléphone, avant que la nuit commence.</summary>
    public void NommerDepuisTelephone(int joueur, string? nom)
    {
        if (Ecran != Ecran.Accueil || joueur < 0 || joueur >= NombreDeJoueurs) return;
        var propre = (nom ?? "").Trim();
        Nommer(joueur, propre.Length > 16 ? propre[..16] : propre);
        Notifier();
    }

    private void OublierLesTelephones()
    {
        _voeuxLus.Clear();
        _pasRepris.Clear();
        _murmureRepris = null;
        _voeuRattrape = null;
        _sonneurALaTablette = null;
        SecondesTelephones = 0;
    }

    /// <summary>Un téléphone attend que le conteur ait fini avant de jouer, pour ne jamais perdre sa commande.</summary>
    private async Task AttendreLibreAsync()
    {
        for (var i = 0; Occupe && i < 1200; i++) await Task.Delay(50);
    }

    // ------------------------------------------------------------------ Mécanique

    private async Task Faire(Func<Task<IReadOnlyList<LigneDeRecit>>> action, bool parler = true, bool montrer = true, Action? apres = null)
    {
        if (Occupe) return;
        Occupe = true;
        Erreur = null;
        try
        {
            var lignes = await action();
            if (montrer && lignes.Count > 0) Derniers = lignes;
            MurmureVisible = false;
            SecretDuPacte = null;
            if (apres is not null) apres();
            else Suivre();
            if (parler) Dire(lignes.Select(l => l.Texte));
        }
        catch (KerIsException e) { Erreur = e.Message; }
        catch (Exception e) when (e is not OperationCanceledException) { Erreur = $"Un souci inattendu : {e.Message}"; }
        finally
        {
            Occupe = false;
            Notifier();
        }
    }

    /// <summary>L'écran suit la phase du moteur.</summary>
    private void Suivre()
    {
        if (Nuit is not { } n) { Ecran = Ecran.Accueil; return; }
        var avant = Ecran;
        Ecran = n.Phase switch
        {
            Phase.Murmures => Ecran.Murmure,
            Phase.Pas => n.TousOntChoisi ? Ecran.Devoilement
                : avant == Ecran.PasChoix && _sonneurALaTablette is { } k && !n.AChoisi(k) ? Ecran.PasChoix
                : Ecran.PasPassage,
            Phase.Glas => Ecran.Glas,
            Phase.DernierMot => Ecran.DernierMot,
            Phase.Gagnee or Phase.Perdue => Ecran.Fin,
            _ => Ecran.Accueil,
        };
        if (Ecran == Ecran.Devoilement && avant != Ecran.Devoilement) Devoile = false;
        if (Ecran == Ecran.DernierMot && avant != Ecran.DernierMot) SecondesDuMot = SecondesDuDernierMot;
        if (Ecran is Ecran.PasPassage or Ecran.PasChoix && avant is not (Ecran.PasPassage or Ecran.PasChoix))
        {
            // Une nouvelle marée de pas : les téléphones retrouvent leur sablier, la tablette rend ce qu'elle avait repris.
            _pasRepris.Clear();
            _sonneurALaTablette = null;
            SecondesTelephones = SecondesDuSablier;
        }
        if (Ecran != Ecran.Glas) { ComposeurOuvert = false; ModeAccord = false; AccordEnCours = null; }
    }

    /// <summary>La voix du conteur lit les nouvelles lignes ; une nouvelle action coupe la précédente.</summary>
    private void Dire(IEnumerable<string> textes)
    {
        _parole?.Cancel();
        var liste = textes.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
        if (!VoixActive || liste.Count == 0) return;
        var cts = _parole = new CancellationTokenSource();
        _ = LireAsync(liste, cts.Token);
    }

    private async Task LireAsync(IReadOnlyList<string> textes, CancellationToken ct)
    {
        try
        {
            foreach (var t in textes)
            {
                ct.ThrowIfCancellationRequested();
                await voix.DireAsync(t, ct);
            }
        }
        catch (Exception) { } // une voix coupée ou indisponible ne doit jamais arrêter la partie
    }

    private void Notifier() => Change?.Invoke();

    private static string S(int n) => n > 1 ? "s" : "";
}
