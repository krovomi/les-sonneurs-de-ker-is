namespace KerIs.Domain;

/// <summary>Les temps de la nuit. Le dernier mot arrive au ressac, avant l'oubli : la table a quelques secondes pour répondre.</summary>
public enum Phase { Preparation, Murmures, Pas, Glas, DernierMot, Gagnee, Perdue }

/// <summary>Une entrée du carnet : un souvenir confié aux Sonneurs, que tout le monde peut relire.</summary>
public sealed record EntreeCarnet(Habitant Habitant, Souvenir Souvenir);

/// <summary>
/// Une nuit de jeu. Le moteur applique les règles ; l'IA ne fait que raconter.
/// Une marée : Murmures (un indice secret par Sonneur), Pas (choisis en secret puis dévoilés), Glas (les chants), puis le Ressac.
/// </summary>
public sealed partial class Nuit
{
    public const int MareeFatale = 8;
    public const int MareeDeLaBascule = 5;

    /// <summary>La Bascule arrive au plus tard à ce Ressac, même si la marée n'a pas atteint 5 : elle a lieu à chaque nuit qui dure.</summary>
    public const int RessacDeLaBascule = 3;
    public const int MareeDuDernierGlas = 7;
    public const int PerlesAuDepart = 12;
    public const int JoueursMax = 10;
    public const int SonneursMax = 5;

    /// <summary>Seul, le Sonneur n'a qu'une note de naissance à offrir au glas : la cathédrale lui prête ces jetons cloche au départ.</summary>
    public const int ClochesDuSolitaire = 3;

    /// <summary>À partir de ce nombre de Sonneurs, la mer entend les cloches : la marée part de 2 (dès la deuxième nuit).</summary>
    public const int SeuilDeLaMareeHaute = 3;

    /// <summary>À partir de ce nombre de joueurs, on joue en duos : deux joueurs par Sonneur.</summary>
    public const int SeuilDesDuos = 6;

    private readonly IHasard _hasard;
    private readonly List<Note> _suite = [];
    private readonly List<string> _murmures = [];
    private readonly List<string> _journal = [];
    private readonly List<EntreeCarnet> _carnet = [];
    private int _bonusSouffles;
    private bool _brume;
    private int _nbRessacs;
    private bool _chanteuseAChante;

    /// <summary>La nuit de campagne à partir de laquelle toutes les surprises sont là (vœux, Bascule, Dernier Glas).</summary>
    public const int NuitDesSurprises = 3;

