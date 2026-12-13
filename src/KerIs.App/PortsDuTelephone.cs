using KerIs.Presentation;

namespace KerIs.App;

/// <summary>La voix du conteur : la synthèse vocale du téléphone ou de la tablette, en français si l'appareil en a une.</summary>
public sealed class VoixDuTelephone : IVoix
{
    private Locale? _francais;
    private bool _cherchee;

    public async Task DireAsync(string texte, CancellationToken ct = default)
    {
        if (!_cherchee)
        {
            _cherchee = true;
            try
            {
                var langues = await TextToSpeech.Default.GetLocalesAsync();
                _francais = langues.FirstOrDefault(l => l.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase) && l.Country is "FR" or "fr")
                    ?? langues.FirstOrDefault(l => l.Language.StartsWith("fr", StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception) { _francais = null; }
        }
        await TextToSpeech.Default.SpeakAsync(texte, new SpeechOptions { Locale = _francais }, ct);
    }
}

/// <summary>Ce que l'appli retient d'une partie à l'autre, dans les préférences du téléphone.</summary>
public sealed class MemoireDuTelephone : IMemoire
{
    public ValueTask<string?> LireAsync(string cle) =>
        ValueTask.FromResult(Preferences.Default.ContainsKey(cle) ? Preferences.Default.Get<string?>(cle, null) : null);

    public ValueTask EcrireAsync(string cle, string? valeur)
    {
        if (valeur is null) Preferences.Default.Remove(cle);
        else Preferences.Default.Set(cle, valeur);
        return ValueTask.CompletedTask;
    }
}
