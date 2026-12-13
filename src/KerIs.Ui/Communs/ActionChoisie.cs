using KerIs.Domain;

namespace KerIs.Ui.Communs;

/// <summary>
/// Une action touchée dans le choix secret : marcher, parler, convaincre, ancrer, fouiller ou écouter, et sa cible.
/// Pour ancrer, le souvenir choisi (0 pour le plus ancien) ; -1 pour les autres actions.
/// </summary>
public readonly record struct ActionChoisie(TypeAction Type, string Cible, int Souvenir = -1);
