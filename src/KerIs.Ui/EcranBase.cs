using KerIs.Presentation;
using Microsoft.AspNetCore.Components;

namespace KerIs.Ui;

/// <summary>
/// Base de chaque écran : la table de jeu passée en paramètre. Comme c'est un objet, Blazor redessine l'écran
/// à chaque changement de la table, sans abonnement à gérer dans chaque écran.
/// </summary>
public abstract class EcranBase : ComponentBase
{
    [Parameter, EditorRequired] public TableViewModel Vm { get; set; } = default!;

    /// <summary>« s » au pluriel, pour les petits comptes affichés.</summary>
    protected static string S(int n) => n > 1 ? "s" : "";
}
