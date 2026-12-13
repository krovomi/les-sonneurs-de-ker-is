namespace KerIs.Domain;

/// <summary>Le ressac, tiré dans le paquet de la marée en cours : Calme aux marées 1 à 3, Houle de 4 à 6, Tempête ensuite.</summary>
public sealed partial class Nuit
{
    private readonly Dictionary<PaquetRessac, Queue<CarteRessac>> _paquets = [];

    public static PaquetRessac PaquetPour(int maree) => maree <= 3 ? PaquetRessac.Calme : maree <= 6 ? PaquetRessac.Houle : PaquetRessac.Tempete;

    public PaquetRessac PaquetCourant => PaquetPour(Math.Max(1, Maree));

    /// <summary>La carte du dessus du paquet en cours : c'est elle que la mer jouera si la marée ne change pas d'ici là.</summary>
    public CarteRessac? ProchainRessac => _paquets.TryGetValue(PaquetCourant, out var q) && q.TryPeek(out var c) ? c : null;

    private void Remplir(PaquetRessac paquet) =>
        _paquets[paquet] = new Queue<CarteRessac>(Melanger(Nuit1.Ressacs().Where(c => c.Paquet == paquet).ToList()));

    /// <summary>Pour les tests : pose une carte sur le dessus du paquet en cours.</summary>
    internal void PoserSurLeRessac(CarteRessac carte) =>
        _paquets[PaquetCourant] = new Queue<CarteRessac>([carte, .. _paquets.TryGetValue(PaquetCourant, out var q) ? q : []]);

    private CarteRessac Piocher(PaquetRessac paquet)
    {
        if (!_paquets.TryGetValue(paquet, out var q) || q.Count == 0) Remplir(paquet);
        return _paquets[paquet].Dequeue();
    }

    /// <summary>
    /// Fin du glas : le ressac. Une carte est tirée, la marée bouge, puis la mer prend des souvenirs :
    /// en Calme, seulement aux habitants dont le lieu a de l'eau ; en Houle et en Tempête, à tous.
    /// Avant l'oubli, un habitant menacé dit son dernier mot : la table répond avec <see cref="RepondreAuDernierMot"/>.
    /// Au troisième Ressac, la Bascule arrive si elle n'est pas déjà venue.
    /// </summary>
    public IReadOnlyList<Evenement> LaisserMonterLaMaree()
    {
        Exiger(Phase.Glas);
        SoufflesGardes = 0;
        _suite.Clear();
        var paquet = PaquetCourant;
        var carte = Piocher(paquet);
        _nbRessacs++;
        var ev = new List<Evenement>();
        switch (carte.Type)
        {
            case TypeRessac.Accalmie:
                ev.Add(new MareeTient(Maree, carte));
                break;
            case TypeRessac.RefluxDeTempete:
                Maree = Math.Max(1, Maree - 1);
                ev.Add(new MareeBaisse(Maree, carte));
                break;
            default:
                ev.AddRange(MonterMaree(CauseMaree.Ressac, carte));
                if (Finie) return Conclure(ev);
                // Le second cran de la Grande marée s'arrête à 7 : la table garde toujours sa chance au Dernier Glas.
                if (carte.Type == TypeRessac.GrandeMaree && Maree < MareeDuDernierGlas)
                {
                    ev.AddRange(MonterMaree(CauseMaree.Ressac));
                    if (Finie) return Conclure(ev);
                }
                break;
        }
        switch (carte.Type)
        {
            case TypeRessac.Houle:
                foreach (var l in Lieux.Where(l => !l.Englouti).OrderBy(l => l.Altitude).Take(2).ToList()) ev.AddRange(MonterEau(l));
                break;
            case TypeRessac.GrandeMaree:
                foreach (var l in Lieux.Where(l => !l.Englouti && l.Eau > 0).ToList()) ev.AddRange(MonterEau(l));
                break;
            case TypeRessac.RefluxDeTempete:
                if (Lieux.Where(l => !l.Englouti).OrderBy(l => l.Altitude).FirstOrDefault() is { } bas) ev.AddRange(MonterEau(bas));
                break;
            case TypeRessac.ContreCourant:
                ev.AddRange(BaisserEauLaPlusHaute());
                break;
            case TypeRessac.Brume: _brume = true; break;
            case TypeRessac.ClochesSousLeau: _bonusSouffles = 1; break;
        }
        _paquetDuRessac = paquet;

        // Le dernier mot : un des habitants que la mer menace dit une dernière fois le début de ce qu'il va perdre.
        // La table a quelques secondes pour le sauver d'une perle. S'il ne reste plus de perle, la mer passe sans rien dire.
        var menaces = Menaces(paquet);
        if (DernierMotEnJeu && menaces.Count > 0 && Perles > 0)
        {
            var h = menaces[_hasard.Tirer(menaces.Count)];
            DernierMotEnCours = new DernierMot(h, h.ProchainOubli!, Debut(h.ProchainOubli!.Texte));
            Phase = Phase.DernierMot;
            ev.Add(DernierMotEnCours);
            return Conclure(ev);
        }
        ev.AddRange(FinirLeRessac());
        return Conclure(ev);
    }

    /// <summary>Pour les tests d'une autre règle : le ressac passe sans dernier mot.</summary>
    internal bool DernierMotEnJeu { get; set; } = true;

    /// <summary>Le dernier mot qui attend la réponse de la table, pendant la phase du même nom.</summary>
    public DernierMot? DernierMotEnCours { get; private set; }

    /// <summary>
    /// La table répond au dernier mot : une perle le sauve (le souvenir est ancré, la mer prendra le suivant),
    /// sinon il part avec les autres. Puis la mer prend ses souvenirs et la marée suivante s'ouvre.
    /// </summary>
    public IReadOnlyList<Evenement> RepondreAuDernierMot(bool sauver)
    {
        Exiger(Phase.DernierMot);
        var (h, souvenir) = (DernierMotEnCours!.Habitant, DernierMotEnCours.Souvenir);
        DernierMotEnCours = null;
        var ev = new List<Evenement>();
        if (sauver && Perles > 0 && souvenir.Etat == EtatSouvenir.Present)
        {
            Perles--;
            souvenir.Etat = EtatSouvenir.Ancre;
            ev.Add(new SouvenirSauve(h, souvenir));
        }
        else ev.Add(new DernierMotPerdu(h));
        ev.AddRange(FinirLeRessac());
        return Conclure(ev);
    }

    private PaquetRessac _paquetDuRessac;

    /// <summary>Les habitants qui vont oublier à ce ressac : en Calme, seulement ceux qui ont les pieds dans l'eau.</summary>
    private List<Habitant> Menaces(PaquetRessac paquet) => Habitants
        .Where(h => h.ProchainOubli is not null && (paquet != PaquetRessac.Calme || LieuDe(h.LieuId).Eau > 0))
        .ToList();

    private IReadOnlyList<Evenement> FinirLeRessac()
    {
        var ev = new List<Evenement>();
        foreach (var h in Menaces(_paquetDuRessac))
        {
            var s = h.ProchainOubli!;
            s.Etat = EtatSouvenir.Oublie;
            s.OublieAuRessac = _nbRessacs;
            ev.Add(new SouvenirOublie(h, s));
        }
        if (AvecBascule && !BasculeFaite && _nbRessacs >= RessacDeLaBascule) ev.AddRange(Basculer());
        ev.AddRange(OuvrirMaree());
        return ev;
    }
}
