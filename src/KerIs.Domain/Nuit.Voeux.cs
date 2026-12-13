namespace KerIs.Domain;

/// <summary>Les vœux secrets : vérifiés après chaque action, annoncés une seule fois quand ils sont accomplis.</summary>
public sealed partial class Nuit
{
    private readonly HashSet<string> _chantsSonnes = [];
    private bool? _notesReunisAvantLaBascule;
    private bool _clocheAuxDes;
    private bool _unLieuEnglouti;

    public bool VoeuReussi(Voeu voeu) => voeu.Id switch
    {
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

    private IReadOnlyList<Evenement> Conclure(IReadOnlyList<Evenement> ev)
    {
        if (!AvecVoeux) return ev;
        var nouveaux = Joueurs.Where(j => !j.Accompli && VoeuReussi(j.Voeu)).ToList();
        if (nouveaux.Count == 0) return ev;
        foreach (var j in nouveaux) j.Accompli = true;
        return [.. ev, .. nouveaux.Select(j => new VoeuAccompli(j))];
    }
}
