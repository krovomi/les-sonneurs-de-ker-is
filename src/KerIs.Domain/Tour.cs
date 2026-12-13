namespace KerIs.Domain;

/// <summary>Ce qu'un Sonneur peut prévoir pendant le Pas, en secret, avant le dévoilement.</summary>
public enum TypeAction { Marcher, Parler, Convaincre, Ancrer, Fouiller, Ecouter }

/// <summary>
/// Une action choisie en secret. La cible est un lieu (Marcher), un habitant, ou rien (Fouiller).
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
        TypeAction.Convaincre => 2,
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
}
