using KerIs.Application;
using KerIs.Domain;

namespace KerIs.Presentation;

/// <summary>Les écrans de la nuit, dans l'ordre où la table les traverse.</summary>
public enum Ecran { Accueil, Prologue, Voeux, Murmure, PasPassage, PasChoix, Devoilement, Glas, DernierMot, Fin }

/// <summary>Ce qui peut s'ouvrir par-dessus l'écran : le récit, le carnet, les signes, les règles.</summary>
public enum Panneau { Aucun, Recit, Carnet, Signes, Regles }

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
    public const string CleVoix = "keris.voix", CleNoms = "keris.noms", CleNombre = "keris.joueurs", CleNuit = "keris.nuit";

    /// <summary>Le temps qu'a la table pour sauver un dernier mot.</summary>
    public const int SecondesDuDernierMot = 10;

    private readonly string[] _noms = Enumerable.Repeat("", Nuit.JoueursMax).ToArray();
    private readonly Note?[] _dernierGlas = new Note?[5];
    private IReadOnlyList<LigneDeRecit> _ouverture = [];
    private CancellationTokenSource? _parole;

    /// <summary>L'écran a changé : l'hôte redessine.</summary>
    public event Action? Change;

    // ------------------------------------------------------------------ Accueil

    public int NombreDeJoueurs { get; private set; } = 4;

    /// <summary>La nuit de la campagne : 1 pour découvrir, 2 avec les vœux, 3 et après avec toutes les règles.</summary>
    public int NuitDeLaCampagne { get; private set; } = 1;

    public void ChoisirNuit(int nuit)
    {
        NuitDeLaCampagne = Math.Clamp(nuit, 1, Nuit.NuitDesSurprises);
        Notifier();
    }

    /// <summary>Ce qu'apporte la nuit choisie, en une phrase.</summary>
    public string ReglesDeLaNuit => NuitDeLaCampagne switch
    {
        1 => "Première nuit : le cœur du jeu seulement. Les vœux arrivent à la deuxième nuit, la Bascule et le Dernier Glas à la troisième.",
        2 => "Deuxième nuit : chacun reçoit un vœu secret. La Bascule et le Dernier Glas arrivent à la troisième nuit.",
        _ => "Troisième nuit et après : toutes les règles, avec les vœux, la Bascule et le Dernier Glas.",
    };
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
        if (int.TryParse(await memoire.LireAsync(CleNuit), out var nuit)) NuitDeLaCampagne = Math.Clamp(nuit, 1, Nuit.NuitDesSurprises);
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
                : $"Notes retrouvées, {t.Count} sur 5 : " + string.Join(", ", t.Select(e => $"{Notes.Nom(e.Souvenir.Note!.Value)} ({e.Habitant.Nom})"));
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
            var reglages = ReglagesConteur.Depuis(IaUrl, IaModele, IaCle);
            _ouverture = await service.CommencerAsync(Noms, Graine ?? Random.Shared.Next(), reglages, NuitDeLaCampagne);
            Array.Clear(_dernierGlas);
            Derniers = [];
            Panneau = Panneau.Aucun;
            Ecran = Ecran.Prologue;
            Dire(Nuit1.Prologue);
        }
        catch (KerIsException e) { Erreur = e.Message; }
        finally { Occupe = false; Notifier(); }
    }

    public void ReecouterLePrologue() => Dire(Nuit1.Prologue);

    /// <summary>Après le prologue, chaque joueur lit son vœu secret.</summary>
    public void OuvrirLaNuit()
    {
        if (Nuit is not { } n) return;
        IndexVoeu = 0;
        VoeuVisible = false;
        if (n.AvecVoeux) Ecran = Ecran.Voeux;
        else EntrerDansLaNuit();
        Notifier();
    }

    private void EntrerDansLaNuit()
    {
        Derniers = _ouverture;
        Dire(_ouverture.Select(l => l.Texte));
        Suivre();
    }

    // ------------------------------------------------------------------ Les dons

    /// <summary>Le don d'un Sonneur, en une ligne : « Le Passeur : il connaît les ponts… ».</summary>
    public static string Don(Sonneur s) => $"{Dons.Titre(s.Don)} : {Dons.Texte(s.Don)}";

    /// <summary>Ce que voit le Veilleur : la prochaine carte de ressac. Rien pour les autres Sonneurs.</summary>
    public string? Vision(Sonneur s) => Nuit?.VisionDuVeilleur(s) is { } c
        ? $"Le Veilleur voit venir la mer : le prochain ressac sera « {c.Titre} ». {c.Texte}"
        : null;

    // ------------------------------------------------------------------ Les vœux

    public int IndexVoeu { get; private set; }
    public bool VoeuVisible { get; private set; }
    public Joueur? JoueurDuVoeu => Nuit is { } n && Ecran == Ecran.Voeux && IndexVoeu < n.Joueurs.Count ? n.Joueurs[IndexVoeu] : null;

    public void VoirVoeu() { VoeuVisible = true; Notifier(); }

    public void VoeuSuivant()
    {
        if (Nuit is not { } n) return;
        VoeuVisible = false;
        IndexVoeu++;
        if (IndexVoeu >= n.Joueurs.Count) EntrerDansLaNuit();
        Notifier();
    }

    // ------------------------------------------------------------------ Les murmures

    public bool MurmureVisible { get; private set; }

    public void VoirMurmure() { MurmureVisible = true; Notifier(); }

    public Task GarderMurmureAsync() => Faire(() => service.RecevoirMurmureAsync(garder: true), parler: false);

    public Task DireMurmureAsync() => Faire(() => service.RecevoirMurmureAsync(garder: false));

    // ------------------------------------------------------------------ Le Pas, choisi en secret

    /// <summary>Le Sonneur qui a la tablette pour choisir, dans l'ordre de la marée.</summary>
    public Sonneur? SonneurQuiChoisit => Nuit is { Phase: Phase.Pas } n ? n.OrdreDeMaree().FirstOrDefault(s => !n.AChoisi(s.Numero)) : null;

    public int SecondesRestantes { get; private set; }

    /// <summary>Qui fait quoi dans ce Sonneur : seul, ou le Pas et l'Oreille d'un duo.</summary>
    public string Roles(Sonneur s)
    {
        var n = Nuit!;
        return n.OreilleDe(s) is { } oreille
            ? $"{n.PasDe(s).Nom} est le Pas : il tient la tablette, choisit où aller, que fouiller, quoi ancrer. {oreille.Nom} est l'Oreille : qui écouter, à qui parler, qui convaincre."
            : $"{s.Nom} choisit seul ses pas.";
    }

    public void PretAChoisir()
    {
        if (SonneurQuiChoisit is null) return;
        SecondesRestantes = DureeDuSablier;
        Erreur = null;
        Ecran = Ecran.PasChoix;
        Notifier();
    }

    public int SoufflesRestants(Sonneur s) => s.Souffles - Nuit!.SoufflesPrevus(s.Numero);

    public string LieuPrevu(Sonneur s) => Nuit!.LieuDe(Nuit.LieuPrevu(s.Numero)).Nom;

    public IReadOnlyList<PasPrevu> Plan(Sonneur s) => Nuit!.PlanDe(s.Numero).Select((a, i) => new PasPrevu(i, Libelle(a), Nuit.CoutPrevu(s.Numero, i))).ToList();

    /// <summary>Le prix d'une marche pour le Sonneur qui choisit : 0 si c'est la marche offerte du Passeur.</summary>
    public int CoutDeMarche => SonneurQuiChoisit is { } s ? Nuit!.CoutDe(s.Numero, TypeAction.Marcher) : 1;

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
            _ => $"L'Oreille écoute {Grammaire.Dans(Qui())}",
        };
    }

    public bool PeutMarcherVers(Lieu l)
    {
        if (SonneurQuiChoisit is not { } s || Ecran != Ecran.PasChoix) return false;
        return !l.Englouti && Nuit!.LieuPrevu(s.Numero) != l.Id && SoufflesRestants(s) >= CoutDeMarche;
    }

    public bool PeutFouiller => SonneurQuiChoisit is { } s && Ecran == Ecran.PasChoix && SoufflesRestants(s) >= 1;

    /// <summary>Les actions possibles sur un habitant pour le Sonneur qui choisit, selon là où il sera et ce qu'il lui reste.</summary>
    public IReadOnlyList<OptionAction> OptionsPour(Habitant h)
    {
        if (SonneurQuiChoisit is not { } s || Ecran != Ecran.PasChoix) return [];
        var n = Nuit!;
        var reste = SoufflesRestants(s);
        var options = new List<OptionAction>();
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

    public Task JouerNoteAsync(Note note) => Faire(() => service.JouerNoteAsync(note));

    public Task LaisserMonterAsync() => Faire(() => service.LaisserMonterLaMareeAsync());

    public bool ComposeurOuvert { get; private set; }
    public IReadOnlyList<Note?> DernierGlas => _dernierGlas;
    public bool DernierGlasPret => _dernierGlas.All(n => n is not null);

    public void OuvrirComposeur() { ComposeurOuvert = Nuit?.DernierGlasPossible == true; Notifier(); }

    public void FermerComposeur() { ComposeurOuvert = false; Notifier(); }

    public void ComposerNote(int place, Note note)
    {
        if (place is >= 0 and < 5) _dernierGlas[place] = _dernierGlas[place] == note ? null : note;
        Notifier();
    }

    public async Task TenterLeDernierGlasAsync()
    {
        if (!DernierGlasPret) { Erreur = "Choisissez les cinq notes avant de sonner."; Notifier(); return; }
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
            if (Gagnee) return $"Vous avez sonné le fragment à la marée {n.Maree}. Kêr-Is respire jusqu'à la prochaine nuit. Gardez le carnet : les souvenirs confiés serviront encore."
                               + n.NuitDeLaCampagne switch
                               {
                                   1 => " La prochaine nuit, chacun recevra un vœu secret.",
                                   2 => " La prochaine nuit, la Bascule et le Dernier Glas entrent en jeu.",
                                   _ => "",
                               };
            var t = n.NotesRetrouvees.Count;
            return $"La marée a atteint 8 avec {t} note{S(t)} sur 5. Rejouez la nuit : les souvenirs seront les mêmes, la mer, la Bascule et les vœux changeront.";
        }
    }

    public IReadOnlyList<VoeuDevoile> Voeux => Nuit is { AvecVoeux: true } n ? n.Joueurs.Select(j => new VoeuDevoile(j.Nom, j.Voeu.Texte, j.Accompli)).ToList() : [];

    /// <summary>Retour à l'accueil. Une nuit gagnée fait passer à la nuit suivante de la campagne ; une nuit perdue se rejoue.</summary>
    public void Rejouer()
    {
        if (Gagnee && NuitDeLaCampagne < Nuit.NuitDesSurprises) NuitDeLaCampagne++;
        _parole?.Cancel();
        Derniers = [];
        Erreur = null;
        Panneau = Panneau.Aucun;
        ComposeurOuvert = false;
        Ecran = Ecran.Accueil;
        Notifier();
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
            Phase.Pas => n.TousOntChoisi ? Ecran.Devoilement : Ecran.PasPassage,
            Phase.Glas => Ecran.Glas,
            Phase.DernierMot => Ecran.DernierMot,
            Phase.Gagnee or Phase.Perdue => Ecran.Fin,
            _ => Ecran.Accueil,
        };
        if (Ecran == Ecran.Devoilement && avant != Ecran.Devoilement) Devoile = false;
        if (Ecran == Ecran.DernierMot && avant != Ecran.DernierMot) SecondesDuMot = SecondesDuDernierMot;
        if (Ecran != Ecran.Glas) ComposeurOuvert = false;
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
