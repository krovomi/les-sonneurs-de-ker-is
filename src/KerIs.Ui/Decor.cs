namespace KerIs.Ui;

/// <summary>
/// L'habillage peint de la tablette : les portraits des habitants et la place de chaque lieu sur la carte de la baie.
/// Rien ici ne touche aux règles ; si un lieu ou un habitant est inconnu, l'écran retombe sur un médaillon dessiné.
/// </summary>
public static class Decor
{
    private const string Dossier = "_content/KerIs.Ui/img/";

    private static readonly HashSet<string> Portraits = ["gwen", "gradlon", "guenole", "mael", "azilis", "tanguy", "morgane", "ahes"];

    /// <summary>Le portrait peint d'un habitant, ou null s'il n'en a pas encore.</summary>
    public static string? Portrait(string habitantId) =>
        Portraits.Contains(habitantId) ? $"{Dossier}{habitantId}.webp" : null;

    public static string Image(string nom) => $"{Dossier}{nom}.webp";

    /// <summary>Place d'un lieu sur la carte, en pourcentage (x vers la droite, y vers le bas). Le Port en bas, le Palais en haut.</summary>
    public static (double X, double Y) Place(string lieuId, int altitude) => lieuId switch
    {
        "palais" => (50, 11),
        "cathedrale" => (23, 25),
        "marche" => (75, 33),
        "tanneurs" => (33, 47),
        "quai" => (74, 60),
        "ecluse" => (27, 72),
        "port" => (58, 86),
        "tour" => (84, 12),
        _ => (altitude % 2 == 0 ? 35 : 68, 88 - altitude * 12.5),
    };

    /// <summary>Le jeton d'un Sonneur sur la carte : son numéro (« Sonneur 2 » donne 2), sinon l'initiale de son prénom.</summary>
    public static string Jeton(string nom)
    {
        var dernier = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? nom;
        return dernier.All(char.IsDigit) && dernier.Length > 0 ? dernier : nom[..1].ToUpperInvariant();
    }

    public static string Pct(double v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";

    /// <summary>L'initiale d'un nom, pour le médaillon quand il n'y a pas de portrait (« Le roi Gradlon » donne G).</summary>
    public static string Initiale(string nom)
    {
        var mots = nom.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var mot = mots.LastOrDefault(m => m.Length > 0 && char.IsUpper(m[0])) ?? nom;
        return mot[..1];
    }
}
