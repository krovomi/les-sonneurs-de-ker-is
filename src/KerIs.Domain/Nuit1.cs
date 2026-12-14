namespace KerIs.Domain;

/// <summary>Le contenu de la première nuit : la ville, ses habitants, leurs souvenirs et le paquet de ressac.</summary>
public static class Nuit1
{
    public const string Titre = "Nuit 1 · La marée des lavandières";

    /// <summary>Le prologue, lu à voix haute au lancement de la campagne (même texte que la planche et le dos de la boîte).</summary>
    public static IReadOnlyList<string> Prologue { get; } =
    [
        "Il y a mille ans, au bout de la Bretagne, la plus belle ville du monde dormait derrière une digue. Elle s'appelait Kêr-Is. Le roi Gradlon gardait à son cou la clé d'or des écluses… la seule qui retienne la mer.",
        "Une nuit de tempête, sa fille Ahès lui vola la clé. Elle ouvrit les portes. Et la mer entra… Kêr-Is disparut sous les vagues, avec ses tours, ses cloches et ses habitants.",
        "Depuis, chaque nuit de grande marée, la ville remonte. Un peu. On entend ses cloches sonner sous l'eau. Ses habitants sont toujours là… mais la mer leur prend leurs souvenirs, un à un.",
        "Vous êtes les Sonneurs, les derniers gardiens des cloches de Kêr-Is. Quelque part dans la mémoire de ces gens se cache le Chant de Kêr-Is, le seul qui fasse reculer la mer. Retrouvez-le. Avant qu'ils oublient tout…",
        "Cette nuit, la marée monte. Écoutez…",
    ];

    /// <summary>L'histoire d'ouverture de la nuit 1, racontée juste après le prologue.</summary>
    public const string Ouverture =
        "Le clocher de la cathédrale. Minuit. En bas, Kêr-Is sort de l'eau, ruisselante… et ses habitants rallument leurs lampes, comme si de rien n'était. " +
        "Cinq d'entre eux gardent, sans le savoir, une note du Chant de Kêr-Is. Retrouvez les cinq notes, devinez leur ordre, et sonnez le fragment avant que la marée n'atteigne 8. Avant que…";

    public const string LieuDeDepart = "cathedrale";

    /// <summary>La nuit 1 telle que la campagne la joue.</summary>
    public static ContenuNuit Contenu => new(1, Titre, Ouverture, LieuDeDepart, Lieux, Habitants, Mensonges, Rumeurs,
        [
            new("gwen_yann", "Faire parler Gwen de son fils Yann."),
            new("roi", "Obtenir un souvenir du roi Gradlon."),
            new("morgane_cle", "Faire raconter à Morgane la nuit de la clé d'or."),
        ],
        Faubourg: "port");

    /// <summary>Notes de naissance des Sonneurs, dans l'ordre des joueurs.</summary>
    public static IReadOnlyList<Note> NotesDeNaissance { get; } = [Note.Re, Note.La, Note.Sol, Note.Do, Note.Fa];

    /// <summary>Du plus bas au plus haut : quand un lieu est englouti, on fuit vers le suivant.</summary>
    public static IReadOnlyList<Lieu> Lieux() =>
    [
        new("port", "Le Port", 0, eau: 1),
        new("ecluse", "La Grande Écluse", 1, eau: 1),
        new("quai", "Le Quai des Pêcheurs", 2),
        new("tanneurs", "Les Tanneurs", 3),
        new("marche", "Le Marché", 4),
        new("cathedrale", "La Cathédrale", 5),
        new("palais", "Le Palais", 6),
    ];

