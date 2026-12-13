using KerIs.Presentation.Salle;
using Microsoft.JSInterop;

namespace KerIs.Ui.Navigateur;

/// <summary>
/// Le canal de la salle dans une page web (navigateur, ou vue web de l'appli) : salle.js relie les appareils en WebRTC,
/// sans serveur à nous. La page le rattache à son moteur JavaScript au premier affichage.
/// </summary>
public sealed class CanalNavigateur : ICanalSalle, IDisposable
{
    private DotNetObjectReference<Relais>? _relais;

    /// <summary>Le moteur JavaScript de la page ; la table de jeu le donne en s'affichant.</summary>
    public IJSRuntime? Js { get; set; }

    /// <summary>Essais dans un seul navigateur (?canal=local) : les onglets se parlent entre eux, sans réseau.</summary>
    public bool Local { get; set; }

    public async Task<string> OuvrirAsync(string code, IRecepteurSalle recepteur, bool local = false)
    {
        var js = Js ?? throw new InvalidOperationException("La page n'est pas encore prête.");
        _relais?.Dispose();
        _relais = DotNetObjectReference.Create(new Relais(recepteur));
        return await js.InvokeAsync<string>("kerisSalle.ouvrir", code, _relais, local);
    }

    public async Task EnvoyerAsync(string message, string? appareil = null)
    {
        if (Js is { } js) await js.InvokeVoidAsync("kerisSalle.envoyer", message, appareil);
    }

    public async Task<int?> MesurerAsync(string appareil)
    {
        if (Js is not { } js) return null;
        var ms = await js.InvokeAsync<int>("kerisSalle.mesurer", appareil);
        return ms < 0 ? null : ms;
    }

    public async Task FermerAsync()
    {
        try { if (Js is { } js) await js.InvokeVoidAsync("kerisSalle.fermer"); }
        finally
        {
            _relais?.Dispose();
            _relais = null;
        }
    }

    public void Dispose() => _relais?.Dispose();

    /// <summary>Ce que salle.js appelle quand un appareil arrive, part, parle, ou quand le canal a un souci.</summary>
    public sealed class Relais(IRecepteurSalle recepteur)
    {
        [JSInvokable] public Task SurArrivee(string appareil) => recepteur.SurArriveeAsync(appareil);
        [JSInvokable] public Task SurDepart(string appareil) => recepteur.SurDepartAsync(appareil);
        [JSInvokable] public Task SurMessage(string appareil, string message) => recepteur.SurMessageAsync(appareil, message);
        [JSInvokable] public Task SurErreur(string code, string message) => recepteur.SurErreurAsync(code, message);
    }
}

/// <summary>Cet appareil vu du navigateur : ce que la page peut dire de lui sans rien demander, et un jeton gardé sur place.</summary>
public sealed class AppareilNavigateur(CanalNavigateur canal) : IAppareilLocal
{
    /// <summary>Essais dans un seul navigateur : un jeton par onglet.</summary>
    public bool Local { get; set; }

    public async Task<DescriptionAppareil> DecrireAsync()
    {
        try
        {
            var texte = canal.Js is { } js ? await js.InvokeAsync<string>("kerisSalle.decrire") : null;
            return Protocole.LireDescription(texte) ?? DescriptionAppareil.Inconnue;
        }
        catch (JSException) { return DescriptionAppareil.Inconnue; }
    }

    public async Task<string> JetonAsync()
    {
        try
        {
            if (canal.Js is { } js && await js.InvokeAsync<string?>("kerisSalle.jeton", Local) is { Length: > 0 } jeton) return jeton;
        }
        catch (JSException) { }
        return Guid.NewGuid().ToString("N");
    }
}
