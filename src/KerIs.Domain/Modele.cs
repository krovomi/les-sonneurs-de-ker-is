namespace KerIs.Domain;

/// <summary>Une règle refusée : le code sert aux tests, le message s'affiche tel quel sur la tablette.</summary>
public sealed class KerIsException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Les sept notes des cloches de Kêr-Is.</summary>
public enum Note { Do, Re, Mi, Fa, Sol, La, Si }

public static class Notes
{
    public static IReadOnlyList<Note> Gamme { get; } = [Note.Do, Note.Re, Note.Mi, Note.Fa, Note.Sol, Note.La, Note.Si];

    public static string Nom(Note n) => n switch
    {
        Note.Do => "Do", Note.Re => "Ré", Note.Mi => "Mi", Note.Fa => "Fa",
        Note.Sol => "Sol", Note.La => "La", Note.Si => "Si", _ => n.ToString(),
    };

    public static string Partition(IEnumerable<Note> notes) => string.Join(" ", notes.Select(Nom));
}

/// <summary>Un quartier de la ville. L'eau monte de 0 à 3 ; à 3, le lieu est englouti.</summary>
public sealed class Lieu(string id, string nom, int altitude, int eau = 0)
{
    public const int EauMax = 3;

    public string Id { get; } = id;
    public string Nom { get; } = nom;

    /// <summary>0 au ras de la mer, puis de plus en plus haut : c'est là que l'on fuit.</summary>
    public int Altitude { get; } = altitude;

    public int Eau { get; internal set; } = eau;
    public bool Englouti => Eau >= EauMax;
}

public enum EtatSouvenir { Present, Livre, Ancre, Oublie }

/// <summary>Un souvenir d'habitant. Certains portent une note du Chant de Kêr-Is, d'autres parlent d'un autre habitant.</summary>
public sealed class Souvenir(int index, string texte, Note? note = null, int? rang = null, string? lien = null)
{
    /// <summary>0 pour le plus ancien. La mer prend les plus anciens d'abord.</summary>
    public int Index { get; } = index;

    public string Texte { get; } = texte;

    /// <summary>La note du Chant de Kêr-Is que ce souvenir garde, s'il en garde une.</summary>
    public Note? Note { get; } = note;

    /// <summary>Place de cette note dans le fragment (1 à 5). Les joueurs la déduisent du texte, l'appli ne l'affiche jamais.</summary>
    public int? Rang { get; internal set; } = rang;

    /// <summary>Ce que la Bascule a révélé de faux dans ce souvenir, s'il a menti.</summary>
    public string? Dementi { get; internal set; }

    /// <summary>L'habitant dont parle ce souvenir : le connaître aide à le convaincre.</summary>
    public string? Lien { get; } = lien;

    public EtatSouvenir Etat { get; internal set; } = EtatSouvenir.Present;

    /// <summary>Numéro du ressac qui l'a pris (pour l'Éveil, qui rend le dernier perdu).</summary>
    public int? OublieAuRessac { get; internal set; }

    /// <summary>Encore dans la mémoire de l'habitant : il peut le confier.</summary>
    public bool Disponible => Etat is EtatSouvenir.Present or EtatSouvenir.Ancre;
}

public sealed class Habitant(string id, string nom, string metier, string lieuId, int mefiance, IReadOnlyList<Souvenir> souvenirs)
{
    public const int MefianceMax = 3;

    public string Id { get; } = id;
    public string Nom { get; } = nom;
    public string Metier { get; } = metier;
    public string LieuId { get; internal set; } = lieuId;
    public int Mefiance { get; internal set; } = Math.Clamp(mefiance, 0, MefianceMax);
    public IReadOnlyList<Souvenir> Souvenirs { get; } = souvenirs;

    /// <summary>Le prochain que la mer prendra (ni confié ni ancré).</summary>
    public Souvenir? ProchainOubli => Souvenirs.FirstOrDefault(s => s.Etat == EtatSouvenir.Present);

    public Souvenir? PlusAncienDisponible => Souvenirs.FirstOrDefault(s => s.Disponible);
    public Souvenir? PlusRecentDisponible => Souvenirs.LastOrDefault(s => s.Disponible);
    public int Restants => Souvenirs.Count(s => s.Disponible);
}

public sealed class Sonneur(int numero, string nom, Note noteDeNaissance, string lieuId)
{
    public int Numero { get; } = numero;
    public string Nom { get; } = nom;

    /// <summary>Sa note : offerte une fois par glas.</summary>
    public Note NoteDeNaissance { get; } = noteDeNaissance;

    public string LieuId { get; internal set; } = lieuId;
    public int Souffles { get; internal set; }
    public bool NoteOfferteJouee { get; internal set; }

    /// <summary>Son pouvoir à lui, tiré au début de la nuit.</summary>
    public Don Don { get; internal set; }

    /// <summary>L'Air pour plonger (coffret des Noyés) : il en coûte un à chaque marée passée sous l'eau.</summary>
    public int Air { get; internal set; }

    /// <summary>Sous l'eau, dans la ville engloutie, sous le lieu d'où il a plongé.</summary>
    public bool SousLeau { get; internal set; }

    /// <summary>À court d'air, il est devenu un Revenant : il voit le passé mais ne parle plus aux vivants, jusqu'à l'Appel.</summary>
    public bool Revenant { get; internal set; }

    /// <summary>Les murmures qu'il a gardés pour lui cette nuit : Ahès s'en souvient.</summary>
    public int MurmuresGardes { get; internal set; }
}

public enum FaceDe { Perle, Cloche, Ecume, Vague }

