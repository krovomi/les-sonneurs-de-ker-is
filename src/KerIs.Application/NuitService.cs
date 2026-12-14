using KerIs.Domain;

namespace KerIs.Application;

public enum TonRecit { Conteur, Souvenir, Alerte, Victoire, Defaite }

/// <summary>Une ligne du récit affiché sur la tablette.</summary>
public sealed record LigneDeRecit(string Texte, TonRecit Ton);

/// <summary>
/// Cas d'usage de la nuit jouable : applique une commande au moteur, puis fait raconter ce qui s'est passé.
/// La tablette héberge la partie, hors ligne ; les joueurs se la passent.
/// </summary>
public sealed class NuitService(IFabriqueConteur fabrique)
{
    private readonly List<LigneDeRecit> _recit = [];
    private IConteur? _conteur;

    public Nuit? Nuit { get; private set; }

    /// <summary>Tout le récit de la nuit, du plus ancien au plus récent.</summary>
    public IReadOnlyList<LigneDeRecit> Recit => _recit;

    public Task<IReadOnlyList<LigneDeRecit>> CommencerAsync(IReadOnlyList<string> noms, int graine, ReglagesConteur? reglages = null,
        int nuitDeLaCampagne = Nuit.NuitDesSurprises, CancellationToken ct = default, EtatCampagne? campagne = null)
    {
        var nuit = new Nuit(noms, new HasardGraine(graine), nuitDeLaCampagne, Campagne.Nuit(nuitDeLaCampagne), campagne);
        _conteur = fabrique.Creer(reglages);
        _recit.Clear();
        Nuit = nuit;
        return RaconterAsync(nuit.Commencer(), ct);
    }

    public Task<IReadOnlyList<LigneDeRecit>> RecevoirMurmureAsync(bool garder, CancellationToken ct = default) => Jouer(n => n.RecevoirMurmure(garder), ct);
    public Task<IReadOnlyList<LigneDeRecit>> MarcherAsync(int sonneur, string lieu, CancellationToken ct = default) => Jouer(n => n.Marcher(sonneur, lieu), ct);
    public Task<IReadOnlyList<LigneDeRecit>> ParlerAsync(int sonneur, string habitant, CancellationToken ct = default) => Jouer(n => n.Parler(sonneur, habitant), ct);
    public Task<IReadOnlyList<LigneDeRecit>> ConvaincreAsync(int sonneur, string habitant, CancellationToken ct = default) => Jouer(n => n.Convaincre(sonneur, habitant), ct);
    public Task<IReadOnlyList<LigneDeRecit>> AncrerAsync(int sonneur, string habitant, CancellationToken ct = default) => Jouer(n => n.Ancrer(sonneur, habitant), ct);
    public Task<IReadOnlyList<LigneDeRecit>> SonnerLeGlasAsync(CancellationToken ct = default) => Jouer(n => n.SonnerLeGlas(), ct);
    public Task<IReadOnlyList<LigneDeRecit>> JouerNoteAsync(Note note, CancellationToken ct = default) => Jouer(n => n.JouerNote(note), ct);
    public Task<IReadOnlyList<LigneDeRecit>> LaisserMonterLaMareeAsync(CancellationToken ct = default) => Jouer(n => n.LaisserMonterLaMaree(), ct);
    public Task<IReadOnlyList<LigneDeRecit>> RepondreAuDernierMotAsync(bool sauver, CancellationToken ct = default) => Jouer(n => n.RepondreAuDernierMot(sauver), ct);
    public Task<IReadOnlyList<LigneDeRecit>> FouillerAsync(int sonneur, CancellationToken ct = default) => Jouer(n => n.Fouiller(sonneur), ct);
    public Task<IReadOnlyList<LigneDeRecit>> JouerAccordAsync(Note premiere, Note seconde, CancellationToken ct = default) => Jouer(n => n.JouerAccord(premiere, seconde), ct);

    /// <summary>La réponse au pacte d'Ahès : rien n'est raconté, personne ne doit savoir.</summary>
    public void RepondreAuPacte(int sonneur, bool signer) => (Nuit ?? throw PasDeNuit()).RepondreAuPacte(sonneur, signer);

