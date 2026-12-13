using KerIs.Application;
using KerIs.Infrastructure;
using KerIs.Presentation;

namespace KerIs.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddSingleton<IFabriqueConteur, FabriqueConteur>();
        builder.Services.AddSingleton<NuitService>();
        builder.Services.AddSingleton<IVoix, VoixDuTelephone>();
        builder.Services.AddSingleton<IMemoire, MemoireDuTelephone>();
        builder.Services.AddSingleton<TableViewModel>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif
        return builder.Build();
    }
}
