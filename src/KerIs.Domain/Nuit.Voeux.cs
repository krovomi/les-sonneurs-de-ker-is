namespace KerIs.Domain;

/// <summary>Les vœux secrets : vérifiés après chaque action, annoncés une seule fois quand ils sont accomplis.</summary>
public sealed partial class Nuit
{
    private readonly HashSet<string> _chantsSonnes = [];
    private bool? _notesReunisAvantLaBascule;
    private bool _clocheAuxDes;
    private bool _unLieuEnglouti;

    /// <summary>
    /// Les vœux de toutes les nuits, ajoutés aux vœux propres à la nuit à partir de la deuxième.
    /// Les coffrets en apportent de nouveaux : repêcher, tourner une clé, frapper un accord.
    /// </summary>
    private IReadOnlyList<Voeu> VoeuxCommuns()
    {
        var voeux = new List<Voeu>
        {
            new("deux_ancres", "Que la table ancre au moins deux souvenirs cette nuit."),
            new("appel", "Faire sonner l'Appel."),
            new("reflux", "Faire sonner le Reflux."),
            new("cloche", "Faire tinter une cloche aux dés."),
            new("victoire_tot", "Gagner la nuit sans que la marée dépasse 5."),
            new("au_sec", "Gagner sans qu'aucun lieu ne soit englouti."),
        };
        if (AvecBascule) voeux.Add(new("cinq_avant_bascule", "Réunir toutes les notes du fragment avant la Bascule."));
        if (AvecPlongee) voeux.Add(new("repecher", "Repêcher un souvenir dans la ville engloutie."));
        if (AvecPlongee) voeux.Add(new("sans_revenant", "Plonger au moins une fois, sans que personne ne devienne un Revenant."));
        if (AvecCles) voeux.Add(new("cle", "Tourner au moins deux clés différentes cette nuit."));
        if (Contenu.RangsDAccord.Count > 0) voeux.Add(new("accord", "Frapper un accord juste, à deux mains."));
        return voeux;
    }

    public bool VoeuReussi(Voeu voeu) => voeu.Id switch
    {
        _ when voeu.Id.StartsWith("confie:", StringComparison.Ordinal) => VoeuDeSouvenir(voeu.Id),
        "repecher" => _repeches > 0,
        "sans_revenant" => Phase == Phase.Gagnee && _plongees > 0 && !_unRevenant,
        "cle" => _clesTournees.Count >= 2,
        "accord" => _accordDansUnChant,
        "gwen_yann" => HabitantDe("gwen").Souvenirs[1].Etat == EtatSouvenir.Livre,
        "deux_ancres" => PerlesAuDepart - Perles >= 2,
        "appel" => _chantsSonnes.Contains(Chants.Appel.Id),
        "reflux" => RefluxChante,
        "cinq_avant_bascule" => _notesReunisAvantLaBascule == true,
        "roi" => _carnet.Any(e => e.Habitant.Id == "gradlon"),
        "cloche" => _clocheAuxDes,
        "morgane_cle" => HabitantDe("morgane").Souvenirs[4].Etat == EtatSouvenir.Livre,
        "victoire_tot" => Phase == Phase.Gagnee && Maree <= 5,
        "au_sec" => Phase == Phase.Gagnee && !_unLieuEnglouti,
        _ => false,
    };

    /// <summary>« confie:gwen:1 » : que ce souvenir de cet habitant ait été confié (ou repêché) cette nuit.</summary>
    private bool VoeuDeSouvenir(string id)
    {
        var parts = id.Split(':');
        if (parts.Length != 3 || !int.TryParse(parts[2], out var index)) return false;
        var h = Habitants.FirstOrDefault(x => x.Id == parts[1]);
        return h is not null && index < h.Souvenirs.Count && h.Souvenirs[index].Etat == EtatSouvenir.Livre;
    }

    private IReadOnlyList<Evenement> Conclure(IReadOnlyList<Evenement> ev)
    {
        if (!AvecVoeux) return ev;
        var nouveaux = Joueurs.Where(j => !j.Accompli && VoeuReussi(j.Voeu)).ToList();
        if (nouveaux.Count == 0) return ev;
        foreach (var j in nouveaux) j.Accompli = true;
        return [.. ev, .. nouveaux.Select(j => new VoeuAccompli(j))];
    }
}
