namespace KerIs.App;

/// <summary>L'appli : une seule fenêtre, la table de jeu.</summary>
public sealed class App : Microsoft.Maui.Controls.Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new MainPage()) { Title = "Les Sonneurs de Kêr-Is" };
}
