using KerIs.Presentation.Salle;
using KerIs.Ui.Navigateur;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace KerIs.Ui.Salle;

public static class ServicesSalle
{
    /// <summary>
    /// La salle où la tablette et les téléphones se retrouvent : un seul canal par appareil, partagé par la tablette
    /// (qui ouvre la salle) et par le téléphone (qui la rejoint). Un hôte qui sait mieux décrire l'appareil
    /// enregistre son <see cref="IAppareilLocal"/> avant d'appeler cette méthode.
    /// </summary>
    public static IServiceCollection AjouterLaSalle(this IServiceCollection services)
    {
        services.AddSingleton<CanalNavigateur>();
        services.AddSingleton<ICanalSalle>(sp => sp.GetRequiredService<CanalNavigateur>());
        services.TryAddSingleton<IAppareilLocal, AppareilNavigateur>();
        services.AddSingleton<SalleHote>();
        services.AddSingleton<TelephoneViewModel>();
        return services;
    }
}
