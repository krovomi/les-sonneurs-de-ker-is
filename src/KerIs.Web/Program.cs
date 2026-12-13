using KerIs.Application;
using KerIs.Infrastructure;
using KerIs.Presentation;
using KerIs.Ui;
using KerIs.Ui.Navigateur;
using KerIs.Ui.Salle;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// La version navigateur : la partie tourne entièrement dans la page, hors ligne une fois chargée.
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<KerIsApp>("#app");

builder.Services.AddSingleton<IFabriqueConteur, FabriqueConteur>();
builder.Services.AddSingleton<NuitService>();
builder.Services.AddSingleton<IVoix, VoixNavigateur>();
builder.Services.AddSingleton<IMemoire, MemoireNavigateur>();
builder.Services.AddSingleton<TableViewModel>();
builder.Services.AjouterLaSalle();

await builder.Build().RunAsync();
