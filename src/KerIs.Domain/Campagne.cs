namespace KerIs.Domain;

/// <summary>
/// Ce qui change d'une nuit à l'autre : la ville qui remonte, ses habitants et leurs souvenirs, le fragment caché, les mensonges possibles.
/// Les règles, elles, restent celles du moteur ; les coffrets scellés en ajoutent au fil de la campagne.
/// </summary>
public sealed record ContenuNuit(
    int Numero,
    string Titre,
    string Ouverture,
    string LieuDeDepart,
    Func<IReadOnlyList<Lieu>> Lieux,
    Func<IReadOnlyList<Habitant>> Habitants,
    IReadOnlyList<Mensonge> Mensonges,
    IReadOnlyList<string> Rumeurs,
    IReadOnlyList<Voeu> Voeux,
    string Faubourg,
    IReadOnlyList<int>? Accords = null)
{
    /// <summary>Les rangs du fragment qui commencent un accord : la note de ce rang et la suivante se frappent ensemble.</summary>
    public IReadOnlyList<int> RangsDAccord => Accords ?? [];

    /// <summary>« Nuit 4 » : la première moitié du titre.</summary>
    public string Numeral => Titre.Split(" · ")[0];

    /// <summary>« Le marché des épices » : le nom de la nuit, sans son numéro.</summary>
    public string Nom => Titre.Split(" · ") is [_, var nom, ..] ? nom : Titre;
}

/// <summary>Un coffret scellé : on l'ouvre au début de sa nuit, et il ajoute une règle pour toute la suite de la campagne.</summary>
public sealed record Coffret(int Nuit, string Nom, string Regle, string Texte);

/// <summary>Ce que la campagne garde d'une nuit à l'autre : les nuits gagnées, et les faubourgs que la mer a pris pour de bon.</summary>
public sealed record EtatCampagne(IReadOnlySet<int> Gagnees, IReadOnlySet<string> Noyes)
{
    public static EtatCampagne Vierge { get; } = new(new HashSet<int>(), new HashSet<string>());

    /// <summary>Une victoire de plus : la ville se souvient, et toutes les deux victoires le Chant de la finale rend une note.</summary>
    public EtatCampagne Gagner(int nuit) => this with { Gagnees = new HashSet<int>(Gagnees) { nuit } };

    /// <summary>Une nuit perdue que l'on laisse derrière soi : son faubourg passe sur sa face noyée, pour toute la campagne.</summary>
    public EtatCampagne Noyer(string lieu) => this with { Noyes = new HashSet<string>(Noyes) { lieu } };

    /// <summary>« 1,3,4|port,ecluse » : pour la mémoire de l'appareil.</summary>
    public string Ecrire() => $"{string.Join(',', Gagnees.Order())}|{string.Join(',', Noyes.Order())}";

    public static EtatCampagne Lire(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return Vierge;
        var parts = texte.Split('|');
        var gagnees = parts[0].Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var n) ? n : 0).Where(n => n is >= 1 and <= Campagne.NombreDeNuits).ToHashSet();
        var noyes = parts.Length > 1 ? parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet() : [];
        return new EtatCampagne(gagnees, noyes);
    }
}

/// <summary>
/// La campagne : douze nuits, cinq coffrets scellés (nuits 2, 3, 5, 8 et 12), puis la finale où la table sonne le Chant de Kêr-Is en entier.
/// Les surprises arrivent une à une : vœux et plongée à la nuit 2 ; Bascule, Dernier Glas et pactes d'Ahès à la 3 ; clés à la 5 ; accords à la 8.
/// </summary>
public static class Campagne
{
    public const int NombreDeNuits = 12;
    public const int NuitDesVoeux = 2;
    public const int NuitDesNoyes = 2;
    public const int NuitDesPactes = 3;
    public const int NuitDesCles = 5;
    public const int NuitDesAccords = 8;
    public const int Finale = 12;