    /// <summary>
    /// Le fragment de cette nuit est Ré Do La Sol Ré. Quatre souvenirs disent où va leur note ; celui de Maël ne le dit pas :
    /// sa place se déduit des quatre autres. Si un habitant ment (Bascule « Un habitant a menti »), c'est avec Maël qu'il échange.
    /// </summary>
    public static IReadOnlyList<Habitant> Habitants() =>
    [
        new("gwen", "Gwen", "lavandière", "port", 1,
        [
            new(0, "Je lavais le linge au lavoir du port, les pieds dans l'eau froide. Les mouettes volaient les chaussettes."),
            new(1, "Mon fils Yann avait les yeux de son père. Il voulait devenir sonneur, comme vous."),
            new(2, "Ma mère battait le linge en chantant le Chant de Kêr-Is. Après le premier Ré, sa voix tombait sur un Do.", Note.Do, 2),
            new(3, "Le soir de la tempête, j'ai vu une femme en robe violette courir vers les écluses."),
            new(4, "J'ai attaché mon battoir à mon poignet. Je ne sais plus pourquoi."),
        ]),
        new("mael", "Maël", "pêcheur", "quai", 0,
        [
            new(0, "Mon bateau s'appelait la Marie-Morgane. Il avait une voile rouge."),
            new(1, "Sur le quai, on chantait le Chant de Kêr-Is en remontant les filets. Je n'en gardais qu'un Sol, tenu longtemps, et je ne savais jamais où il tombait.", Note.Sol, 4),
            new(2, "Morgane, à l'écluse, me laissait passer après l'heure. Elle aime qu'on lui parle de la mer.", lien: "morgane"),
            new(3, "Les poissons ont fui vers le large trois jours avant la tempête."),
            new(4, "J'ai encore du sel sur les mains. Il ne part pas."),
        ]),
        new("guenole", "Frère Guénolé", "sonneur de la cathédrale", "cathedrale", 2,
        [
            new(0, "J'ai sonné les vêpres pendant quarante ans. Je connais chaque cloche par son prénom."),
            new(1, "Le roi venait prier seul, la nuit. Il parlait à la mer comme on parle à sa fille."),
            new(2, "Tanguy le tanneur sentait le chêne et la chaux. Il m'apportait le cuir des livres.", lien: "tanguy"),
            new(3, "Le Chant de Kêr-Is commençait par un Ré, grave, que je donnais à l'orgue avant la messe.", Note.Re, 1),
            new(4, "La grande cloche s'est tue la première. Elle s'appelait Marie."),
        ]),
        new("azilis", "Azilis", "marchande d'épices", "marche", 1,
        [
            new(0, "Mon étal sentait la cannelle et le poivre. Les enfants venaient voler des clous de girofle."),
            new(1, "Maël m'apportait des algues séchées pour la soupe du vendredi.", lien: "mael"),
            new(2, "Ma grand-mère fredonnait le Chant en pilant les épices. Au milieu, il y avait un La.", Note.La, 3),
            new(3, "Le safran de la fête venait de très loin. Il coûtait plus cher que l'or."),
            new(4, "Le dernier jour, personne n'a rien acheté. Tout le monde regardait la digue."),
        ]),
        new("tanguy", "Tanguy", "tanneur", "tanneurs", 2,
        [
            new(0, "Mes cuves de tan étaient au bout de la rue. On sentait mon métier depuis la cathédrale."),
            new(1, "Gwen lavait mes peaux au port. Elle ne se confie qu'à ceux qui demandent des nouvelles de Yann.", lien: "gwen"),
            new(2, "J'ai cousu la ceinture du roi. Elle avait une poche secrète, juste la taille d'une clé."),
            new(3, "Azilis me doit trois peaux de chèvre. Dites-lui que je n'ai pas oublié.", lien: "azilis"),
            new(4, "L'eau est montée par les égouts avant de passer la digue. Personne ne m'a cru."),
        ]),
        new("gradlon", "Le roi Gradlon", "roi de Kêr-Is", "palais", 2,
        [
            new(0, "J'ai bâti la digue avec mon père. Chaque pierre portait un nom."),
            new(1, "Morgane garde la Grande Écluse. C'est à elle que j'ai confié le chant des portes.", lien: "morgane"),
            new(2, "Ma fille aimait la mer plus que la ville. Je ne l'ai pas vu à temps."),
            new(3, "Frère Guénolé ne parle qu'à ceux qui ont sonné une cloche. Montrez-lui vos mains.", lien: "guenole"),
            new(4, "La clé d'or pesait à mon cou comme une pierre. Une nuit, elle n'y était plus."),
        ]),
        new("morgane", "Morgane", "gardienne de l'écluse", "ecluse", 1,
        [
            new(0, "Je graissais les engrenages des portes à la graisse de phoque. Ça sentait jusqu'au port."),
            new(1, "Le roi m'a appris à ouvrir les écluses à marée basse, jamais à marée haute."),
            new(2, "Maël passait toujours après l'heure. Je faisais semblant de ne pas le voir.", lien: "mael"),
            new(3, "Le Chant de Kêr-Is finit comme il commence, sur un Ré. C'est la note des portes qui se ferment.", Note.Re, 5),
            new(4, "Cette nuit-là, quelqu'un avait la clé d'or. Les portes se sont ouvertes toutes seules."),
        ]),
    ];