    /// <param name="nuitDeLaCampagne">
    /// 1 : nuit de découverte, sans vœux, sans Bascule ni Dernier Glas. 2 : les vœux arrivent. 3 et après : toutes les règles.
    /// </param>
    public Nuit(IReadOnlyList<string> noms, IHasard hasard, int nuitDeLaCampagne = NuitDesSurprises)
    {
        if (noms.Count is < 1 or > JoueursMax)
            throw new KerIsException("joueurs", $"Il faut de 1 à {JoueursMax} joueurs.");
        _hasard = hasard;
        NuitDeLaCampagne = Math.Max(1, nuitDeLaCampagne);
        Lieux = Nuit1.Lieux();
        Habitants = Nuit1.Habitants();

        var enDuos = noms.Count >= SeuilDesDuos;
        var prenoms = noms.Select((n, i) => string.IsNullOrWhiteSpace(n) ? (enDuos ? $"Joueur {i + 1}" : $"Sonneur {i + 1}") : n.Trim()).ToList();
        var groupes = enDuos
            ? Enumerable.Range(0, SonneursPour(noms.Count)).Select(k => prenoms.Skip(2 * k).Take(2).ToList()).ToList()
            : prenoms.Select(p => new List<string> { p }).ToList();
        Sonneurs = groupes.Select((g, k) => new Sonneur(k + 1, string.Join(" et ", g), Nuit1.NotesDeNaissance[k], Nuit1.LieuDeDepart)).ToList();

        // Tout ce que la nuit cache est tiré dès le début : la Bascule, les vœux, les paquets du ressac.
        var type = (TypeBascule)_hasard.Tirer(3);
        // Sans Bascule, personne ne ment : un mensonge jamais démenti tromperait la table pour de bon.
        if (!AvecBascule && type == TypeBascule.Menteur) type = TypeBascule.BasseMer;
        _mensonge = type == TypeBascule.Menteur ? Nuit1.Mensonges[_hasard.Tirer(Nuit1.Mensonges.Count)] : null;
        if (_mensonge is not null) PoserLeVraiOrdre(_mensonge);
        Bascule = Nuit1.Bascule(type, _mensonge);
        var voeux = Melanger(Nuit1.Voeux).ToList();
        Joueurs = groupes.SelectMany((g, k) => g.Select(p => (p, k))).Select((x, i) => new Joueur(x.p, x.k + 1, voeux[i % voeux.Count])).ToList();
        foreach (var paquet in Enum.GetValues<PaquetRessac>()) Remplir(paquet);
        _decalageSignes = Signes.Tous.ToDictionary(s => s, _ => _hasard.Tirer(97));
        Fragment = FragmentActuel();

        // Les dons se tirent en dernier : un par Sonneur, jamais deux fois le même.
        var dons = Melanger(Dons.Tous).ToList();
        for (var k = 0; k < Sonneurs.Count; k++) Sonneurs[k].Don = dons[k % dons.Count];
    }

    /// <summary>Le numéro de la nuit dans la campagne : les surprises arrivent une à une sur les trois premières.</summary>
    public int NuitDeLaCampagne { get; }

    /// <summary>Les vœux secrets arrivent à la deuxième nuit.</summary>
    public bool AvecVoeux => NuitDeLaCampagne >= 2;

    /// <summary>La Bascule arrive à la troisième nuit.</summary>
    public bool AvecBascule => NuitDeLaCampagne >= NuitDesSurprises;

    /// <summary>Le Dernier Glas arrive avec la Bascule, à la troisième nuit.</summary>
    public bool AvecDernierGlas => NuitDeLaCampagne >= NuitDesSurprises;

    /// <summary>
    /// La marée de départ. Plus il y a de Sonneurs, plus la ville avance vite : dès la deuxième nuit, à partir de 3 Sonneurs,
    /// la mer a déjà monté d'un cran quand la nuit commence. La nuit de découverte part toujours de 1.
    /// </summary>
    public static int MareeDeDepart(int sonneurs, int nuitDeLaCampagne) => nuitDeLaCampagne >= 2 && sonneurs >= SeuilDeLaMareeHaute ? 2 : 1;

    /// <summary>Les jetons cloche posés au départ : seul, 3 ; à plusieurs, aucun (chaque Sonneur offre sa note de naissance).</summary>
    public static int ClochesAuDepart(int sonneurs) => sonneurs == 1 ? ClochesDuSolitaire : 0;

    /// <summary>Pour les tests d'une autre règle : la nuit part de la marée 1, sans jeton cloche, quelle que soit la table.</summary>
    internal bool DepartSelonLaTable { get; set; } = true;

    /// <summary>Le Sonneur qui a ce don cette nuit, s'il y en a un.</summary>
    public Sonneur? SonneurAuDon(Don don) => Sonneurs.FirstOrDefault(s => s.Don == don);

    /// <summary>Ce que voit le Veilleur : la prochaine carte de ressac, si la marée ne change pas de paquet d'ici là.</summary>
    public CarteRessac? VisionDuVeilleur(Sonneur s) => s.Don == Don.Veilleur && !Finie ? ProchainRessac : null;

    public int Maree { get; private set; }