/// <summary>Le hasard des dés et des cartes, remplaçable en test.</summary>
public interface IHasard
{
    /// <summary>Un entier de 0 à <paramref name="nombre"/> - 1.</summary>
    int Tirer(int nombre);
}

public sealed class HasardGraine(int graine) : IHasard
{
    private readonly Random _r = new(graine);
    public int Tirer(int nombre) => _r.Next(nombre);
}

/// <summary>Le dé de nacre : deux perles, une cloche, deux écumes, une vague.</summary>
public static class De
{
    public static IReadOnlyList<FaceDe> Faces { get; } = [FaceDe.Perle, FaceDe.Perle, FaceDe.Cloche, FaceDe.Ecume, FaceDe.Ecume, FaceDe.Vague];

    public static FaceDe Lancer(IHasard hasard) => Faces[hasard.Tirer(Faces.Count)];

    public static string Nom(FaceDe f) => f switch
    {
        FaceDe.Perle => "perle", FaceDe.Cloche => "cloche", FaceDe.Ecume => "écume", FaceDe.Vague => "vague", _ => f.ToString(),
    };
}

public enum TypeRessac { Calme, Houle, GrandeMaree, Brume, ContreCourant, ClochesSousLeau, Accalmie, RefluxDeTempete }

/// <summary>Les trois paquets du ressac : Calme aux marées 1 à 3, Houle de 4 à 6, Tempête à partir de 7.</summary>
public enum PaquetRessac { Calme, Houle, Tempete }

/// <summary>La carte tirée à chaque ressac, dans le paquet de la marée en cours.</summary>
public sealed record CarteRessac(TypeRessac Type, string Titre, string Texte, PaquetRessac Paquet = PaquetRessac.Calme);

/// <summary>
/// Un chant des cloches : une suite de notes et son effet. <paramref name="Accords"/> donne les places (à partir de 0)
/// où une note et la suivante se frappent ensemble, à deux mains.
/// </summary>
public sealed record Chant(string Id, string Nom, IReadOnlyList<Note> Notes, string Effet, IReadOnlyList<int>? Accords = null)
{
    public IReadOnlyList<int> PlacesDAccord => Accords ?? [];

    /// <summary>Les frappes du chant : une note seule, ou deux notes ensemble pour un accord.</summary>
    public IReadOnlyList<IReadOnlyList<Note>> Frappes
    {
        get
        {
            var frappes = new List<IReadOnlyList<Note>>();
            for (var i = 0; i < Notes.Count; i++)
            {
                if (PlacesDAccord.Contains(i) && i + 1 < Notes.Count) { frappes.Add([Notes[i], Notes[i + 1]]); i++; }
                else frappes.Add([Notes[i]]);
            }
            return frappes;
        }
    }

    /// <summary>« Ré Do+La Sol Ré » : un accord s'écrit avec un plus.</summary>
    public string Partition => string.Join(" ", Frappes.Select(f => string.Join("+", f.Select(Domain.Notes.Nom))));
}

public static class Chants
{
    public static Chant Reflux { get; } = new("reflux", "Reflux", [Note.Re, Note.Fa, Note.La], "La marée baisse d'un cran. Une fois par nuit.");
    public static Chant Appel { get; } = new("appel", "Appel", [Note.Sol, Note.Sol, Note.Re], "Là où vous êtes, les habitants n'ont plus de méfiance.");
    public static Chant Eveil { get; } = new("eveil", "Éveil", [Note.La, Note.Si, Note.Do, Note.Re], "Un souvenir pris par la mer revient, ancré. Celui qui garde une note revient d'abord.");

    /// <summary>L'effet de l'Appel avec le coffret des Noyés : il rappelle aussi les Revenants.</summary>
    public const string AppelDesNoyes = "Là où vous êtes, les habitants n'ont plus de méfiance, et les Revenants reviennent parmi les vivants.";

    /// <summary>Les chants gravés sur la carte de Sonneur, connus dès la première nuit.</summary>
    public static IReadOnlyList<Chant> Graves { get; } = [Reflux, Appel, Eveil];
}

/// <summary>
/// Les noms de lieux et d'habitants dans une phrase : « au Port », « à la Cathédrale », « des Tanneurs », « le Marché »,
/// « au roi Gradlon », « de frère Guénolé ». En début de phrase, on garde le nom tel quel.
/// </summary>
public static class Grammaire
{
    /// <summary>« à » contracté avec l'article du lieu : au Port, aux Tanneurs, à la Cathédrale.</summary>
    public static string A(string lieu) => Contracter(lieu, "au ", "aux ", "à la ", "à l'", "à ");

    /// <summary>« de » contracté avec l'article du lieu : du Port, des Tanneurs, de la Cathédrale.</summary>
    public static string De(string lieu) => Contracter(lieu, "du ", "des ", "de la ", "de l'", "de ");

    /// <summary>Le nom au milieu d'une phrase, article en minuscule : le Marché, la Grande Écluse.</summary>
    public static string Dans(string lieu) => Contracter(lieu, "le ", "les ", "la ", "l'", "");

    private static string Contracter(string lieu, string le, string les, string la, string l, string autre) =>
        lieu.StartsWith("Le ", StringComparison.Ordinal) ? le + lieu[3..]
        : lieu.StartsWith("Les ", StringComparison.Ordinal) ? les + lieu[4..]
        : lieu.StartsWith("La ", StringComparison.Ordinal) ? la + lieu[3..]
        : lieu.StartsWith("L'", StringComparison.Ordinal) ? l + lieu[2..]
        : lieu.StartsWith("Frère ", StringComparison.Ordinal) ? autre + "frère " + lieu[6..]
        : autre + lieu;
}