    /// <summary>Le contenu de la nuit demandée, de 1 à 12.</summary>
    public static ContenuNuit Nuit(int numero) => Math.Clamp(numero, 1, NombreDeNuits) switch
    {
        1 => Nuit1.Contenu,
        2 => Nuits.Nuit2,
        3 => Nuits.Nuit3,
        4 => Nuits.Nuit4,
        5 => Nuits.Nuit5,
        6 => Nuits.Nuit6,
        7 => Nuits.Nuit7,
        8 => Nuits.Nuit8,
        9 => Nuits.Nuit9,
        10 => Nuits.Nuit10,
        11 => Nuits.Nuit11,
        _ => Nuits.Nuit12,
    };

    public static IReadOnlyList<ContenuNuit> Toutes => [.. Enumerable.Range(1, NombreDeNuits).Select(Nuit)];

    /// <summary>Les cinq coffrets scellés de la boîte, chacun avec sa règle.</summary>
    public static IReadOnlyList<Coffret> Coffrets { get; } =
    [
        new(2, "Le coffret des Noyés", "Plonger, l'Air, Aider et les Revenants",
            "Sous le sceau de cire, une poignée de jetons d'Air et cinq figurines de verre. Désormais, un Sonneur peut plonger depuis un lieu mouillé et aller chercher, dans la ville engloutie, les souvenirs que la mer a pris. Mais l'Air manque vite… et celui qui n'en a plus devient un Revenant, jusqu'à ce que l'Appel le rappelle."),
        new(3, "Le coffret d'Ahès", "La Bascule, le Dernier Glas et les pactes d'Ahès",
            "Une enveloppe violette, et la carte des pactes. Désormais, chaque nuit a son retournement, la marée 7 offre le Dernier Glas… et Ahès se souvient de ceux qui gardent leurs murmures pour eux. À l'un d'eux, elle proposera un pacte."),
        new(5, "Le coffret des Clés", "Les trois clés : l'Écluse, la Loupe et la Porte",
            "Trois clés de laiton, chacune sur son velours. La clé de l'Écluse fait reculer la mer d'un cran, la Loupe montre le passé, la Porte chasse l'eau d'un lieu. Chacune ne sert qu'une fois par nuit."),
        new(8, "Le coffret des Accords", "Les accords à deux mains, et la Tour d'Ahès",
            "Un huitième faubourg se déplie sur la baie : la Tour d'Ahès. Et désormais, certaines notes du Chant se frappent ensemble, à deux mains : un accord."),
        new(12, "Le dernier coffret", "La finale : le Chant de Kêr-Is en entier",
            "Le dernier sceau. Cette nuit, les sept habitants gardent chacun une note, et le Chant de Kêr-Is se sonne en entier, avec ses deux accords. Chaque nuit gagnée de la campagne vous en a déjà rendu une."),
    ];

    /// <summary>Le coffret qui s'ouvre au début de cette nuit, s'il y en a un.</summary>
    public static Coffret? CoffretDe(int nuit) => Coffrets.FirstOrDefault(c => c.Nuit == nuit);

    /// <summary>Ce qu'apporte la nuit choisie, en une phrase, pour l'accueil.</summary>
    public static string Regles(int nuit) => nuit switch
    {
        1 => "Première nuit : le cœur du jeu seulement. Les vœux et la plongée arrivent à la nuit 2, la Bascule, le Dernier Glas et les pactes à la nuit 3.",
        2 => "Coffret des Noyés : vœux secrets, Plonger, l'Air, Aider et les Revenants. La Bascule et le Dernier Glas arrivent à la nuit 3.",
        3 => "Coffret d'Ahès : la Bascule, le Dernier Glas, et les pactes d'Ahès dès 3 joueurs (deux pactes dès 8).",
        4 => "Toutes les règles des nuits 1 à 3. Les clés arrivent à la nuit 5.",
        5 => "Coffret des Clés : l'Écluse, la Loupe et la Porte, une fois chacune par nuit.",
        6 or 7 => "Toutes les règles jusqu'aux clés. Les accords arrivent à la nuit 8.",
        8 => "Coffret des Accords : deux notes du fragment se frappent ensemble, et la Tour d'Ahès s'ouvre.",
        9 or 10 or 11 => "Toutes les règles, accords compris. La finale arrive à la nuit 12.",
        _ => "La finale : sept notes, deux accords, le Chant de Kêr-Is en entier. Toutes les deux nuits gagnées, une note est déjà rendue.",
    };
}
