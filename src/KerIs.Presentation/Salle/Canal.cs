namespace KerIs.Presentation.Salle;

/// <summary>La sorte d'appareil, pour l'icône et le texte de la liste des appareils reliés.</summary>
public enum TypeAppareil { Telephone, Tablette, Ordinateur }

/// <summary>Ce que l'on sait d'un appareil relié : son modèle, son système, et ce qui fait tourner le jeu (appli ou navigateur).</summary>
public sealed record DescriptionAppareil(string Modele, string Systeme, string Logiciel, TypeAppareil Type)
{
    public static DescriptionAppareil Inconnue { get; } = new("Appareil", "", "", TypeAppareil.Telephone);
}

/// <summary>Cet appareil-ci : sa description, et un jeton qui le reconnaît s'il se reconnecte pendant la partie.</summary>
public interface IAppareilLocal
{
    Task<DescriptionAppareil> DecrireAsync();
    Task<string> JetonAsync();
}

/// <summary>Ce que le canal annonce : un appareil arrive, part, envoie un message, ou le canal rencontre un problème.</summary>
public interface IRecepteurSalle
{
    Task SurArriveeAsync(string appareil);
    Task SurDepartAsync(string appareil);
    Task SurMessageAsync(string appareil, string message);
    Task SurErreurAsync(string code, string message);
}

/// <summary>
/// La salle où se retrouvent la tablette et les téléphones. En réseau, les appareils se parlent directement (WebRTC),
/// sans serveur à nous ; en local, les onglets d'un même navigateur se parlent entre eux, pour les essais.
/// </summary>
public interface ICanalSalle
{
    /// <summary>Entre dans la salle et rend l'identifiant de cet appareil.</summary>
    Task<string> OuvrirAsync(string code, IRecepteurSalle recepteur, bool local = false);

    /// <summary>Envoie un message à un appareil, ou à toute la salle si <paramref name="appareil"/> est nul.</summary>
    Task EnvoyerAsync(string message, string? appareil = null);

    /// <summary>Le temps d'un aller-retour avec cet appareil, en millisecondes ; nul s'il ne répond pas.</summary>
    Task<int?> MesurerAsync(string appareil);

    Task FermerAsync();
}

/// <summary>Le code d'une salle : six signes faciles à lire et à dicter, sans 0 ni O, sans 1, I ni L.</summary>
public static class CodeSalle
{
    public const int Longueur = 6;
    private const string Signes = "ACDEFGHJKMNPQRTUVWXY3479";

    public static string Nouveau(Random? hasard = null)
    {
        var r = hasard ?? Random.Shared;
        return string.Create(Longueur, r, (lettres, h) =>
        {
            for (var i = 0; i < lettres.Length; i++) lettres[i] = Signes[h.Next(Signes.Length)];
        });
    }

    /// <summary>Le code tel qu'on l'a tapé ou lu, remis en forme ; nul s'il ne peut pas être un code de salle.</summary>
    public static string? Normaliser(string? saisi)
    {
        if (string.IsNullOrWhiteSpace(saisi)) return null;
        var code = new string(saisi.ToUpperInvariant().Where(c => !char.IsWhiteSpace(c) && c is not '-' and not '.').ToArray());
        return code.Length == Longueur && code.All(Signes.Contains) ? code : null;
    }

    /// <summary>Le code en deux groupes de trois, plus facile à lire à voix haute : « KX7 4PQ ».</summary>
    public static string Afficher(string code) => code.Length == Longueur ? $"{code[..3]} {code[3..]}" : code;
}
