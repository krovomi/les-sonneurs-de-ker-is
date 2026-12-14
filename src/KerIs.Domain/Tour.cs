namespace KerIs.Domain;

/// <summary>Ce qu'un Sonneur peut prévoir pendant le Pas, en secret, avant le dévoilement.</summary>
public enum TypeAction { Marcher, Parler, Convaincre, Ancrer, Fouiller, Ecouter, Plonger, Remonter, Repecher, Aider, PoserCle }

/// <summary>
/// Une action choisie en secret. La cible est un lieu (Marcher), un habitant, un Sonneur (Aider, son numéro),
/// une clé (PoserCle : ecluse, loupe ou porte), ou rien (Fouiller, Plonger, Remonter).
/// Pour Ancrer, <paramref name="Souvenir"/> dit quel souvenir protéger (0 pour le plus ancien).
/// </summary>
public sealed record ActionPrevue(TypeAction Type, string Cible = "", int Souvenir = -1)
{
    public int Cout => Actions.Cout(Type);
}

public static class Actions
{
    /// <summary>Souffles de chaque action. Écouter est gratuit : c'est l'Oreille d'un duo qui parle bas.</summary>
    public static int Cout(TypeAction type) => type switch
    {
        TypeAction.Convaincre or TypeAction.Plonger => 2,
        TypeAction.Ecouter => 0,
        _ => 1,
    };

    public static string Verbe(TypeAction type) => type switch
    {
        TypeAction.Marcher => "marcher",
        TypeAction.Parler => "parler",
        TypeAction.Convaincre => "convaincre",
        TypeAction.Ancrer => "ancrer un souvenir",
        TypeAction.Fouiller => "fouiller la grève",
        TypeAction.Ecouter => "écouter",
        TypeAction.Plonger => "plonger",
        TypeAction.Remonter => "remonter",
        TypeAction.Repecher => "repêcher un souvenir",
        TypeAction.Aider => "aider",
        TypeAction.PoserCle => "poser une clé",
        _ => type.ToString(),
    };
}

/// <summary>Le retournement de la nuit, préparé dès le début et dévoilé au troisième Ressac, ou plus tôt si la marée atteint 5.</summary>
public enum TypeBascule { Menteur, AhesPassee, BasseMer }

/// <summary>Le retournement tiré pour cette nuit. L'indice, c'est ce qu'un signe peut en souffler avant qu'il arrive.</summary>
public sealed record Bascule(TypeBascule Type, string Titre, string Texte, string Indice);

/// <summary>
/// Un habitant qui a menti sur la place de sa note. Le vrai ordre est fixé dès le début de la nuit :
/// le souvenir du menteur dit faux, et la Bascule révèle le démenti.
/// </summary>
public sealed record Mensonge(string Menteur, string Autre, string Texte);

/// <summary>Un petit but personnel et secret. Réussi, il vaut un autocollant d'héritage au nom du joueur.</summary>
public sealed record Voeu(string Id, string Texte);

/// <summary>
/// Une personne à la table. Jusqu'à 5, chacun a son Sonneur ; de 6 à 10, deux joueurs partagent un Sonneur :
/// l'un est le Pas (il choisit les actions), l'autre l'Oreille (il écoute les habitants). Ils échangent à chaque marée.
/// </summary>
public sealed class Joueur(string nom, int sonneur, Voeu voeu)
{
    public string Nom { get; } = nom;

    /// <summary>Numéro du Sonneur que ce joueur fait vivre.</summary>
    public int Sonneur { get; } = sonneur;

    public Voeu Voeu { get; } = voeu;
    public bool Accompli { get; internal set; }
}

/// <summary>Les douze signes cachés sous l'encre des cartes noyées et des cartes de braise.</summary>
public enum Signe { Cloche, Cle, Poisson, Coiffe, Battoir, Ancre, Mouette, Lanterne, Chene, Epi, Coquille, Couronne }

public static class Signes
{
    public static IReadOnlyList<Signe> Tous { get; } = Enum.GetValues<Signe>();

    public static string Nom(Signe s) => s switch
    {
        Signe.Cloche => "la Cloche", Signe.Cle => "la Clé", Signe.Poisson => "le Poisson", Signe.Coiffe => "la Coiffe",
        Signe.Battoir => "le Battoir", Signe.Ancre => "l'Ancre", Signe.Mouette => "la Mouette", Signe.Lanterne => "la Lanterne",
        Signe.Chene => "le Chêne", Signe.Epi => "l'Épi", Signe.Coquille => "la Coquille", Signe.Couronne => "la Couronne",
        _ => s.ToString(),
    };

    /// <summary>Le nom sans article, pour un bouton.</summary>
    public static string Court(Signe s) => s switch
    {
        Signe.Cle => "Clé", Signe.Chene => "Chêne", Signe.Epi => "Épi",
        _ => s.ToString(),
    };

