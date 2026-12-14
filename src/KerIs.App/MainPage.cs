using KerIs.Ui;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace KerIs.App;

/// <summary>La page unique : la table de jeu dessinée par les écrans communs, écran allumé pendant toute la nuit.</summary>
public sealed class MainPage : ContentPage
{
    public MainPage()
    {
        BackgroundColor = Color.FromArgb("#05101d");
        var vue = new BlazorWebView { HostPage = "wwwroot/index.html", BackgroundColor = Color.FromArgb("#05101d") };
        vue.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(KerIsApp) });
#if ANDROID
        // L'appareil photo pour lire les cartes : Android 8 et plus laissent reprendre le client de Blazor pour l'envelopper.
        vue.BlazorWebViewInitialized += (_, e) =>
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(26) && e.WebView.WebChromeClient is { } blazor)
                e.WebView.SetWebChromeClient(new ChromeAvecCamera(blazor));
        };
#endif
        Content = vue;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        try { DeviceDisplay.Current.KeepScreenOn = true; } catch (Exception) { }
    }

    protected override void OnDisappearing()
    {
        try { DeviceDisplay.Current.KeepScreenOn = false; } catch (Exception) { }
        base.OnDisappearing();
    }
}