    /// <summary>Le nombre de marées ouvertes depuis le début de la nuit : c'est lui qui fait tourner les rôles et l'ordre, pas le niveau de l'eau.</summary>
    public int MareesJouees { get; private set; }
    public Phase Phase { get; private set; } = Phase.Preparation;
    public IReadOnlyList<Lieu> Lieux { get; }
    public IReadOnlyList<Habitant> Habitants { get; }
    public IReadOnlyList<Sonneur> Sonneurs { get; }

    /// <summary>Les personnes à la table, dans l'ordre où elles ont été inscrites.</summary>
    public IReadOnlyList<Joueur> Joueurs { get; }

    public int Perles { get; private set; } = PerlesAuDepart;
    public int Cloches { get; private set; }
    public int SoufflesGardes { get; private set; }
    public bool RefluxChante { get; private set; }

    /// <summary>Les notes jouées depuis le début du chant en cours.</summary>
    public IReadOnlyList<Note> Suite => _suite;

    /// <summary>Les murmures et les secrets que les Sonneurs ont choisi de dire à la table.</summary>
    public IReadOnlyList<string> Journal => _journal;

    /// <summary>Les souvenirs confiés, dans l'ordre où on les a entendus.</summary>
    public IReadOnlyList<EntreeCarnet> Carnet => _carnet;

    /// <summary>Le fragment à retrouver. Jamais affiché : les joueurs le déduisent des souvenirs. Il est fixé dès le début de la nuit.</summary>
    public Chant Fragment { get; private set; }

    public int MurmureCourant { get; private set; }
    public Sonneur? SonneurDuMurmure => Phase == Phase.Murmures ? Sonneurs[MurmureCourant] : null;
    public string? TexteDuMurmure => Phase == Phase.Murmures ? _murmures[MurmureCourant] : null;
    public bool Finie => Phase is Phase.Gagnee or Phase.Perdue;

    /// <summary>Les cinq souvenirs à note ont été confiés : le fragment peut être sonné.</summary>
    public bool FragmentConnu => SouvenirsANote.All(s => s.Etat == EtatSouvenir.Livre);

    public IReadOnlyList<EntreeCarnet> NotesRetrouvees => _carnet.Where(e => e.Souvenir.Note is not null).ToList();

    public IReadOnlyList<Chant> ChantsJouables =>
        [.. Chants.Graves.Where(c => c != Chants.Reflux || !RefluxChante), .. FragmentConnu ? [Fragment] : Array.Empty<Chant>()];

    /// <summary>Souffles de chaque Sonneur à chaque marée, selon le nombre de Sonneurs.</summary>
    public static int SoufflesParMaree(int sonneurs) => sonneurs switch { 1 => 6, 2 => 4, 3 or 4 => 3, _ => 2 };

    /// <summary>Un Sonneur par joueur jusqu'à 5 ; au-delà, un Sonneur pour deux (le dernier joue seul si le nombre est impair).</summary>
    public static int SonneursPour(int joueurs) => joueurs < SeuilDesDuos ? joueurs : (joueurs + 1) / 2;

    public Lieu LieuDe(string id) => Lieux.FirstOrDefault(l => l.Id == id) ?? throw new KerIsException("lieu", $"Lieu inconnu : {id}.");
    public Habitant HabitantDe(string id) => Habitants.FirstOrDefault(h => h.Id == id) ?? throw new KerIsException("habitant", $"Habitant inconnu : {id}.");
    public Sonneur SonneurDe(int numero) => Sonneurs.FirstOrDefault(s => s.Numero == numero) ?? throw new KerIsException("sonneur", $"Pas de Sonneur n° {numero}.");

    // ------------------------------------------------------------------ Les joueurs et les duos

    public IReadOnlyList<Joueur> JoueursDe(int sonneur) => Joueurs.Where(j => j.Sonneur == sonneur).ToList();

    public bool EstDuo(Sonneur s) => JoueursDe(s.Numero).Count == 2;

    /// <summary>Le joueur qui choisit les actions de ce Sonneur à cette marée. En duo, les deux joueurs échangent à chaque marée.</summary>
    public Joueur PasDe(Sonneur s)
    {
        var j = JoueursDe(s.Numero);
        return j.Count == 2 ? j[(Math.Max(1, MareesJouees) - 1) % 2] : j[0];
    }

