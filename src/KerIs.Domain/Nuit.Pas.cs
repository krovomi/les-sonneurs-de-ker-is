namespace KerIs.Domain;

/// <summary>
/// Le Pas. Tout le monde choisit en même temps et en secret, puis la tablette dévoile les choix et les joue à tour de rôle,
/// une action de chaque Sonneur à la fois, en commençant par celui que désigne la marée.
/// Les actions immédiates (Marcher, Parler…) restent disponibles : le dévoilement les appelle, et les tests aussi.
/// </summary>
public sealed partial class Nuit
{
    private readonly Dictionary<int, List<ActionPrevue>> _plans = [];
    private readonly HashSet<int> _choisis = [];
    private readonly HashSet<int> _ecouteCetteMaree = [];
    private readonly HashSet<int> _marcheOfferte = [];
    private readonly HashSet<int> _vagueApaisee = [];
    private bool _filDeLaBrodeuse;

    /// <summary>Les actions qu'un Sonneur a prévues pour ce Pas. Personne d'autre ne les voit avant le dévoilement.</summary>
    public IReadOnlyList<ActionPrevue> PlanDe(int sonneur) => _plans.TryGetValue(sonneur, out var p) ? p : [];

    public bool AChoisi(int sonneur) => _choisis.Contains(sonneur);

    public bool TousOntChoisi => Sonneurs.All(s => _choisis.Contains(s.Numero));

    public int SoufflesPrevus(int sonneur) => Enumerable.Range(0, PlanDe(sonneur).Count).Sum(i => CoutPrevu(sonneur, i));

    /// <summary>Ce que coûtera l'action prévue à cette place : la première marche du Passeur est offerte.</summary>
    public int CoutPrevu(int sonneur, int index)
    {
        var plan = PlanDe(sonneur);
        var a = plan[index];
        return a.Type == TypeAction.Marcher && MarcheOfferte(sonneur) && plan.Take(index).All(x => x.Type != TypeAction.Marcher) ? 0 : a.Cout;
    }

    /// <summary>Ce que coûterait une action de plus dans le plan de ce Sonneur.</summary>
    public int CoutDe(int sonneur, TypeAction type) =>
        type == TypeAction.Marcher && MarcheOfferte(sonneur) && PlanDe(sonneur).All(a => a.Type != TypeAction.Marcher) ? 0 : Actions.Cout(type);

    /// <summary>Vrai tant que le Passeur n'a pas fait sa marche offerte de cette marée.</summary>
    public bool MarcheOfferte(int sonneur) => SonneurDe(sonneur).Don == Don.Passeur && !_marcheOfferte.Contains(sonneur);

    /// <summary>Vrai tant que la Brodeuse n'a pas ancré son souvenir sans perle de la nuit.</summary>
    public bool FilDisponible(int sonneur) => SonneurDe(sonneur).Don == Don.Brodeuse && !_filDeLaBrodeuse;

    /// <summary>Là où le Sonneur sera après ses marches prévues : c'est là qu'il pourra parler, ancrer ou fouiller.</summary>
    public string LieuPrevu(int sonneur) => PlanDe(sonneur).LastOrDefault(a => a.Type == TypeAction.Marcher)?.Cible ?? SonneurDe(sonneur).LieuId;

    /// <summary>Vrai si, après ses pas prévus, le Sonneur sera sous l'eau.</summary>
    public bool SousLeauPrevu(int sonneur) => PlanDe(sonneur).Aggregate(SonneurDe(sonneur).SousLeau,
        (sous, a) => a.Type == TypeAction.Plonger || (a.Type != TypeAction.Remonter && sous));

    /// <summary>L'ordre de la marée : à chaque marée, un autre Sonneur ouvre le dévoilement.</summary>
    public IReadOnlyList<Sonneur> OrdreDeMaree()
    {
        var debut = (Math.Max(1, MareesJouees) - 1) % Sonneurs.Count;
        return [.. Sonneurs.Skip(debut), .. Sonneurs.Take(debut)];
    }

