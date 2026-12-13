using KerIs.Presentation;
using Microsoft.JSInterop;

namespace KerIs.Ui.Navigateur;

/// <summary>La voix du conteur dans un navigateur : la synthèse vocale du système, en français.</summary>
public sealed class VoixNavigateur(IJSRuntime js) : IVoix
{
    public async Task DireAsync(string texte, CancellationToken ct = default)
    {
        var arret = ct.Register(() => _ = Taire());
        try { await js.InvokeVoidAsync("keris.parler", texte); }
        finally { await arret.DisposeAsync(); }
    }

    private async Task Taire()
    {
        try { await js.InvokeVoidAsync("keris.taire"); }
        catch (JSException) { }
    }
}

/// <summary>Ce que le navigateur retient d'une partie à l'autre : le stockage local de la page.</summary>
public sealed class MemoireNavigateur(IJSRuntime js) : IMemoire
{
    public async ValueTask<string?> LireAsync(string cle)
    {
        try { return await js.InvokeAsync<string?>("keris.lire", cle); }
        catch (JSException) { return null; }
    }

    public async ValueTask EcrireAsync(string cle, string? valeur)
    {
        try { await js.InvokeVoidAsync("keris.ecrire", cle, valeur); }
        catch (JSException) { }
    }
}
