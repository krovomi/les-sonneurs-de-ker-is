using KerIs.Domain;

namespace KerIs.Application;

/// <summary>
/// La voix de la nuit. Elle raconte ce que le moteur vient de décider, sans rien décider elle-même.
/// Elle ne cite jamais les souvenirs : la tablette les affiche mot pour mot, car ils portent les indices.
/// </summary>
public interface IConteur
{
    Task<IReadOnlyList<string>> RaconterAsync(IReadOnlyList<Evenement> evenements, Nuit nuit, CancellationToken ct = default);
}

/// <summary>Le service d'IA choisi par les joueurs : n'importe quel point d'accès compatible OpenAI.</summary>
public sealed record ReglagesConteur(string Url, string Modele, string? Cle)
{
    /// <summary>Rien de rempli : le conteur écrit, sans IA, qui marche partout et hors ligne.</summary>
    public static ReglagesConteur? Depuis(string? url, string? modele, string? cle) =>
        string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(modele)
            ? null
            : new ReglagesConteur(url.Trim(), modele.Trim(), string.IsNullOrWhiteSpace(cle) ? null : cle.Trim());
}

public interface IFabriqueConteur
{
    IConteur Creer(ReglagesConteur? reglages);
}
