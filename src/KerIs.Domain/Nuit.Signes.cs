namespace KerIs.Domain;

/// <summary>
/// Les signes sous l'encre des cartes noyées et des cartes de braise. On montre le signe à l'appli :
/// le moteur choisit ce qu'il cache cette nuit, selon l'état de la ville, et la même carte ne dit jamais deux fois la même chose.
/// </summary>
public sealed partial class Nuit
{
    private readonly Dictionary<Signe, int> _decalageSignes;
    private readonly Dictionary<Signe, HashSet<string>> _ditsParSigne = [];

    /// <summary>Signes que la table a le droit de lire : un par grève fouillée.</summary>
    public int LecturesDeSignes { get; internal set; }

    /// <summary>
    /// Ce que le signe cache maintenant. Il faut avoir fouillé la grève : chaque fouille donne une lecture.
    /// Seul celui qui tient la carte le lit ; il choisit ensuite de le dire ou non.
    /// </summary>
    public IReadOnlyList<Evenement> LireSigne(Signe signe)
    {
        if (Phase is Phase.Preparation) throw new KerIsException("phase", "La nuit n'a pas commencé.");
        if (Finie) throw new KerIsException("phase", "La nuit est finie.");
        if (LecturesDeSignes == 0) throw new KerIsException("pas_de_carte", "Aucune carte à lire : fouillez d'abord la grève pendant le Pas.");
        LecturesDeSignes--;
        if (!_ditsParSigne.TryGetValue(signe, out var dits)) _ditsParSigne[signe] = dits = [];
        var faits = SecretsPossibles();
        var depart = _decalageSignes[signe] + dits.Count;
        var texte = Enumerable.Range(0, faits.Count).Select(k => faits[(depart + k) % faits.Count]).FirstOrDefault(f => !dits.Contains(f))
                    ?? "La mer se tait : ce signe n'a plus rien à dire cette nuit.";
        dits.Add(texte);
        return [new SecretRevele(signe, texte)];
    }

    /// <summary>Un secret lu sur une carte, dit à toute la table : il entre au journal.</summary>
    public IReadOnlyList<Evenement> DireALaTable(string texte)
    {
        if (Phase is Phase.Preparation || Finie) throw new KerIsException("phase", "Ce n'est pas le moment.");
        if (string.IsNullOrWhiteSpace(texte)) return [];
        _journal.Add(texte.Trim());
        return [new SecretPartage(texte.Trim())];
    }

    /// <summary>Les faits que peut souffler un signe : la Bascule à venir, la place des notes, ce que la mer va prendre, qui aide à convaincre qui.</summary>
    private List<string> SecretsPossibles()
    {
        var faits = new List<string>();
        if (AvecBascule && !BasculeFaite) faits.Add(Bascule.Indice);
        faits.AddRange(Habitants.SelectMany(h => h.Souvenirs.Where(s => s.Rang is not null && s.Disponible && s.Etat != EtatSouvenir.Livre)
            .Select(s => $"La note que garde {Grammaire.Dans(h.Nom)} est la {OrdinalFeminin(s.Rang!.Value)} du fragment.")));
        faits.AddRange(IndicesDeNotes());
        faits.AddRange(IndicesDOubli());
        faits.AddRange(IndicesDeLiens());
        faits.AddRange(IndicesDeMer());
        faits.AddRange(Contenu.Rumeurs);
        return faits;
    }
}
