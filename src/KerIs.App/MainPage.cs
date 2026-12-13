using KerIs.Ui;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace KerIs.App;

/// <summary>La page unique : la table de jeu dessinée par les écrans communs, écran allumé pendant toute la nuit.</summary>
public sealed class MainPage : ContentPage
{
    public MainPage()
    {
        BackgroundColor = Color.FromArgb("#071A1B");
        var vue = new BlazorWebView { HostPage = "wwwroot/index.html", BackgroundColor = Color.FromArgb("#071A1B") };
        vue.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(KerIsApp) });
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
