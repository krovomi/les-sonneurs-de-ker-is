using Android.OS;
using Android.Webkit;
using AWebView = Android.Webkit.WebView;

namespace KerIs.App;

/// <summary>
/// La vue web d'Android ne prête l'appareil photo à la page que si l'appli le permet : on demande la permission CAMERA,
/// puis on accorde la vidéo, et seulement elle, à la lecture des cartes. Le reste est laissé au client de Blazor.
/// </summary>
internal sealed class ChromeAvecCamera(WebChromeClient blazor) : WebChromeClient
{
    public override void OnPermissionRequest(PermissionRequest? demande)
    {
        if (demande is null) return;
        var video = demande.GetResources()?.Where(r => r == PermissionRequest.ResourceVideoCapture).ToArray() ?? [];
        if (video.Length == 0) { demande.Deny(); return; }
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            var etat = await Permissions.RequestAsync<Permissions.Camera>();
            if (etat == PermissionStatus.Granted) demande.Grant(video);
            else demande.Deny();
        });
    }

    public override bool OnCreateWindow(AWebView? vue, bool dialogue, bool geste, Message? message) =>
        blazor.OnCreateWindow(vue, dialogue, geste, message);

    public override bool OnShowFileChooser(AWebView? vue, IValueCallback? rappel, FileChooserParams? parametres) =>
        blazor.OnShowFileChooser(vue, rappel, parametres);
}