    /// <summary>En duo, celui qui écoute les habitants à cette marée ; seul, personne.</summary>
    public Joueur? OreilleDe(Sonneur s)
    {
        var j = JoueursDe(s.Numero);
        return j.Count == 2 ? j[Math.Max(1, MareesJouees) % 2] : null;
    }

    /// <summary>Dés lancés pour convaincre : 2, plus 1 par souvenir déjà entendu qui parle de cet habitant (2 au plus).</summary>
    public int DesPour(Habitant h) => 2 + LiensConnus(h);

    /// <summary>Succès qu'il faut aux dés pour convaincre : autant que sa méfiance, au moins 1.</summary>
    public static int SuccesRequis(Habitant h) => Math.Max(1, h.Mefiance);

    public int LiensConnus(Habitant h) => Math.Min(2, _carnet.Count(e => e.Souvenir.Lien == h.Id));

    private IEnumerable<Souvenir> SouvenirsANote => Habitants.SelectMany(h => h.Souvenirs).Where(s => s.Rang is not null);

    // ------------------------------------------------------------------ Début

    public IReadOnlyList<Evenement> Commencer()
    {
        if (Phase != Phase.Preparation) throw new KerIsException("deja", "La nuit a déjà commencé.");
        Maree = DepartSelonLaTable ? MareeDeDepart(Sonneurs.Count, NuitDeLaCampagne) : 1;
        Cloches = DepartSelonLaTable ? ClochesAuDepart(Sonneurs.Count) : 0;
        return [new NuitCommencee(Maree, Sonneurs), .. OuvrirMaree()];
    }

    // ------------------------------------------------------------------ Murmures

    /// <summary>
    /// Le Sonneur qui tient la tablette garde son murmure (+1 souffle, et il n'a plus le droit de le répéter)
    /// ou le dit à la table : il entre au journal et la table gagne un jeton cloche.
    /// </summary>
    public IReadOnlyList<Evenement> RecevoirMurmure(bool garder)
    {
        Exiger(Phase.Murmures);
        var s = Sonneurs[MurmureCourant];
        var texte = _murmures[MurmureCourant];
        Evenement e;
        if (garder) { s.Souffles++; e = new MurmureGarde(s); }
        else { _journal.Add(texte); e = new MurmurePartage(s, texte); Cloches++; }
        MurmureCourant++;
        if (MurmureCourant >= Sonneurs.Count) OuvrirLePas();
        return garder ? [e] : [e, new JetonCloche(Cloches)];
    }

    // ------------------------------------------------------------------ Glas

    /// <summary>
    /// Une note : offerte si c'est la note de naissance d'un Sonneur (une fois par glas), sinon un jeton cloche ou un souffle gardé.
    /// Quand la suite forme un chant, il prend effet. Si elle ne mène à aucun chant, c'est une fausse note : la marée monte.
    /// </summary>
    public IReadOnlyList<Evenement> JouerNote(Note note)
    {
        Exiger(Phase.Glas);
        string paiement;
        var offrant = Sonneurs.FirstOrDefault(s => s.NoteDeNaissance == note && !s.NoteOfferteJouee);
        if (offrant is not null) { offrant.NoteOfferteJouee = true; paiement = $"offerte par {offrant.Nom}"; }
        else if (Cloches > 0) { Cloches--; paiement = "un jeton cloche"; }
        else if (SoufflesGardes > 0) { SoufflesGardes--; paiement = "un souffle gardé"; }
        else throw new KerIsException("plus_de_souffle", $"Plus rien pour payer ce {Notes.Nom(note)}. Laissez monter la marée.");

        _suite.Add(note);
        var ev = new List<Evenement> { new NoteJouee(note, paiement) };
        var jouables = ChantsJouables;
        var chant = jouables.FirstOrDefault(c => c.Notes.SequenceEqual(_suite));
        if (chant is not null)
        {
            _suite.Clear();
            ev.Add(new ChantJoue(chant));
            ev.AddRange(Effet(chant));
            return Conclure(ev);
        }
        if (jouables.Any(c => c.Notes.Count > _suite.Count && c.Notes.Take(_suite.Count).SequenceEqual(_suite))) return ev;

        var fausse = _suite.ToList();
        _suite.Clear();
        ev.Add(new FausseNote(note, fausse));
        if (!_chanteuseAChante && SonneurAuDon(Don.Chanteuse) is { } chanteuse)
        {
            _chanteuseAChante = true;
            ev.Add(new FausseNoteRetenue(chanteuse));
            return Conclure(ev);
        }
        ev.AddRange(MonterMaree(CauseMaree.FausseNote));
        return Conclure(ev);
    }

