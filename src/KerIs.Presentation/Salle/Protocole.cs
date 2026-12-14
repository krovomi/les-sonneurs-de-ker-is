using System.Text.Json;
using System.Text.Json.Serialization;
using KerIs.Application;
using KerIs.Domain;

namespace KerIs.Presentation.Salle;

/// <summary>
/// Ce que la tablette et les téléphones se disent. La tablette tient la partie : elle envoie à chaque téléphone
/// ce que son joueur a le droit de voir, et rien de plus ; le téléphone lui renvoie des commandes.
/// </summary>
public static class Protocole
{
    /// <summary>Change quand les messages changent : une tablette et un téléphone de versions différentes se le disent.</summary>
    public const int Version = 1;

    public static string Ecrire(MessageSalle message) => JsonSerializer.Serialize(message, ContexteJsonSalle.Default.MessageSalle);

    public static MessageSalle? Lire(string texte)
    {
        try { return JsonSerializer.Deserialize(texte, ContexteJsonSalle.Default.MessageSalle); }
        catch (JsonException) { return null; }
        catch (NotSupportedException) { return null; }
    }

    /// <summary>La description qu'un navigateur donne de lui-même, en JSON.</summary>
    public static DescriptionAppareil? LireDescription(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return null;
        try { return JsonSerializer.Deserialize(texte, ContexteJsonSalle.Default.DescriptionAppareil); }
        catch (JsonException) { return null; }
        catch (NotSupportedException) { return null; }
    }
}

/// <summary>Une place autour de la table : un joueur, et l'appareil qui la tient s'il y en a un.</summary>
public sealed record PlaceVue(int Index, string Nom, bool Prise, bool Moi);

public sealed record LigneVue(string Texte, TonRecit Ton);

public sealed record HabitantVue(string Id, string Nom, string Metier, int Mefiance, int Restants, IReadOnlyList<OptionAction> Options);

public sealed record LieuVue(string Id, string Nom, int Eau, bool Englouti, bool Ici, bool Depart, bool PeutMarcher,
    IReadOnlyList<string> Sonneurs, IReadOnlyList<HabitantVue> Habitants, int Altitude = 0);

/// <summary>Le choix secret d'un Sonneur, tel que son téléphone le montre.</summary>
public sealed record PasVue(int Sonneur, string NomSonneur, bool Duo, string Roles, int Souffles, int Restants, bool Valide,
    string Depart, string Arrivee, IReadOnlyList<LieuVue> Lieux, IReadOnlyList<PasPrevu> Plan, bool PeutFouiller,
    string Don = "", string? Vision = null, bool MarcheOfferte = false, int Maree = 1,
    IReadOnlyList<OptionAction>? Autres = null, string? Etat = null);

/// <summary>Où en est chaque Sonneur pendant le Pas : on voit qui a validé, jamais ce qu'il a prévu.</summary>
public sealed record ChoixVue(string Sonneur, bool Valide, bool SurTelephone);

public sealed record SecretVue(Signe Signe, string NomSigne, string Texte);

/// <summary>Tout ce que montre un téléphone, recalculé par la tablette à chaque changement.</summary>
public sealed record VueTelephone(
    int Version,
    string Salle,
    int? Joueur,
    string? Nom,
    IReadOnlyList<PlaceVue> Places,
    string Ecran,
    string Titre,
    string? Maree,
    string? Paquet,
    string? Bascule,
    string? Reserves,
    double Niveau,
    bool MareeHaute,
    IReadOnlyList<LigneVue> Derniers,
    string? Voeu,
    bool VoeuLu,
    string? Murmure,
    string? MurmurePour,
    PasVue? Pas,
    IReadOnlyList<ChoixVue> Choix,
    int? Secondes,
    bool SignesPossibles,
    int Lectures,
    SecretVue? Secret,
    string? FinTitre,
    string? FinTexte,
    IReadOnlyList<VoeuDevoile> VoeuxFin,
    string? Erreur,
    string? Pacte = null,
    string? SecretDuPacte = null,
    IReadOnlyList<string>? PactesFin = null);

/// <summary>Ce qu'un téléphone demande à la tablette.</summary>
public sealed record CommandeTelephone(
    string Action,
    int? Joueur = null,
    string? Nom = null,
    TypeAction? Type = null,
    string? Cible = null,
    int? Index = null,
    int? Souvenir = null,
    Signe? Signe = null,
    DescriptionAppareil? Appareil = null,
    string? Jeton = null,
    int Version = Protocole.Version);

/// <summary>Les actions qu'un téléphone peut demander.</summary>
public static class ActionsTelephone
{
    public const string Bonjour = "bonjour", Place = "place", Liberer = "liberer", VoeuLu = "voeuLu";
    public const string GarderMurmure = "garderMurmure", DireMurmure = "direMurmure";
    public const string Prevoir = "prevoir", Retirer = "retirer", Valider = "valider";
    public const string LireSigne = "lireSigne", DireSecret = "direSecret", GarderSecret = "garderSecret";
    public const string SignerPacte = "signerPacte", RefuserPacte = "refuserPacte";
}

/// <summary>L'enveloppe de tous les messages : une vue (tablette vers téléphone), une commande (téléphone vers tablette), ou un refus.</summary>
public sealed record MessageSalle(VueTelephone? Vue = null, CommandeTelephone? Commande = null, string? Refus = null);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(MessageSalle))]
[JsonSerializable(typeof(DescriptionAppareil))]
internal sealed partial class ContexteJsonSalle : JsonSerializerContext;
