using KerIs.Application;
using KerIs.Domain;

namespace KerIs.Infrastructure;

/// <summary>Le conteur sans IA : des phrases écrites à la main. Il marche partout, hors ligne, et sert de repli à l'IA.</summary>
public sealed class ConteurEcrit : IConteur
{
    private int _tour;

    public Task<IReadOnlyList<string>> RaconterAsync(IReadOnlyList<Evenement> evenements, Nuit nuit, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(Lignes(evenements).ToList());

    public IEnumerable<string> Lignes(IReadOnlyList<Evenement> evenements)
    {
        foreach (var e in evenements)
            if (Ligne(e) is { } ligne) yield return ligne;
    }

    private string? Ligne(Evenement e) => e switch
    {
        NuitCommencee => Nuit1.Ouverture,
        MareeMonte { Cause: CauseMaree.Ressac, Carte: { } c } m => $"Ressac. {c.Titre} : {c.Texte} La marée monte à {m.Maree}.",
        MareeMonte { Cause: CauseMaree.Ressac } m => $"La mer pousse encore. La marée monte à {m.Maree}.",
        MareeMonte { Cause: CauseMaree.Vague } m => $"La vague frappe la digue. La marée monte à {m.Maree}.",
        MareeMonte { Cause: CauseMaree.DernierGlas } m => $"La mer s'engouffre par la fausse note. La marée atteint {m.Maree}.",
        MareeMonte m => $"La fausse note roule sous l'eau. La marée monte à {m.Maree}.",
        MareeBaisse { Carte: { } c } m => $"Ressac. {c.Titre} : {c.Texte} La marée redescend à {m.Maree}.",
        MareeBaisse m => $"La mer recule. La marée redescend à {m.Maree}.",
        MareeTient t => $"Ressac. {t.Carte.Titre} : {t.Carte.Texte} La marée reste à {t.Maree}.",
        MurmuresEtouffes => "La brume avale les murmures. Personne n'entend rien à cette marée.",
        MurmureGarde g => $"{g.Sonneur.Nom} garde son murmure. Le secret lui donne un souffle de plus.",
        MurmurePartage p => $"{p.Sonneur.Nom} le dit à la table : {p.Texte}",
        SonneurMarche m => Un($"{m.Sonneur.Nom} rejoint {Grammaire.Dans(m.Vers.Nom)}.", $"{m.Sonneur.Nom} traverse la ville jusqu'{Grammaire.A(m.Vers.Nom)}."),
        MefianceBaisse { Habitant.Mefiance: 0 } m => $"{m.Habitant.Nom} ne se méfie plus. Il est temps de parler.",
        MefianceBaisse m => $"{m.Habitant.Nom} se méfie un peu moins.",
        DesLances d => $"Les dés de nacre roulent devant {d.Habitant.Nom} : {string.Join(", ", d.Faces.Select(De.Nom))}.",
        SouvenirConfie c => Un($"{c.Habitant.Nom} ferme les yeux et se souvient.", $"{c.Habitant.Nom} parle tout bas.", $"{c.Habitant.Nom} vous confie ceci."),
        SouvenirAncre a => $"Une perle se pose dans la main de {a.Habitant.Nom}. Ce souvenir-là, la mer ne l'aura pas.",
        SouvenirOublie { Souvenir.Note: not null } o => $"La mer prend à {o.Habitant.Nom} un souvenir qui chantait. Une note du Chant est perdue.",
        SouvenirOublie o => Un($"{o.Habitant.Nom} oublie quelque chose. Un souvenir s'en va avec l'écume.", $"La mer reprend un souvenir à {o.Habitant.Nom}."),
        SouvenirRevenu r => $"Un souvenir remonte des profondeurs jusqu'à {r.Habitant.Nom}.",
        JetonCloche j => $"Une cloche tinte sous l'eau : un jeton cloche de plus ({j.Total}).",
        EauMonte m => $"L'eau monte {Grammaire.A(m.Lieu.Nom)} : {m.Lieu.Eau} sur 3.",
        EauBaisse b => $"L'eau se retire {Grammaire.De(b.Lieu.Nom)} : {b.Lieu.Eau} sur 3.",
        LieuEnglouti l => $"{l.Lieu.Nom} disparaît sous la mer.",
        HabitantFuit f => $"{f.Habitant.Nom} fuit vers {Grammaire.Dans(f.Vers.Nom)}.",
        SonneurFuit f => $"{f.Sonneur.Nom} remonte en courant jusqu'{Grammaire.A(f.Vers.Nom)}.",
        GlasSonne g => $"Le glas sonne. Les Sonneurs montent au clocher avec {g.SoufflesGardes} souffle{(g.SoufflesGardes > 1 ? "s" : "")} en réserve.",
        FausseNote f => $"Fausse note : {Notes.Partition(f.Suite)} ne mène à aucun chant.",
        ChantJoue c => $"Les cloches sonnent : {c.Chant.Nom}.",
        NotesReunies => "Les cinq notes du fragment sont retrouvées. Relisez les souvenirs : ils disent dans quel ordre les sonner.",
        PasChoisi p => $"{p.Sonneur.Nom} a choisi ses pas en secret.",
        PasDevoiles d => $"On dévoile les pas, dans l'ordre de la marée. {d.Ordre[0].Nom} ouvre la marche.",
        PasManque m => $"{m.Sonneur.Nom} voulait {Actions.Verbe(m.Action.Type)}, mais c'est impossible : {m.Raison} Ce pas ne coûte rien.",
        SonneurEcoute se => $"{se.Habitant.Nom} parle déjà à un autre Sonneur. {se.Sonneur.Nom} écoute en silence et garde son souffle.",
        GreveFouillee g => $"{g.Sonneur.Nom} fouille la grève {Grammaire.De(g.Lieu.Nom)}. Piochez une carte de grève.",
        BasculeRevelee b => $"Retournement : {b.Bascule.Titre}. {b.Bascule.Texte}",
        DernierGlasTente { Juste: true } => "Le Dernier Glas. Les cinq notes roulent sur la ville, et toutes sont justes.",
        DernierGlasTente => "Le Dernier Glas. Les cinq notes roulent sur la ville, mais l'une d'elles sonne faux.",
        VoeuAccompli v => $"{v.Joueur.Nom} sourit : son vœu secret est accompli.",
        SecretPartage sp => $"Une carte a parlé, et on le dit à toute la table : {sp.Texte}",
        NuitGagnee => "Le fragment monte du clocher et roule sur la ville. La mer hésite, puis recule. Kêr-Is respire jusqu'à la prochaine marée.",
        NuitPerdue => "La marée atteint 8. L'eau couvre les cloches une à une. Kêr-Is redescend sous la mer, et ses habitants oublient cette nuit.",
        _ => null,
    };

    private string Un(params string[] variantes) => variantes[_tour++ % variantes.Length];
}