    /// <summary>
    /// Le Dernier Glas, à partir de la marée 7 : la table sonne le fragment en entier, même s'il manque des notes, en devinant.
    /// Juste, la nuit est gagnée. Faux, la mer gagne. Il ne coûte rien : c'est quitte ou double.
    /// </summary>
    public IReadOnlyList<Evenement> TenterLeDernierGlas(IReadOnlyList<Note> notes)
    {
        Exiger(Phase.Glas);
        if (!AvecDernierGlas)
            throw new KerIsException("pas_cette_nuit", $"Le Dernier Glas arrive à la nuit {NuitDesSurprises} de la campagne.");
        if (Maree < MareeDuDernierGlas)
            throw new KerIsException("trop_tot", $"Le Dernier Glas ne se tente qu'à partir de la marée {MareeDuDernierGlas}.");
        if (notes.Count != Fragment.Notes.Count)
            throw new KerIsException("cinq_notes", $"Le fragment a {Fragment.Notes.Count} notes : proposez-en {Fragment.Notes.Count}.");
        _suite.Clear();
        var juste = notes.SequenceEqual(Fragment.Notes);
        var ev = new List<Evenement> { new DernierGlasTente(notes.ToList(), juste) };
        if (juste)
        {
            Phase = Phase.Gagnee;
            ev.Add(new NuitGagnee(Maree));
        }
        else
        {
            Maree = MareeFatale;
            Phase = Phase.Perdue;
            ev.Add(new MareeMonte(Maree, CauseMaree.DernierGlas));
            ev.Add(new NuitPerdue(Maree));
        }
        return Conclure(ev);
    }

    public bool DernierGlasPossible => AvecDernierGlas && Phase == Phase.Glas && Maree >= MareeDuDernierGlas;

    // ------------------------------------------------------------------ Mécanique interne

    private IReadOnlyList<Evenement> OuvrirMaree()
    {
        var souffles = SoufflesParMaree(Sonneurs.Count) + _bonusSouffles;
        _bonusSouffles = 0;
        MareesJouees++;
        foreach (var s in Sonneurs) { s.Souffles = souffles; s.NoteOfferteJouee = false; }
        if (_brume)
        {
            _brume = false;
            OuvrirLePas();
            return [new MurmuresEtouffes()];
        }
        PreparerMurmures();
        MurmureCourant = 0;
        Phase = Phase.Murmures;
        return [];
    }

    private IReadOnlyList<Evenement> Confier(Habitant h, Souvenir souvenir)
    {
        var connuAvant = FragmentConnu;
        souvenir.Etat = EtatSouvenir.Livre;
        _carnet.Add(new EntreeCarnet(h, souvenir));
        if (!connuAvant && FragmentConnu)
        {
            _notesReunisAvantLaBascule ??= !BasculeFaite;
            return [new SouvenirConfie(h, souvenir), new NotesReunies()];
        }
        return [new SouvenirConfie(h, souvenir)];
    }