    /// <summary>Ajoute une action au plan secret d'un Sonneur. Seuls le coût et la cible sont vérifiés ; le reste se joue au dévoilement.</summary>
    public IReadOnlyList<Evenement> Prevoir(int numero, TypeAction type, string cible = "", int souvenir = -1)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        if (_choisis.Contains(numero)) throw new KerIsException("deja_choisi", $"{s.Nom} a déjà choisi ses pas.");
        var sous = SousLeauPrevu(numero);
        if (sous && type is not (TypeAction.Remonter or TypeAction.Repecher or TypeAction.Aider))
            throw new KerIsException("sous_l_eau", $"{s.Nom} sera sous l'eau : il faut d'abord remonter.");
        if (s.Revenant && type is not (TypeAction.Marcher or TypeAction.Repecher))
            throw new KerIsException("revenant", $"{s.Nom} est un Revenant : il marche et repêche, mais ne touche plus aux vivants. L'Appel peut le rappeler.");
        switch (type)
        {
            case TypeAction.Plonger:
                if (!AvecPlongee) throw new KerIsException("pas_cette_nuit", $"La plongée arrive avec le coffret des Noyés, à la nuit {Campagne.NuitDesNoyes}.");
                if (s.Air == 0) throw new KerIsException("plus_d_air", $"{s.Nom} n'a plus d'air.");
                var depuis = LieuDe(LieuPrevu(numero));
                if (depuis.Eau == 0) throw new KerIsException("au_sec", $"{depuis.Nom} est au sec : on ne plonge que depuis un lieu mouillé.");
                cible = "";
                break;
            case TypeAction.Remonter:
                if (!sous) throw new KerIsException("pas_sous_l_eau", $"{s.Nom} ne sera pas sous l'eau.");
                cible = "";
                break;
            case TypeAction.Repecher:
                if (!AvecPlongee) throw new KerIsException("pas_cette_nuit", $"La plongée arrive avec le coffret des Noyés, à la nuit {Campagne.NuitDesNoyes}.");
                if (!sous && !s.Revenant) throw new KerIsException("pas_sous_l_eau", "Il faut plonger pour repêcher.");
                var noye = HabitantDe(cible);
                if (noye.Souvenirs.All(x => x.Etat != EtatSouvenir.Oublie)) throw new KerIsException("rien_a_repecher", $"La mer n'a rien pris {Grammaire.A(noye.Nom)}.");
                break;
            case TypeAction.Aider:
                if (!AvecPlongee) throw new KerIsException("pas_cette_nuit", $"L'aide arrive avec le coffret des Noyés, à la nuit {Campagne.NuitDesNoyes}.");
                if (!int.TryParse(cible, out var aide) || aide == numero) throw new KerIsException("aide", "Choisissez un autre Sonneur à aider.");
                SonneurDe(aide);
                break;
            case TypeAction.PoserCle:
                var cle = Cles.Depuis(cible) ?? throw new KerIsException("cle", "Cette clé n'existe pas.");
                VerifierCle(s, cle, LieuPrevu(numero));
                if (PlanDe(numero).Any(a => a.Type == TypeAction.PoserCle && a.Cible == cible))
                    throw new KerIsException("deja_prevu", "Cette clé est déjà prévue.");
                break;
            case TypeAction.Marcher:
                var l = LieuDe(cible);
                if (LieuPrevu(numero) == l.Id) throw new KerIsException("deja_la", $"{s.Nom} sera déjà là : {l.Nom}.");
                if (l.Englouti) throw new KerIsException("englouti", $"{l.Nom} est sous la mer.");
                break;
            case TypeAction.Fouiller:
                cible = "";
                break;
            case TypeAction.Ecouter:
                var ecoute = HabitantDe(cible);
                if (!EstDuo(s)) throw new KerIsException("pas_de_duo", "Seule l'Oreille d'un duo écoute les habitants.");
                if (PlanDe(numero).Any(a => a.Type == TypeAction.Ecouter)) throw new KerIsException("une_oreille", "L'Oreille n'écoute qu'une fois par marée.");
                if (ecoute.LieuId != s.LieuId)
                    throw new KerIsException("pas_ici", $"L'Oreille écoute là où vous êtes en début de marée : {ecoute.Nom} est {Grammaire.A(LieuDe(ecoute.LieuId).Nom)}.");
                if (ecoute.Mefiance == 0) throw new KerIsException("confiance", $"{ecoute.Nom} ne se méfie déjà plus : il faut lui parler.");
                break;
            default:
                var h = HabitantDe(cible);
                if (h.LieuId != LieuPrevu(numero))
                    throw new KerIsException("pas_ici", $"{h.Nom} est {Grammaire.A(LieuDe(h.LieuId).Nom)}. Prévoyez d'abord d'y marcher.");
                if (type == TypeAction.Ancrer)
                {
                    if (souvenir < 0) souvenir = h.ProchainOubli?.Index ?? -1;
                    if (souvenir < 0 || souvenir >= h.Souvenirs.Count || h.Souvenirs[souvenir].Etat != EtatSouvenir.Present)
                        throw new KerIsException("rien_a_ancrer", $"Ce souvenir de {Grammaire.Dans(h.Nom)} n'est plus à protéger.");
                    if (PlanDe(numero).Any(a => a.Type == TypeAction.Ancrer && a.Cible == cible && a.Souvenir == souvenir))
                        throw new KerIsException("deja_prevu", "Une perle est déjà prévue sur ce souvenir.");
                }
                break;
        }
        var cout = CoutDe(numero, type);
        if (SoufflesPrevus(numero) + cout > s.Souffles)
            throw new KerIsException("souffle", $"{s.Nom} n'a plus assez de souffle pour {Actions.Verbe(type)}.");
        if (!_plans.TryGetValue(numero, out var plan)) _plans[numero] = plan = [];
        plan.Add(new ActionPrevue(type, cible, type == TypeAction.Ancrer ? souvenir : -1));
        return [];
    }

    /// <summary>Retire une action du plan, tant que le Sonneur n'a pas validé son choix.</summary>
    public void Retirer(int numero, int index)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        if (_choisis.Contains(numero)) throw new KerIsException("deja_choisi", $"{s.Nom} a déjà choisi ses pas.");
        // Une marche retirée peut rendre la suite impossible : ce sera vérifié au dévoilement, sans rien coûter.
        if (_plans.TryGetValue(numero, out var plan) && index >= 0 && index < plan.Count) plan.RemoveAt(index);
    }

    /// <summary>Le Sonneur valide ses pas. Quand le sablier est vide, la tablette valide pour ceux qui n'ont pas fini.</summary>
    public IReadOnlyList<Evenement> ChoisirEnSecret(int numero)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        if (!_choisis.Add(numero)) return [];
        return [new PasChoisi(s)];
    }

    /// <summary>
    /// Le dévoilement : l'Oreille de chaque duo écoute d'abord, puis chaque Sonneur joue une action à la fois, dans l'ordre de la marée.
    /// Une action devenue impossible ne coûte rien. Deux Sonneurs sur le même habitant : le premier arrivé parle, l'autre écoute.
    /// Ensuite le glas sonne avec les souffles qui restent.
    /// </summary>
    public IReadOnlyList<Evenement> Devoiler()
    {
        Exiger(Phase.Pas);
        foreach (var s in Sonneurs) _choisis.Add(s.Numero);
        var ordre = OrdreDeMaree();
        var ev = new List<Evenement> { new PasDevoiles(ordre) };
        var premiers = new Dictionary<string, int>();

        foreach (var s in ordre)
            foreach (var a in PlanDe(s.Numero).Where(a => a.Type == TypeAction.Ecouter))
                ev.AddRange(Resoudre(s, a, premiers));

        var tours = ordre.Select(s => PlanDe(s.Numero).Count(a => a.Type != TypeAction.Ecouter)).DefaultIfEmpty(0).Max();
        for (var k = 0; k < tours && !Finie; k++)
            foreach (var s in ordre)
            {
                var actions = PlanDe(s.Numero).Where(a => a.Type != TypeAction.Ecouter).ToList();
                if (k < actions.Count) ev.AddRange(Resoudre(s, actions[k], premiers));
                if (Finie) break;
            }

        _plans.Clear();
        _choisis.Clear();
        if (!Finie) ev.AddRange(SonnerLeGlas());
        return Conclure(ev);
    }

    private IReadOnlyList<Evenement> Resoudre(Sonneur s, ActionPrevue a, Dictionary<string, int> premiers)
    {
        try
        {
            if (a.Type is TypeAction.Parler or TypeAction.Convaincre
                && premiers.TryGetValue(a.Cible, out var premier) && premier != s.Numero
                && HabitantDe(a.Cible) is { } occupe && occupe.LieuId == s.LieuId)
                return [new SonneurEcoute(s, occupe)];

            var ev = a.Type switch
            {
                TypeAction.Marcher => Marcher(s.Numero, a.Cible),
                TypeAction.Parler => Parler(s.Numero, a.Cible),
                TypeAction.Convaincre => Convaincre(s.Numero, a.Cible),
                TypeAction.Ancrer => Ancrer(s.Numero, a.Cible, a.Souvenir),
                TypeAction.Fouiller => Fouiller(s.Numero),
                TypeAction.Plonger => Plonger(s.Numero),
                TypeAction.Remonter => Remonter(s.Numero),
                TypeAction.Repecher => Repecher(s.Numero, a.Cible),
                TypeAction.Aider => Aider(s.Numero, int.Parse(a.Cible)),
                TypeAction.PoserCle => PoserCle(s.Numero, Cles.Depuis(a.Cible)!.Value),
                _ => Ecouter(s.Numero, a.Cible),
            };
            // L'Oreille écoute sans prendre la parole : seul celui qui parle ou convainc arrive « le premier ».
            if (a.Type is TypeAction.Parler or TypeAction.Convaincre) premiers.TryAdd(a.Cible, s.Numero);
            return ev;
        }
        catch (KerIsException e)
        {
            return [new PasManque(s, a, e.Message)];
        }
    }

    // ------------------------------------------------------------------ Les actions, une à une

    public IReadOnlyList<Evenement> Marcher(int numero, string lieuId)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        var l = LieuDe(lieuId);
        if (s.SousLeau) throw new KerIsException("sous_l_eau", $"{s.Nom} est sous l'eau : il faut d'abord remonter.");
        if (s.LieuId == l.Id) throw new KerIsException("deja_la", $"{s.Nom} est déjà là : {l.Nom}.");
        if (l.Englouti) throw new KerIsException("englouti", $"{l.Nom} est sous la mer.");
        if (MarcheOfferte(numero)) _marcheOfferte.Add(numero);
        else Payer(s, 1);
        s.LieuId = l.Id;
        return [new SonneurMarche(s, l)];
    }

    /// <summary>Parler : la méfiance baisse d'un cran ; à zéro, l'habitant confie son souvenir le plus récent.</summary>
    public IReadOnlyList<Evenement> Parler(int numero, string habitantId)
    {
        Exiger(Phase.Pas);
        var (s, h) = Rencontre(numero, habitantId);
        Payer(s, 1);
        if (h.Mefiance > 0)
        {
            h.Mefiance--;
            return Conclure([new MefianceBaisse(h)]);
        }
        return Conclure(Confier(h, h.PlusRecentDisponible!));
    }

    /// <summary>
    /// Convaincre : on lance 2 dés, plus 1 par lien connu. Il faut autant de succès (perle ou cloche) que sa méfiance, au moins 1 :
    /// alors il confie son souvenir le plus ancien, et un de plus par succès au-delà. Chaque cloche donne un jeton ; chaque vague fait monter l'eau.
    /// </summary>
    public IReadOnlyList<Evenement> Convaincre(int numero, string habitantId)
    {
        Exiger(Phase.Pas);
        var (s, h) = Rencontre(numero, habitantId);
        Payer(s, 2);
        var faces = Enumerable.Range(0, DesPour(h)).Select(_ => De.Lancer(_hasard)).ToList();
        var ev = new List<Evenement> { new DesLances(h, faces.ToList()) };
        if (s.Don == Don.Pecheur && !_vagueApaisee.Contains(numero) && faces.IndexOf(FaceDe.Vague) is >= 0 and var v)
        {
            faces[v] = FaceDe.Ecume;
            _vagueApaisee.Add(numero);
            ev.Add(new VagueApaisee(s, h));
        }
        var succes = faces.Count(f => f is FaceDe.Perle or FaceDe.Cloche);
        var requis = SuccesRequis(h);
        if (succes >= requis)
            for (var k = 0; k <= succes - requis && h.PlusAncienDisponible is { } souvenir; k++) ev.AddRange(Confier(h, souvenir));
        foreach (var _ in faces.Where(f => f == FaceDe.Cloche)) { Cloches++; _clocheAuxDes = true; ev.Add(new JetonCloche(Cloches)); }
        foreach (var _ in faces.Where(f => f == FaceDe.Vague))
        {
            var lieu = LieuDe(h.LieuId);
            var mouille = lieu.Eau > 0;
            ev.AddRange(MonterEau(lieu));
            if (mouille) ev.AddRange(MonterMaree(CauseMaree.Vague));
            if (Finie) break;
        }
        return Conclure(ev);
    }

    /// <summary>
    /// Ancrer : une perle protège le souvenir choisi (0 pour le plus ancien ; sans choix, le prochain que la mer allait prendre).
    /// La mer prendra le suivant à sa place : on ancre ce qui compte, pas ce qui est le plus vieux.
    /// </summary>
    public IReadOnlyList<Evenement> Ancrer(int numero, string habitantId, int index = -1)
    {
        Exiger(Phase.Pas);
        var (s, h) = Rencontre(numero, habitantId);
        var souvenir = index < 0 ? h.ProchainOubli
            : index < h.Souvenirs.Count && h.Souvenirs[index].Etat == EtatSouvenir.Present ? h.Souvenirs[index] : null;
        if (souvenir is null) throw new KerIsException("rien_a_ancrer", $"La mer ne menace plus ce souvenir {Grammaire.De(h.Nom)}.");
        var fil = FilDisponible(numero);
        if (!fil && Perles == 0) throw new KerIsException("perles", "Il ne reste plus de perle.");
        Payer(s, 1);
        if (fil) _filDeLaBrodeuse = true;
        else Perles--;
        souvenir.Etat = EtatSouvenir.Ancre;
        return Conclure([new SouvenirAncre(h, souvenir, fil)]);
    }

    /// <summary>
    /// Fouiller la grève du lieu : on pioche une carte de grève, et l'on gagne le droit de lire un signe sous l'encre.
    /// Sans la boîte, l'appli tient lieu de carte : le signe se choisit à l'écran.
    /// </summary>
    public IReadOnlyList<Evenement> Fouiller(int numero)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        var l = LieuDe(s.LieuId);
        if (s.SousLeau || s.Revenant) throw new KerIsException("greve", $"{s.Nom} ne peut pas fouiller la grève {(s.Revenant ? "en Revenant" : "sous l'eau")}.");
        Payer(s, 1);
        LecturesDeSignes++;
        return [new GreveFouillee(s, l)];
    }

    /// <summary>L'Oreille d'un duo écoute un habitant du même lieu : sa méfiance baisse d'un cran, sans souffle. Une fois par marée.</summary>
    public IReadOnlyList<Evenement> Ecouter(int numero, string habitantId)
    {
        Exiger(Phase.Pas);
        var (s, h) = Rencontre(numero, habitantId);
        if (!EstDuo(s)) throw new KerIsException("pas_de_duo", "Seule l'Oreille d'un duo écoute les habitants.");
        if (_ecouteCetteMaree.Contains(numero)) throw new KerIsException("une_oreille", "L'Oreille n'écoute qu'une fois par marée.");
        if (h.Mefiance == 0) throw new KerIsException("confiance", $"{h.Nom} ne se méfie déjà plus : il faut lui parler.");
        _ecouteCetteMaree.Add(numero);
        h.Mefiance--;
        return Conclure([new MefianceBaisse(h)]);
    }

    /// <summary>Fin des pas : les souffles restants deviennent la réserve du glas.</summary>
    public IReadOnlyList<Evenement> SonnerLeGlas()
    {
        Exiger(Phase.Pas);
        SoufflesGardes = Sonneurs.Sum(s => s.Souffles);
        foreach (var s in Sonneurs) { s.Souffles = 0; s.NoteOfferteJouee = false; }
        _suite.Clear();
        _plans.Clear();
        _choisis.Clear();
        Phase = Phase.Glas;
        return [new GlasSonne(SoufflesGardes)];
    }

    private void OuvrirLePas()
    {
        _plans.Clear();
        _choisis.Clear();
        _ecouteCetteMaree.Clear();
        _marcheOfferte.Clear();
        _vagueApaisee.Clear();
        Phase = Phase.Pas;
    }
}
