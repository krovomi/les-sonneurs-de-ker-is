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

    // Le ton : celui d'une bande-annonce, d'un film de marée et de légende. Des phrases courtes, des silences,
    // et parfois une phrase qui reste en suspens… Les faits (chiffres, lieux, noms) restent toujours exacts.
    private string? Ligne(Evenement e) => e switch
    {
        NuitCommencee c => c.Ouverture == "" ? Nuit1.Ouverture : c.Ouverture,
        HeritageRendu h => $"Les nuits gagnées n'ont pas été vaines. La ville vous rend {h.Notes} note{(h.Notes > 1 ? "s" : "")} du Chant, déjà dans le carnet… Il reste le plus dur.",
        AccordFrappe a => $"Deux mains, deux cloches : {Notes.Nom(a.Premiere)} et {Notes.Nom(a.Seconde)} sonnent ensemble. Un accord…",
        SonneurPlonge p => Un($"{p.Sonneur.Nom} prend une grande inspiration… et plonge {Grammaire.De(p.Depuis.Nom)} dans la ville engloutie.",
            $"L'eau se referme sur {p.Sonneur.Nom}. En bas, les lampes de Kêr-Is brûlent encore…"),
        SonneurRemonte r => $"{r.Sonneur.Nom} remonte, crache l'eau salée, et reprend pied {Grammaire.A(r.Vers.Nom)}.",
        SouvenirRepeche p => $"Dans la ville engloutie, {p.Sonneur.Nom} trouve un souvenir que la mer avait pris {Grammaire.A(p.Habitant.Nom)}. Il le lui rend… et {Grammaire.Dans(p.Habitant.Nom)} se souvient.",
        SonneurAide { Air: true } a => $"{a.Sonneur.Nom} partage son air avec {a.Aide.Nom}, sous l'eau. Deux bulles, deux souffles…",
        SonneurAide a => $"{a.Sonneur.Nom} prend la main {Grammaire.De(a.Aide.Nom)}. À la prochaine marée, un souffle de plus pour lui.",
        DevenuRevenant r => $"{r.Sonneur.Nom} n'a plus d'air. Ses yeux s'éteignent… puis se rallument, verts comme le verre. Un Revenant. Il ne parlera plus aux vivants… sauf si l'Appel sonne.",
        RevenantRappele r => $"L'Appel roule sous l'eau. {r.Sonneur.Nom} ouvre les yeux, tousse… et revient parmi les vivants.",
        CleTournee { Cle: Cle.Loupe, Vu: { } vu } c => $"{c.Sonneur.Nom} pose la Loupe sur l'écran. Le passé remonte… {vu}",
        CleTournee c => $"{c.Sonneur.Nom} tourne {Cles.Nom(c.Cle)}. Trois tours. Quelque part, un mécanisme très ancien se remet en marche…",
        PacteOffert => "Quelque part dans la ville, une voix douce murmure à l'oreille d'un Sonneur. Une odeur de violette… et plus rien.",
        PacteRepondu => null,
        MareeMonte { Cause: CauseMaree.Ressac, Carte: { } c } m => Un(
            $"Ressac. {c.Titre}. {c.Texte} Et la marée monte à {m.Maree}…",
            $"Au loin, la mer se retourne. {c.Titre} : {c.Texte} La marée monte à {m.Maree}. Elle ne s'arrêtera pas là…"),
        MareeMonte { Cause: CauseMaree.Ressac } m => $"La mer pousse encore, sans un bruit. La marée monte à {m.Maree}…",
        MareeMonte { Cause: CauseMaree.Vague } m => $"La vague frappe la digue. Une fois. La marée monte à {m.Maree}…",
        MareeMonte { Cause: CauseMaree.DernierGlas } m => $"La fausse note roule sous l'eau… et la mer s'engouffre. La marée atteint {m.Maree}.",
        MareeMonte m => $"La fausse note roule sous l'eau. Quelque chose, en bas, l'a entendue… La marée monte à {m.Maree}.",
        MareeBaisse { Carte: { } c } m => $"Ressac. {c.Titre}. {c.Texte} La marée redescend à {m.Maree}. Pour combien de temps…",
        MareeBaisse m => $"La mer recule. Elle hésite… La marée redescend à {m.Maree}.",
        MareeTient t => $"Ressac. {t.Carte.Titre}. {t.Carte.Texte} La marée reste à {t.Maree}. Le silence, avant…",
        MurmuresEtouffes => "La brume tombe sur Kêr-Is. Plus un murmure. Plus rien. Seulement l'eau qui attend…",
        MurmureGarde g => $"{g.Sonneur.Nom} garde son murmure. Le secret donne un souffle de plus, et il ne sera pas répété…",
        MurmurePartage p => $"{p.Sonneur.Nom} le dit à la table : {p.Texte} Quelque part, une cloche tinte pour vous.",
        SonneurMarche m => Un($"{m.Sonneur.Nom} rejoint {Grammaire.Dans(m.Vers.Nom)}. Les pavés luisent encore…",
            $"{m.Sonneur.Nom} traverse la ville jusqu'{Grammaire.A(m.Vers.Nom)}, entre les lampes qui se rallument…"),
        MefianceBaisse { Habitant.Mefiance: 0 } m => $"{m.Habitant.Nom} baisse la garde. Le regard change… Il est temps de parler.",
        MefianceBaisse m => Un($"{m.Habitant.Nom} se méfie un peu moins. Un peu…", $"{m.Habitant.Nom} hésite, puis se détourne moins vite."),
        DesLances d => $"Les dés de nacre roulent devant {Grammaire.Dans(d.Habitant.Nom)}… {string.Join(", ", d.Faces.Select(De.Nom))}.",
        SouvenirConfie c => Un($"{c.Habitant.Nom} ferme les yeux. Et se souvient…", $"{c.Habitant.Nom} parle tout bas, comme si la mer pouvait entendre…",
            $"{c.Habitant.Nom} vous regarde longtemps. Puis vous confie ceci…"),
        SouvenirAncre { ParLeFil: true } a => $"{Dons.Titre(Don.Brodeuse)} passe un fil d'argent autour du souvenir {Grammaire.De(a.Habitant.Nom)}. Sans perle. Et la mer ne l'aura pas…",
        SouvenirAncre a => $"Une perle se pose dans la main {Grammaire.De(a.Habitant.Nom)}. Ce souvenir-là… la mer ne l'aura pas.",
        SouvenirOublie { Souvenir.Note: not null } o => $"La mer prend {Grammaire.A(o.Habitant.Nom)} un souvenir qui chantait. Une note du Chant est perdue… peut-être pour toujours.",
        SouvenirOublie o => Un($"{o.Habitant.Nom} s'arrête au milieu d'une phrase. Le reste… s'en va avec l'écume.",
            $"La mer reprend un souvenir {Grammaire.A(o.Habitant.Nom)}. Sans bruit."),
        DernierMot d => $"Ressac. La mer approche {Grammaire.De(d.Habitant.Nom)}… Une dernière fois, un souvenir remonte à ses lèvres. Une perle, vite… ou laissez-le partir.",
        SouvenirSauve s => $"Une perle tombe dans sa main, juste à temps. {s.Habitant.Nom} serre le poing… ce souvenir-là restera.",
        DernierMotPerdu p => $"Personne ne bouge. {p.Habitant.Nom} sourit, un peu perdu… et la phrase s'efface.",
        FausseNoteRetenue c => $"Mais {c.Chanteuse.Nom}, la Chanteuse, reprend la note dans sa voix… et la mer, trompée, ne monte pas.",
        VagueApaisee v => $"{v.Pecheur.Nom}, le Pêcheur, a vu venir la vague. Il la laisse passer… elle meurt en écume.",
        SouvenirRevenu r => $"Des profondeurs, quelque chose remonte… jusqu'{Grammaire.A(r.Habitant.Nom)}. Un souvenir revient.",
        JetonCloche j => $"Sous l'eau, une cloche tinte. Une seule… Un jeton cloche de plus ({j.Total}).",
        EauMonte m => $"L'eau monte {Grammaire.A(m.Lieu.Nom)} : {m.Lieu.Eau} sur 3. Elle lèche déjà les seuils…",
        EauBaisse b => $"L'eau se retire {Grammaire.De(b.Lieu.Nom)} : {b.Lieu.Eau} sur 3. Elle laisse des algues aux portes.",
        LieuEnglouti l => $"{l.Lieu.Nom}… disparaît sous la mer. Les lampes s'éteignent une à une.",
        HabitantFuit f => $"{f.Habitant.Nom} fuit vers {Grammaire.Dans(f.Vers.Nom)} sans se retourner.",
        SonneurFuit f => $"{f.Sonneur.Nom} remonte en courant jusqu'{Grammaire.A(f.Vers.Nom)}. Derrière, l'eau gagne…",
        GlasSonne g => $"Le glas sonne. Les Sonneurs montent au clocher avec {g.SoufflesGardes} souffle{(g.SoufflesGardes > 1 ? "s" : "")} en réserve… et la mer écoute.",
        FausseNote f => $"Fausse note. {Notes.Partition(f.Suite)}… ne mène à aucun chant.",
        ChantJoue c => $"Les cloches sonnent. {c.Chant.Nom}. Et pendant un instant, la mer se tait…",
        NotesReunies r => $"Les {Nombre(r.Nombre)} notes du fragment sont là. Toutes. Relisez le carnet : les souvenirs disent où va chaque note… et la dernière se devine.",
        PasChoisi p => $"{p.Sonneur.Nom} a choisi ses pas en secret.",
        PasDevoiles d => $"On dévoile les pas, dans l'ordre de la marée. {d.Ordre[0].Nom} ouvre la marche…",
        PasManque m => $"{m.Sonneur.Nom} voulait {Actions.Verbe(m.Action.Type)}… mais c'est impossible : {m.Raison} Ce pas ne coûte rien.",
        SonneurEcoute se => $"{se.Habitant.Nom} parle déjà à un autre Sonneur. {se.Sonneur.Nom} reste dans l'ombre, écoute… et garde son souffle.",
        GreveFouillee g => $"{g.Sonneur.Nom} fouille la grève {Grammaire.De(g.Lieu.Nom)}. Sous les galets, quelque chose… Piochez une carte de grève ; une carte noyée ou de braise se lit avec « Signes ».",
        BasculeRevelee b => $"Retournement : {b.Bascule.Titre}. {b.Bascule.Texte} Rien ne sera plus comme avant…",
        DernierGlasTente { Juste: true } d => $"Le Dernier Glas. {Majuscule(Nombre(d.Notes.Count))} notes roulent sur la ville… et toutes sont justes.",
        DernierGlasTente d => $"Le Dernier Glas. {Majuscule(Nombre(d.Notes.Count))} notes roulent sur la ville… mais l'une d'elles sonne faux.",
        VoeuAccompli v => $"{v.Joueur.Nom} sourit, sans rien dire. Un vœu secret vient de s'accomplir…",
        SecretPartage sp => $"Une carte a parlé. Et cette fois, on le dit à toute la table : {sp.Texte}",
        NuitGagnee => "Le fragment monte du clocher et roule sur la ville. La mer hésite… puis recule. Kêr-Is respire. Jusqu'à la prochaine marée…",
        NuitPerdue => "La marée atteint 8. L'eau couvre les cloches, une à une… Kêr-Is redescend sous la mer. Et ses habitants oublient cette nuit. Et vous.",
        _ => null,
    };

    private string Un(params string[] variantes) => variantes[_tour++ % variantes.Length];

    private static string Nombre(int n) => n switch { 4 => "quatre", 5 => "cinq", 6 => "six", 7 => "sept", _ => n.ToString() };

    private static string Majuscule(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
