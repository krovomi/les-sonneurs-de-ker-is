namespace KerIs.Domain;

/// <summary>La Bascule : le retournement tiré au début de la nuit, dévoilé au troisième Ressac, ou plus tôt si la marée atteint 5.</summary>
public sealed partial class Nuit
{
    private readonly Mensonge? _mensonge;

    /// <summary>Le retournement de cette nuit. Les joueurs savent qu'il viendra, pas lequel ; un signe peut le souffler.</summary>
    public Bascule Bascule { get; }

    public bool BasculeFaite { get; private set; }

    private IReadOnlyList<Evenement> Basculer()
    {
        BasculeFaite = true;
        var ev = new List<Evenement> { new BasculeRevelee(Bascule) };
        switch (Bascule.Type)
        {
            case TypeBascule.Menteur when _mensonge is not null:
                // Le vrai ordre est fixé depuis le début : la Bascule ne fait que révéler le démenti.
                HabitantDe(_mensonge.Menteur).Souvenirs.First(s => s.Rang is not null).Dementi = _mensonge.Texte;
                break;
            case TypeBascule.AhesPassee:
                foreach (var s in Habitants.SelectMany(h => h.Souvenirs).Where(s => s.Etat == EtatSouvenir.Ancre).Take(2)) s.Etat = EtatSouvenir.Present;
                foreach (var h in Habitants) h.Mefiance = Math.Min(Habitant.MefianceMax, h.Mefiance + 1);
                break;
            case TypeBascule.BasseMer:
                Maree = Math.Max(1, Maree - 2);
                ev.Add(new MareeBaisse(Maree));
                ev.AddRange(BaisserEauLaPlusHaute());
                break;
        }
        ev.AddRange(OffrirLesPactes());
        return ev;
    }

    /// <summary>
    /// Un habitant ment sur la place de sa note : on échange tout de suite sa place et celle de l'autre.
    /// Le fragment à sonner est donc le vrai dès la première marée, et les signes disent la vérité.
    /// </summary>
    private void PoserLeVraiOrdre(Mensonge mensonge)
    {
        var menteur = HabitantDe(mensonge.Menteur).Souvenirs.First(s => s.Rang is not null);
        var autre = HabitantDe(mensonge.Autre).Souvenirs.First(s => s.Rang is not null);
        (menteur.Rang, autre.Rang) = (autre.Rang, menteur.Rang);
    }

    private Chant FragmentActuel() => new("fragment", Contenu.Numero == Campagne.Finale ? "Le Chant de Kêr-Is" : "Fragment du Chant de Kêr-Is",
        SouvenirsANote.OrderBy(s => s.Rang).Select(s => s.Note!.Value).ToList(), "La mer recule. La nuit est gagnée.",
        [.. Contenu.RangsDAccord.Select(r => r - 1)]);
}
