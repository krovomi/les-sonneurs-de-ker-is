namespace KerIs.Presentation;

/// <summary>La voix du conteur : la synthèse vocale du téléphone, de la tablette ou du navigateur.</summary>
public interface IVoix
{
    Task DireAsync(string texte, CancellationToken ct = default);
}

/// <summary>Ce que l'appli retient d'une partie à l'autre : prénoms, réglages du conteur, voix.</summary>
public interface IMemoire
{
    ValueTask<string?> LireAsync(string cle);
    ValueTask EcrireAsync(string cle, string? valeur);
}

/// <summary>Une voix muette : pour les tests, ou quand l'appareil n'en a pas.</summary>
public sealed class VoixMuette : IVoix
{
    public Task DireAsync(string texte, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>Une mémoire qui oublie tout en fermant l'appli.</summary>
public sealed class MemoireVive : IMemoire
{
    private readonly Dictionary<string, string?> _valeurs = [];
    public ValueTask<string?> LireAsync(string cle) => ValueTask.FromResult(_valeurs.GetValueOrDefault(cle));
    public ValueTask EcrireAsync(string cle, string? valeur) { _valeurs[cle] = valeur; return ValueTask.CompletedTask; }
}