    /// <summary>
    /// Le code imprimé à côté du signe, dans la même encre : il n'apparaît qu'avec le signe, et l'appareil photo le lit.
    /// « KERIS:SIGNE:CLOCHE ». Le code ne dit que le signe, jamais le secret : c'est le moteur qui le choisit.
    /// </summary>
    public static string Code(Signe s) => $"{PrefixeDuCode}{s.ToString().ToUpperInvariant()}";

    public const string PrefixeDuCode = "KERIS:SIGNE:";

    /// <summary>Le signe d'un code lu par l'appareil photo, ou rien si ce n'est pas un code de carte de Kêr-Is.</summary>
    public static Signe? DepuisCode(string? texte)
    {
        var t = texte?.Trim() ?? "";
        if (!t.StartsWith(PrefixeDuCode, StringComparison.OrdinalIgnoreCase)) return null;
        var nom = t[PrefixeDuCode.Length..];
        return Tous.Cast<Signe?>().FirstOrDefault(s => string.Equals(s.ToString(), nom, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Le don d'un Sonneur, tiré au début de la nuit : chacun a un pouvoir à lui, et la table compte sur lui.</summary>
public enum Don { Veilleur, Brodeuse, Passeur, Chanteuse, Pecheur }

public static class Dons
{
    public static IReadOnlyList<Don> Tous { get; } = Enum.GetValues<Don>();

    public static string Nom(Don d) => d switch
    {
        Don.Veilleur => "le Veilleur",
        Don.Brodeuse => "la Brodeuse",
        Don.Passeur => "le Passeur",
        Don.Chanteuse => "la Chanteuse",
        Don.Pecheur => "le Pêcheur",
        _ => d.ToString(),
    };

    /// <summary>Le nom avec sa majuscule, pour un titre.</summary>
    public static string Titre(Don d) => char.ToUpperInvariant(Nom(d)[0]) + Nom(d)[1..];

    public static string Texte(Don d) => d switch
    {
        Don.Veilleur => "Il voit venir la mer : à chaque marée, il lit en secret la prochaine carte de ressac.",
        Don.Brodeuse => "Une fois par nuit, elle ancre un souvenir sans perle : son fil suffit.",
        Don.Passeur => "Il connaît les ponts : sa première marche de chaque marée ne coûte pas de souffle.",
        Don.Chanteuse => "Une fois par nuit, elle rattrape une fausse note : la marée ne monte pas.",
        Don.Pecheur => "Il lit la houle : à chaque marée, la première vague de ses dés devient écume.",
        _ => "",
    };
}

/// <summary>Les trois clés de laiton du coffret de la nuit 5. Chacune ne sert qu'une fois par nuit.</summary>
public enum Cle { Ecluse, Loupe, Porte }

public static class Cles
{
    public static IReadOnlyList<Cle> Toutes { get; } = Enum.GetValues<Cle>();

    public static string Id(Cle c) => c switch { Cle.Ecluse => "ecluse", Cle.Loupe => "loupe", _ => "porte" };

    public static Cle? Depuis(string? id) => Toutes.Cast<Cle?>().FirstOrDefault(c => Id(c!.Value) == id);

    public static string Nom(Cle c) => c switch { Cle.Ecluse => "la clé de l'Écluse", Cle.Loupe => "la Loupe", _ => "la clé de la Porte" };

    public static string Texte(Cle c) => c switch
    {
        Cle.Ecluse => "À la Grande Écluse ou au Port : la marée baisse d'un cran.",
        Cle.Loupe => "Elle montre le passé : la place d'une note qu'un habitant d'ici garde encore, ou ce qu'il a déjà oublié.",
        _ => "La porte du lieu où vous êtes : l'eau y baisse d'un cran.",
    };
}

/// <summary>
/// Le pacte d'Ahès, offert en secret à un Sonneur qui a gardé ses murmures pour lui. Accepté, il donne tout de suite deux souffles
/// et la place d'une note ; en échange, le but caché : qu'au moins deux notes du Chant soient oubliées avant la fin de la nuit.
/// </summary>
public sealed class Pacte(Sonneur sonneur, string secret)
{
    public const int NotesOublieesPourAhes = 2;

    public Sonneur Sonneur { get; } = sonneur;

    /// <summary>Ce qu'Ahès souffle à celui qui signe : la place d'une note.</summary>
    public string Secret { get; } = secret;

    /// <summary>Pas encore répondu tant que c'est nul.</summary>
    public bool? Signe { get; internal set; }

    public static string Offre =>
        "Une voix douce, derrière vous. « Tu sais garder un secret, toi… Signe avec moi. Je te donne deux souffles, tout de suite, et la place d'une note. " +
        "En échange, laisse la mer prendre deux notes du Chant avant la fin de la nuit. Personne n'en saura rien… »";

    public static string But => $"Que la mer prenne au moins {NotesOublieesPourAhes} notes du Chant avant la fin de la nuit. Personne ne doit le savoir.";
}