    public Task<IReadOnlyList<LigneDeRecit>> EcouterAsync(int sonneur, string habitant, CancellationToken ct = default) => Jouer(n => n.Ecouter(sonneur, habitant), ct);

    // ------------------------------------------------------------------ Le Pas en secret

    /// <summary>Ajoute une action au plan secret d'un Sonneur. Rien n'est raconté : personne ne doit l'entendre.</summary>
    public void Prevoir(int sonneur, TypeAction type, string cible = "", int souvenir = -1) => (Nuit ?? throw PasDeNuit()).Prevoir(sonneur, type, cible, souvenir);

    public void Retirer(int sonneur, int index) => (Nuit ?? throw PasDeNuit()).Retirer(sonneur, index);

    public Task<IReadOnlyList<LigneDeRecit>> ChoisirEnSecretAsync(int sonneur, CancellationToken ct = default) => Jouer(n => n.ChoisirEnSecret(sonneur), ct);

    /// <summary>Le sablier est vide : la tablette dévoile les pas et le conteur les raconte, un par un.</summary>
    public Task<IReadOnlyList<LigneDeRecit>> DevoilerAsync(CancellationToken ct = default) => Jouer(n => n.Devoiler(), ct);

    public Task<IReadOnlyList<LigneDeRecit>> TenterLeDernierGlasAsync(IReadOnlyList<Note> notes, CancellationToken ct = default) =>
        Jouer(n => n.TenterLeDernierGlas(notes), ct);

    // ------------------------------------------------------------------ Les signes sous l'encre

    /// <summary>Ce que cache un signe cette nuit. Le texte ne va pas au récit : seul celui qui tient la carte le lit.</summary>
    public string LireSigne(Signe signe)
    {
        var nuit = Nuit ?? throw PasDeNuit();
        return nuit.LireSigne(signe).OfType<SecretRevele>().Select(e => e.Texte).FirstOrDefault() ?? "";
    }

    public Task<IReadOnlyList<LigneDeRecit>> DireALaTableAsync(string texte, CancellationToken ct = default) => Jouer(n => n.DireALaTable(texte), ct);

    private Task<IReadOnlyList<LigneDeRecit>> Jouer(Func<Nuit, IReadOnlyList<Evenement>> commande, CancellationToken ct)
    {
        var nuit = Nuit ?? throw PasDeNuit();
        return RaconterAsync(commande(nuit), ct); // une règle refusée remonte telle quelle (KerIsException) et ne change rien
    }

    private static KerIsException PasDeNuit() => new("pas_de_nuit", "Commencez d'abord une nuit.");

    private async Task<IReadOnlyList<LigneDeRecit>> RaconterAsync(IReadOnlyList<Evenement> evenements, CancellationToken ct)
    {
        var ton = evenements.Any(e => e is NuitGagnee) ? TonRecit.Victoire
            : evenements.Any(e => e is NuitPerdue) ? TonRecit.Defaite
            : evenements.Any(e => e is DernierMot or FausseNote or LieuEnglouti or BasculeRevelee or MareeMonte { Cause: not CauseMaree.Ressac }) ? TonRecit.Alerte
            : TonRecit.Conteur;
        var lignes = new List<LigneDeRecit>();
        var recit = await _conteur!.RaconterAsync(evenements, Nuit!, ct);
        lignes.AddRange(recit.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => new LigneDeRecit(t.Trim(), ton)));
        foreach (var e in evenements)
        {
            var (h, s) = e switch
            {
                SouvenirConfie c => (c.Habitant, c.Souvenir),
                SouvenirRevenu r => (r.Habitant, r.Souvenir),
                SouvenirRepeche p => (p.Habitant, p.Souvenir),
                _ => (null, null),
            };
            if (h is not null) lignes.Add(new LigneDeRecit($"{h.Nom} : « {s!.Texte} »", TonRecit.Souvenir));
            // Le dernier mot : seulement le début du souvenir, mot pour mot, que l'IA ne doit jamais réécrire.
            if (e is DernierMot d) lignes.Add(new LigneDeRecit($"{d.Habitant.Nom}, une dernière fois : « {d.Extrait} »", TonRecit.Souvenir));
        }
        _recit.AddRange(lignes);
        return lignes;
    }
}
