using KerIs.Domain;

namespace KerIs.Presentation;

/// <summary>
/// La fiche d'un personnage, lue avant d'ouvrir la nuit : de quoi se le figurer et savoir comment l'aborder.
/// Rien ici ne touche aux règles ni ne dit où tombe une note : c'est de l'ambiance, et une porte d'entrée vers les souvenirs.
/// </summary>
public sealed record Personnage(
    string Id,
    string Nom,
    int Age,
    string Metier,
    string Lieu,
    string Accroche,
    string Biographie,
    string PourLAborder,
    bool Rencontre = true)
{
    public string AgeEnLettres => $"{Age} ans";

    /// <summary>« Portrait de Gwen », « Portrait d'Ahès », « Portrait du roi Gradlon ».</summary>
    public string Portrait => Nom.StartsWith("Le ", StringComparison.Ordinal) ? $"Portrait du {Nom[3..]}"
        : "AEIOUÂÉÈÊ".Contains(Nom[0]) ? $"Portrait d'{Nom}" : $"Portrait de {Nom}";
}

public static class Personnages
{
    /// <summary>Les sept habitants de la première nuit, du Port au Palais, puis celle qu'on ne rencontre pas.</summary>
    public static IReadOnlyList<Personnage> Tous { get; } =
    [
        new("gwen", "Gwen", 45, "lavandière", "Le Port",
            "Les pieds dans l'eau froide, le battoir au poignet.",
            "Veuve d'un pêcheur, elle lave le linge de toute la ville au lavoir du port, et les mouettes lui volent les chaussettes. Son fils Yann avait les yeux de son père et rêvait de devenir sonneur, comme vous. Elle chante en battant le linge, comme sa mère avant elle.",
            "Elle se confie à ceux qui demandent des nouvelles de Yann."),
        new("mael", "Maël", 24, "pêcheur", "Le Quai des Pêcheurs",
            "Le plus jeune patron de barque du quai, la voile rouge.",
            "Sa barque s'appelle la Marie-Morgane. Rieur et franc, il passe l'écluse après l'heure, et la gardienne fait semblant de ne pas le voir. Il a vu les poissons fuir vers le large trois jours avant la tempête. Le sel ne part plus de ses mains.",
            "Il parle à tout le monde, sans méfiance. Ses souvenirs sont vrais, mais il ne sait jamais bien quand les choses arrivent."),
        new("tanguy", "Tanguy", 41, "tanneur", "Les Tanneurs",
            "On sent son métier depuis la cathédrale.",
            "Ses cuves de tan sont au bout de la rue, et il fournit le cuir des livres de la cathédrale. C'est lui qui a cousu la ceinture du roi. Il a vu l'eau monter par les égouts avant même qu'elle passe la digue, et personne ne l'a cru. Il n'oublie rien, surtout pas ce qu'on lui doit.",
            "Méfiant. Parlez-lui de ce qu'on lui doit, ou de ceux qu'il fréquente : Gwen, Azilis, le frère Guénolé."),
        new("azilis", "Azilis", 34, "marchande d'épices", "Le Marché",
            "Cannelle, poivre, et un safran plus cher que l'or.",
            "Fille d'une lignée de marchands au long cours, elle tient l'étal le plus parfumé du marché. Les enfants lui volent des clous de girofle et elle fait mine de ne rien voir. Le dernier jour, personne n'a rien acheté : tout le monde regardait la digue. Elle doit encore trois peaux de chèvre à Tanguy.",
            "Elle aime les bonnes affaires et les bonnes nouvelles. Elle se méfie un peu des étrangers."),
        new("guenole", "Frère Guénolé", 68, "sonneur de la cathédrale", "La Cathédrale",
            "Quarante ans de vêpres, et chaque cloche a un prénom.",
            "Moine bourru et fidèle, il a sonné les offices toute sa vie et ne laisse personne toucher aux cordes. Le roi vient prier seul auprès de lui, la nuit. Sa grande cloche, Marie, s'est tue la première.",
            "Il ne parle qu'à ceux qui ont sonné une cloche. Montrez-lui vos mains."),
        new("morgane", "Morgane", 27, "gardienne de l'écluse", "La Grande Écluse",
            "Les engrenages des portes sentent la graisse de phoque.",
            "Le roi lui a confié le chant des portes et lui a appris à ne jamais ouvrir à marée haute. Secrète et sauvage, elle connaît la mer mieux que personne en ville. Cette nuit-là, quelqu'un avait la clé d'or, et les portes se sont ouvertes toutes seules.",
            "Elle aime qu'on lui parle de la mer. Elle se tait dès qu'on parle de la clé d'or."),
        new("gradlon", "Le roi Gradlon", 72, "roi de Kêr-Is", "Le Palais",
            "La digue, la clé d'or, et une fille trop aimée.",
            "Il a bâti la digue avec son père, et chaque pierre porte un nom. Veuf, il a élevé seul sa fille Ahès, qui aimait la mer plus que la ville. La clé d'or des écluses pesait à son cou comme une pierre ; une nuit, elle n'y était plus. Triste et digne, il parle à la mer comme on parle à sa fille.",
            "Un roi ne se confie pas au premier venu. Ceux qui le servent, Morgane et le frère Guénolé, savent l'approcher."),
        new("ahes", "Ahès", 20, "fille du roi", "Partout et nulle part",
            "Une robe violette qui court vers les écluses.",
            "Belle et dangereuse, elle aimait la mer plus que la ville de son père. On dit qu'elle a pris la clé d'or. On ne la rencontre pas : on la croise, et elle sourit quand elle ment. Dans les nuits qui viennent, elle proposera des pactes.",
            "On ne lui parle pas. On la guette, et on se méfie de ce qu'elle laisse derrière elle.",
            Rencontre: false),
    ];

    public static Personnage? De(string id) => Tous.FirstOrDefault(p => p.Id == id);

    /// <summary>Les habitants qu'on peut rencontrer cette nuit, dans l'ordre de la ville, avec leur méfiance de départ.</summary>
    public static IReadOnlyList<(Personnage Fiche, int Mefiance)> DeLaNuit(IEnumerable<Habitant> habitants)
    {
        var parId = habitants.ToDictionary(h => h.Id, h => h.Mefiance);
        return [.. Tous.Where(p => parId.ContainsKey(p.Id)).Select(p => (p, parId[p.Id]))];
    }
}
