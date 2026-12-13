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

    /// <summary>Fin du glas : le ressac. Une carte est tirée, la marée bouge, puis chaque habitant oublie son plus vieux souvenir.</summary>
    public IReadOnlyList<Evenement> LaisserMonterLaMaree()
    {
        Exiger(Phase.Glas);
        SoufflesGardes = 0;
        _suite.Clear();
        var carte = Piocher(PaquetCourant);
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
                if (carte.Type == TypeRessac.GrandeMaree)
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
            case TypeRessac.RefluxDeTempete:
                if (Lieux.Where(l => !l.Englouti).OrderBy(l => l.Altitude).FirstOrDefault() is { } bas) ev.AddRange(MonterEau(bas));
                break;
            case TypeRessac.ContreCourant:
                ev.AddRange(BaisserEauLaPlusHaute());
                break;
            case TypeRessac.Brume: _brume = true; break;
            case TypeRessac.ClochesSousLeau: _bonusSouffles = 1; break;
        }
        foreach (var h in Habitants)
        {
            if (h.ProchainOubli is not { } s) continue;
            s.Etat = EtatSouvenir.Oublie;
            s.OublieAuRessac = _nbRessacs;
            ev.Add(new SouvenirOublie(h, s));
        }
        ev.AddRange(OuvrirMaree());
        return Conclure(ev);
    }
}