    private IEnumerable<Evenement> Effet(Chant chant)
    {
        _chantsSonnes.Add(chant.Id);
        if (chant == Fragment)
        {
            Phase = Phase.Gagnee;
            yield return new NuitGagnee(Maree);
        }
        else if (chant == Chants.Reflux)
        {
            RefluxChante = true;
            Maree = Math.Max(1, Maree - 1);
            yield return new MareeBaisse(Maree);
        }
        else if (chant == Chants.Appel)
        {
            var occupes = Sonneurs.Select(s => s.LieuId).ToHashSet();
            foreach (var h in Habitants.Where(h => occupes.Contains(h.LieuId) && h.Mefiance > 0))
            {
                h.Mefiance = 0;
                yield return new MefianceBaisse(h);
            }
        }
        else if (chant == Chants.Eveil)
        {
            var perdu = Habitants
                .SelectMany(h => h.Souvenirs.Where(s => s.Etat == EtatSouvenir.Oublie).Select(s => (h, s)))
                .OrderByDescending(x => x.s.Note is not null)
                .ThenByDescending(x => x.s.OublieAuRessac)
                .FirstOrDefault();
            if (perdu.s is not null)
            {
                perdu.s.Etat = EtatSouvenir.Ancre;
                perdu.s.OublieAuRessac = null;
                yield return new SouvenirRevenu(perdu.h, perdu.s);
            }
        }
    }

    private IReadOnlyList<Evenement> MonterMaree(CauseMaree cause, CarteRessac? carte = null)
    {
        Maree++;
        if (Maree >= MareeFatale)
        {
            Maree = MareeFatale;
            Phase = Phase.Perdue;
            return [new MareeMonte(Maree, cause, carte), new NuitPerdue(Maree)];
        }
        var ev = new List<Evenement> { new MareeMonte(Maree, cause, carte) };
        if (AvecBascule && !BasculeFaite && Maree >= MareeDeLaBascule) ev.AddRange(Basculer());
        return ev;
    }

    private IReadOnlyList<Evenement> MonterEau(Lieu lieu)
    {
        if (lieu.Englouti) return [];
        lieu.Eau++;
        if (!lieu.Englouti) return [new EauMonte(lieu)];
        _unLieuEnglouti = true;
        var ev = new List<Evenement> { new EauMonte(lieu), new LieuEnglouti(lieu) };
        var refuge = Lieux.Where(l => !l.Englouti && l.Altitude > lieu.Altitude).OrderBy(l => l.Altitude).FirstOrDefault()
                     ?? Lieux.Where(l => !l.Englouti).OrderByDescending(l => l.Altitude).FirstOrDefault();
        if (refuge is null) return ev;
        foreach (var h in Habitants.Where(h => h.LieuId == lieu.Id)) { h.LieuId = refuge.Id; ev.Add(new HabitantFuit(h, refuge)); }
        foreach (var s in Sonneurs.Where(s => s.LieuId == lieu.Id)) { s.LieuId = refuge.Id; ev.Add(new SonneurFuit(s, refuge)); }
        return ev;
    }

    private IEnumerable<Evenement> BaisserEauLaPlusHaute()
    {
        if (Lieux.Where(l => !l.Englouti && l.Eau > 0).OrderByDescending(l => l.Eau).ThenBy(l => l.Altitude).FirstOrDefault() is not { } plus) yield break;
        plus.Eau--;
        yield return new EauBaisse(plus);
    }

    private void PreparerMurmures()
    {
        List<string>[] familles = [IndicesDeNotes(), IndicesDOubli(), IndicesDeLiens(), IndicesDeMer()];
        _murmures.Clear();
        for (var i = 0; i < Sonneurs.Count; i++)
        {
            string? murmure = null;
            for (var k = 0; k < familles.Length && murmure is null; k++)
            {
                var famille = familles[(Maree + i + k) % familles.Length];
                if (famille.Count == 0) continue;
                var j = _hasard.Tirer(famille.Count);
                murmure = famille[j];
                famille.RemoveAt(j);
            }
            _murmures.Add(murmure ?? "La mer se tait. Écoutez les cloches.");
        }
    }