    private const string MerDHuile = "La mer retient son souffle. Rien de plus.";
    private const string Houle = "L'eau monte d'un cran dans les deux lieux les plus bas.";
    private const string GrandeMaree = "La marée monte de deux crans, sans dépasser 7, et chaque lieu déjà mouillé prend un cran d'eau.";
    private const string Brume = "Pas de murmures à la prochaine marée.";
    private const string ContreCourant = "L'eau baisse d'un cran dans le lieu le plus inondé.";
    private const string Cloches = "Chaque Sonneur a un souffle de plus à la prochaine marée.";
    private const string Accalmie = "Le vent tombe d'un coup : la marée ne monte pas à ce ressac.";
    private const string RefluxDeTempete = "La mer se retire d'un cran, mais sa vague de retour noie le lieu le plus bas.";

    /// <summary>
    /// Les trente cartes de ressac, en trois paquets mélangés à part : Calme aux marées 1 à 3, Houle de 4 à 6, Tempête à partir de 7.
    /// En Calme, la mer ne prend de souvenirs qu'aux habitants dont le lieu a de l'eau ; en Houle et en Tempête, à tous.
    /// La Tempête a les cartes les plus fortes, dans les deux sens.
    /// </summary>
    public static IReadOnlyList<CarteRessac> Ressacs() =>
    [
        new(TypeRessac.Calme, "Mer d'huile", MerDHuile, PaquetRessac.Calme),
        new(TypeRessac.Calme, "Mer d'huile", MerDHuile, PaquetRessac.Calme),
        new(TypeRessac.Calme, "Mer d'huile", MerDHuile, PaquetRessac.Calme),
        new(TypeRessac.Calme, "Mer d'huile", MerDHuile, PaquetRessac.Calme),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Calme),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Calme),
        new(TypeRessac.ContreCourant, "Contre-courant", ContreCourant, PaquetRessac.Calme),
        new(TypeRessac.ContreCourant, "Contre-courant", ContreCourant, PaquetRessac.Calme),
        new(TypeRessac.ClochesSousLeau, "Cloches sous l'eau", Cloches, PaquetRessac.Calme),
        new(TypeRessac.Brume, "Brume", Brume, PaquetRessac.Calme),

        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Houle),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Houle),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Houle),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Houle),
        new(TypeRessac.GrandeMaree, "Grande marée", GrandeMaree, PaquetRessac.Houle),
        new(TypeRessac.GrandeMaree, "Grande marée", GrandeMaree, PaquetRessac.Houle),
        new(TypeRessac.ContreCourant, "Contre-courant", ContreCourant, PaquetRessac.Houle),
        new(TypeRessac.Brume, "Brume", Brume, PaquetRessac.Houle),
        new(TypeRessac.ClochesSousLeau, "Cloches sous l'eau", Cloches, PaquetRessac.Houle),
        new(TypeRessac.RefluxDeTempete, "Reflux de tempête", RefluxDeTempete, PaquetRessac.Houle),

        new(TypeRessac.GrandeMaree, "Grande marée", GrandeMaree, PaquetRessac.Tempete),
        new(TypeRessac.GrandeMaree, "Grande marée", GrandeMaree, PaquetRessac.Tempete),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Tempete),
        new(TypeRessac.Houle, "Houle", Houle, PaquetRessac.Tempete),
        new(TypeRessac.ClochesSousLeau, "Cloches sous l'eau", Cloches, PaquetRessac.Tempete),
        new(TypeRessac.Brume, "Brume", Brume, PaquetRessac.Tempete),
        new(TypeRessac.Accalmie, "Accalmie", Accalmie, PaquetRessac.Tempete),
        new(TypeRessac.Accalmie, "Accalmie", Accalmie, PaquetRessac.Tempete),
        new(TypeRessac.RefluxDeTempete, "Reflux de tempête", RefluxDeTempete, PaquetRessac.Tempete),
        new(TypeRessac.RefluxDeTempete, "Reflux de tempête", RefluxDeTempete, PaquetRessac.Tempete),
    ];

    /// <summary>
    /// Les mensonges possibles. Le vrai ordre est fixé dès le début de la nuit : le menteur et Maël ont échangé leur place,
    /// le souvenir du menteur dit faux, et la Bascule révèle le démenti. Maël ne dit pas où tombe son Sol : il n'a donc jamais tort.
    /// </summary>
    public static IReadOnlyList<Mensonge> Mensonges { get; } =
    [
        new("gwen", "mael",
            "Gwen a menti pour garder le chant de sa mère : son Do n'est pas la deuxième note, c'est la quatrième. Le Sol de Maël vient juste après le premier Ré."),
        new("azilis", "mael",
            "Azilis a menti : le La de sa grand-mère n'est pas au milieu, il vient juste avant le dernier Ré. Le Sol de Maël prend le milieu."),
    ];

    /// <summary>Les trois retournements possibles de la nuit 1. Celui de la nuit est tiré au début, et dévoilé au troisième Ressac (ou à la première marée 5).</summary>
    public static Bascule Bascule(TypeBascule type, Mensonge? mensonge = null) => type switch
    {
        TypeBascule.Menteur => new(type, "Un habitant a menti", (mensonge ?? Mensonges[0]).Texte,
            "Quelqu'un, à Kêr-Is, ment sur la place de sa note. À la Bascule, on saura qui… si vous ne l'avez pas deviné avant."),
        TypeBascule.AhesPassee => new(type, "Ahès est passée",
            "Une silhouette en robe violette a traversé la ville… Deux souvenirs ancrés ont perdu leur perle, et chaque habitant se méfie un peu plus.",
            "Ahès rôde dans la ville. À la Bascule, ce que vous avez ancré pourrait ne pas tenir."),
        _ => new(TypeBascule.BasseMer, "La mer se retire",
            "D'un coup, la mer recule de deux crans et découvre les rues les plus basses. Profitez-en. Elle reviendra…",
            "À la Bascule, la mer reculera d'un coup. Gardez des souffles pour en profiter."),
    };

    /// <summary>Les vœux secrets : un par joueur, tirés au début de la nuit.</summary>
    public static IReadOnlyList<Voeu> Voeux { get; } =
    [
        new("gwen_yann", "Faire parler Gwen de son fils Yann."),
        new("deux_ancres", "Que la table ancre au moins deux souvenirs cette nuit."),
        new("appel", "Faire sonner l'Appel."),
        new("reflux", "Faire sonner le Reflux."),
        new("cinq_avant_bascule", "Réunir les cinq notes avant la Bascule."),
        new("roi", "Obtenir un souvenir du roi Gradlon."),
        new("cloche", "Faire tinter une cloche aux dés."),
        new("morgane_cle", "Faire raconter à Morgane la nuit de la clé d'or."),
        new("victoire_tot", "Gagner la nuit sans que la marée dépasse 5."),
        new("au_sec", "Gagner sans qu'aucun lieu ne soit englouti."),
    ];

    /// <summary>Ce que les signes peuvent aussi dire : des choses vraies de Kêr-Is, quand la mer n'a rien de plus utile à souffler.</summary>
    public static IReadOnlyList<string> Rumeurs { get; } =
    [
        "Sous le pont des Lavandières, la troisième pierre sonne creux.",
        "Le roi Gradlon parle à la mer la nuit, comme on parle à sa fille.",
        "Les poissons ont fui vers le large trois jours avant la tempête : la mer savait.",
        "Morgane ouvre les portes à marée basse, jamais à marée haute.",
        "La grande cloche s'appelait Marie. Elle s'est tue la première.",
        "Une femme en robe violette courait vers les écluses le soir de la tempête.",
    ];
}
