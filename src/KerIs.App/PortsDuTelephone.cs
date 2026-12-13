using KerIs.Presentation;
using KerIs.Presentation.Salle;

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

/// <summary>Cet appareil, décrit par le système : modèle, version, appli installée ; et un jeton gardé dans les préférences.</summary>
public sealed class AppareilDuTelephone : IAppareilLocal
{
    private const string CleJeton = "keris.jeton";

    public Task<DescriptionAppareil> DecrireAsync()
    {
        var info = DeviceInfo.Current;
        var type = info.Idiom == DeviceIdiom.Tablet ? TypeAppareil.Tablette
            : info.Idiom == DeviceIdiom.Desktop ? TypeAppareil.Ordinateur
            : TypeAppareil.Telephone;
        var systeme = info.Platform == DevicePlatform.iOS ? (type == TypeAppareil.Tablette ? "iPadOS" : "iOS")
            : info.Platform == DevicePlatform.Android ? "Android"
            : info.Platform.ToString();
        var modele = string.IsNullOrWhiteSpace(info.Model) ? (type == TypeAppareil.Tablette ? "Tablette" : "Téléphone") : info.Model;
        if (info.Platform == DevicePlatform.Android && !string.IsNullOrWhiteSpace(info.Manufacturer) && !modele.StartsWith(info.Manufacturer, StringComparison.OrdinalIgnoreCase))
            modele = $"{info.Manufacturer} {modele}";
        return Task.FromResult(new DescriptionAppareil(modele, $"{systeme} {info.VersionString}".Trim(), "appli", type));
    }

    public Task<string> JetonAsync()
    {
        var jeton = Preferences.Default.Get<string?>(CleJeton, null);
        if (string.IsNullOrEmpty(jeton))
        {
            jeton = Guid.NewGuid().ToString("N");
            Preferences.Default.Set(CleJeton, jeton);
        }
        return Task.FromResult(jeton);
    }
}