    private List<string> IndicesDeNotes() => Habitants.SelectMany(h => h.Souvenirs.Where(s => s.Rang is not null && s.Disponible)
        .Select(s => $"Le {Ordinal(s.Index)} souvenir {Grammaire.De(h.Nom)}, en partant du plus ancien, garde une note du Chant de Kêr-Is.")).ToList();

    private List<string> IndicesDOubli() => Habitants.Where(h => h.ProchainOubli is not null)
        .Select(h => $"Au prochain ressac, {Grammaire.Dans(h.Nom)} oubliera ceci : « {Debut(h.ProchainOubli!.Texte)} »").ToList();

    private List<string> IndicesDeLiens() => Habitants.SelectMany(h => h.Souvenirs.Where(s => s.Lien is not null && s.Disponible)
            .Select(s => (h, cible: HabitantDe(s.Lien!))))
        .Where(x => x.cible.Mefiance > 0)
        .Select(x => $"{x.h.Nom} se souvient {Grammaire.De(x.cible.Nom)}. Entendre ce souvenir aidera à convaincre {Grammaire.Dans(x.cible.Nom)}.").ToList();

    private List<string> IndicesDeMer() => ProchainRessac is { } c ? [$"La mer prépare son prochain ressac : {c.Titre}. {c.Texte}"] : [];

    private (Sonneur, Habitant) Rencontre(int numero, string habitantId)
    {
        var s = SonneurDe(numero);
        var h = HabitantDe(habitantId);
        if (h.LieuId != s.LieuId) throw new KerIsException("pas_ici", $"{h.Nom} est {Grammaire.A(LieuDe(h.LieuId).Nom)}. Marchez jusque-là d'abord.");
        if (h.Restants == 0) throw new KerIsException("vide", $"{h.Nom} n'a plus rien à confier.");
        return (s, h);
    }

    private static void Payer(Sonneur s, int souffles)
    {
        if (s.Souffles < souffles)
            throw new KerIsException("souffle", souffles == 1 ? $"{s.Nom} n'a plus de souffle." : $"{s.Nom} n'a plus assez de souffle ({souffles} pour cette action).");
        s.Souffles -= souffles;
    }

    private void Exiger(Phase attendue)
    {
        if (Phase == attendue) return;
        throw new KerIsException("phase", Phase switch
        {
            Phase.Gagnee or Phase.Perdue => "La nuit est finie.",
            Phase.Preparation => "La nuit n'a pas commencé.",
            Phase.Murmures => "Finissez d'abord les murmures.",
            Phase.Pas => "Les Sonneurs choisissent leurs pas : dévoilez-les pour passer au glas.",
            Phase.Glas => "Le glas sonne : jouez vos notes ou laissez monter la marée.",
            Phase.DernierMot => "Un habitant dit son dernier mot : sauvez-le d'une perle ou laissez-le partir.",
            _ => "Ce n'est pas le moment.",
        });
    }

    private IEnumerable<T> Melanger<T>(IReadOnlyList<T> elements)
    {
        var tas = elements.ToList();
        for (var i = tas.Count - 1; i > 0; i--)
        {
            var j = _hasard.Tirer(i + 1);
            (tas[i], tas[j]) = (tas[j], tas[i]);
        }
        return tas;
    }

    private static string Ordinal(int index) => index switch
    {
        0 => "premier", 1 => "deuxième", 2 => "troisième", 3 => "quatrième", _ => "cinquième",
    };

    private static string OrdinalFeminin(int rang) => rang switch
    {
        1 => "première", 2 => "deuxième", 3 => "troisième", 4 => "quatrième", _ => "cinquième",
    };

    private static string Debut(string texte)
    {
        var mots = texte.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return mots.Length <= 7 ? texte : string.Join(' ', mots.Take(7)) + "…";
    }
}
