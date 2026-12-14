using KerIs.Domain;

namespace KerIs.Presentation.Salle;

/// <summary>Un appareil dans la liste de la tablette : ce qu'il est, sa place autour de la table, ce qu'il fait.</summary>
public sealed record AppareilRelie(
    string Id, string Modele, string Detail, TypeAppareil Type, bool Present, int? Latence, int? Joueur, string? NomJoueur, string Activite);

/// <summary>
/// La salle, côté tablette. La tablette tient la partie : chaque téléphone reçoit ce que son joueur a le droit de voir
/// (son vœu, son murmure, le plan secret de son Sonneur, le secret de son signe) et l'état public de la nuit ; il renvoie
/// des commandes, que la salle confie à la table. La salle garde aussi la liste des appareils, pour la tablette.
/// </summary>
public sealed class SalleHote(TableViewModel table, ICanalSalle canal) : IRecepteurSalle
{
    /// <summary>L'adresse du jeu en ligne : un téléphone qui scanne le code l'ouvre dans son navigateur, sans rien installer.</summary>
    public const string AdresseEnLigne = "https://krovomi.github.io/les-sonneurs-de-ker-is/jouer/";

    /// <summary>Dix joueurs, et de la marge pour un téléphone qui revient avec un autre navigateur.</summary>
    public const int AppareilsMax = 15;

    private sealed class Appareil(string id, string jeton, DescriptionAppareil description)
    {
        public string Id { get; set; } = id;
        public string Jeton { get; } = jeton;
        public DescriptionAppareil Description { get; set; } = description;
        public bool Present { get; set; } = true;
        public int? Latence { get; set; }

        /// <summary>La dernière vue envoyée : on n'envoie que ce qui a changé.</summary>
        public string? Envoye { get; set; }
    }

    private readonly List<Appareil> _appareils = [];
    private readonly Dictionary<int, string> _places = [];
    private readonly Dictionary<string, SecretVue> _secrets = [];
    private readonly Dictionary<string, string> _secretsDuPacte = [];
    private readonly Dictionary<string, string> _erreurs = [];
    private CancellationTokenSource? _vie;
    private bool _diffusionPrevue;
    private bool _abonne;

    /// <summary>Fait passer chaque événement du canal par le fil de l'interface. L'hôte Blazor y met InvokeAsync.</summary>
    public Func<Func<Task>, Task> Executer { get; set; } = action => action();

    /// <summary>Le battement de la salle : le sablier des téléphones, et la mesure du réseau toutes les cinq fois. Nul : aucun battement (tests).</summary>
    public TimeSpan? Battement { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Les changements arrivés ensemble partent ensemble.</summary>
    public TimeSpan Regroupement { get; set; } = TimeSpan.FromMilliseconds(40);

    public string? Code { get; private set; }
    public bool Ouverte => Code is not null;
    public bool Locale { get; private set; }
    public string? Probleme { get; private set; }

    /// <summary>La liste des appareils ou l'état de la salle a changé : la tablette redessine.</summary>
    public event Action? Change;

    public int Presents => _appareils.Count(a => a.Present);

    /// <summary>Les appareils de la salle, les joueurs assis d'abord, dans l'ordre de la table.</summary>
    public IReadOnlyList<AppareilRelie> Appareils => _appareils
        .Select(a =>
        {
            var joueur = JoueurDe(a.Jeton);
            return new AppareilRelie(a.Id, a.Description.Modele, Detail(a.Description), a.Description.Type, a.Present, a.Latence,
                joueur, joueur is { } j ? NomPlace(j) : null, Activite(a, joueur));
        })
        .OrderBy(a => a.Joueur ?? int.MaxValue)
        .ToList();

    /// <summary>Les places autour de la table, avec l'appareil qui tient chacune.</summary>
    public IReadOnlyList<(int Joueur, string Nom, string? Appareil)> Places => Enumerable.Range(0, NombreDePlaces)
        .Select(i => (i, NomPlace(i), _places.TryGetValue(i, out var jeton) ? _appareils.FirstOrDefault(a => a.Jeton == jeton)?.Id : null))
        .ToList();

    /// <summary>
    /// L'adresse que les téléphones ouvrent : le jeu, avec le code de la salle. Dans l'appli installée, l'adresse locale
    /// n'existe que sur la tablette : on donne alors celle du jeu en ligne.
    /// </summary>
    public string AdresseRejoindre(string? baseDuJeu)
    {
        var adresse = AdresseEnLigne;
        if (Uri.TryCreate(baseDuJeu, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && !u.Host.StartsWith("0.0.0.", StringComparison.Ordinal))
            adresse = u.GetLeftPart(UriPartial.Path);
        if (!adresse.EndsWith('/')) adresse += "/";
        return $"{adresse}?salle={Code}" + (Locale ? "&canal=local" : "");
    }

    // ------------------------------------------------------------------ Ouvrir et fermer

    public async Task OuvrirAsync(bool local = false, string? code = null)
    {
        if (Ouverte) return;
        if (!_abonne)
        {
            table.Change += PrevoirDiffusion;
            _abonne = true;
        }
        // Le code est posé avant d'entrer : un téléphone déjà dans la salle peut dire bonjour dès l'ouverture.
        Code = CodeSalle.Normaliser(code) ?? CodeSalle.Nouveau();
        Locale = local;
        Probleme = null;
        try { await canal.OuvrirAsync(Code, this, local); }
        catch (Exception e)
        {
            Code = null;
            Probleme = PremiereLigne(e.Message) is { Length: > 0 } m ? $"La salle n'a pas pu s'ouvrir : {m}" : "La salle n'a pas pu s'ouvrir.";
            Notifier();
            return;
        }
        if (Battement is { } battement)
        {
            _vie = new CancellationTokenSource();
            _ = BattreAsync(battement, _vie.Token);
        }
        Notifier();
    }

    public async Task FermerAsync()
    {
        if (!Ouverte) return;
        _vie?.Cancel();
        _vie = null;
        Code = null;
        try { await canal.FermerAsync(); }
        catch (Exception) { } // un canal déjà fermé ne doit rien empêcher
        _appareils.Clear();
        _places.Clear();
        _secrets.Clear();
        _secretsDuPacte.Clear();
        _erreurs.Clear();
        table.DefinirJoueursRelies([]);
        Notifier();
    }

    // ------------------------------------------------------------------ Ce que la tablette décide

    /// <summary>La tablette libère la place d'un appareil : son joueur repasse par la tablette.</summary>
    public void Liberer(string appareil)
    {
        if (_appareils.FirstOrDefault(a => a.Id == appareil) is not { } a) return;
        foreach (var k in PlacesDe(a.Jeton)) _places.Remove(k);
        if (!a.Present) Retirer(a);
        Apres();
    }

    /// <summary>La tablette assoit un appareil à une place, même si un autre la tenait.</summary>
    public void Attribuer(string appareil, int joueur)
    {
        if (_appareils.FirstOrDefault(a => a.Id == appareil) is not { } a) return;
        Asseoir(a.Jeton, joueur, null, parLaTablette: true);
        Apres();
    }

    // ------------------------------------------------------------------ Le canal

    public Task SurArriveeAsync(string appareil) => Task.CompletedTask; // on attend son bonjour

    public Task SurDepartAsync(string appareil) => Executer(() =>
    {
        if (_appareils.FirstOrDefault(a => a.Id == appareil) is { } a)
        {
            a.Present = false;
            a.Latence = null;
            a.Envoye = null;
            if (JoueurDe(a.Jeton) is null) Retirer(a);
            Apres();
        }
        return Task.CompletedTask;
    });

    public Task SurMessageAsync(string appareil, string message) => Executer(async () =>
    {
        if (!Ouverte || Protocole.Lire(message)?.Commande is not { } commande) return;
        if (commande.Action == ActionsTelephone.Bonjour)
        {
            await AccueillirAsync(appareil, commande);
            return;
        }
        if (_appareils.FirstOrDefault(a => a.Id == appareil && a.Present) is not { } a) return;
        _erreurs.Remove(a.Jeton);
        if (await CommanderAsync(a, commande) is { } erreur) _erreurs[a.Jeton] = erreur;
        Apres();
    });

    public Task SurErreurAsync(string code, string message) => Executer(() =>
    {
        Probleme = code switch
        {
            "relay-failed" => "Les relais qui servent à se retrouver ne répondent pas. Vérifiez que la tablette a internet.",
            "peer-connect-failed" or "handshake-failed" => "Un appareil n'arrive pas à se relier. Mettez-le sur le même Wi-Fi que la tablette.",
            "decrypt-failed" => "Un appareil a essayé d'entrer avec un autre code.",
            "room-full" => "La salle est pleine.",
            _ => null,
        };
        Notifier();
        return Task.CompletedTask;
    });

    // ------------------------------------------------------------------ Mécanique

    private async Task AccueillirAsync(string id, CommandeTelephone c)
    {
        if (c.Version != Protocole.Version)
        {
            await EnvoyerAsync(new MessageSalle(Refus: "La tablette et ce téléphone n'ont pas la même version du jeu. Mettez-les à jour tous les deux, puis rejoignez la salle."), id);
            return;
        }
        var jeton = c.Jeton?.Trim();
        if (string.IsNullOrEmpty(jeton) || jeton.Length > 64) return;
        var description = Propre(c.Appareil ?? DescriptionAppareil.Inconnue);
        var a = _appareils.FirstOrDefault(x => x.Jeton == jeton);
        if (a is null)
        {
            if (Presents >= AppareilsMax)
            {
                await EnvoyerAsync(new MessageSalle(Refus: "La salle est pleine : quinze appareils au plus."), id);
                return;
            }
            a = new Appareil(id, jeton, description);
            _appareils.Add(a);
        }
        else
        {
            a.Id = id;
            a.Present = true;
            a.Description = description;
        }
        a.Envoye = null;
        _appareils.RemoveAll(x => x != a && x.Id == id);
        Apres();
    }

    private async Task<string?> CommanderAsync(Appareil a, CommandeTelephone c)
    {
        switch (c.Action)
        {
            case ActionsTelephone.Place:
                return Asseoir(a.Jeton, c.Joueur, c.Nom, parLaTablette: false);
            case ActionsTelephone.Liberer:
                foreach (var k in PlacesDe(a.Jeton)) _places.Remove(k);
                return null;
        }

        if (JoueurDe(a.Jeton) is not { } moi) return "Choisissez d'abord votre place autour de la table.";
        var sonneur = table.SonneurDuJoueur(moi);
        switch (c.Action)
        {
            case ActionsTelephone.VoeuLu:
                table.MarquerVoeuLu(moi);
                return null;
            case ActionsTelephone.GarderMurmure:
                await table.RecevoirMurmureDuTelephoneAsync(moi, garder: true);
                _secretsDuPacte.Remove(a.Jeton);
                return null;
            case ActionsTelephone.DireMurmure:
                await table.RecevoirMurmureDuTelephoneAsync(moi, garder: false);
                _secretsDuPacte.Remove(a.Jeton);
                return null;
            case ActionsTelephone.Prevoir when sonneur is not null && c.Type is { } type:
                return table.PrevoirPour(sonneur, type, c.Cible ?? "", c.Souvenir ?? -1);
            case ActionsTelephone.Retirer when sonneur is not null && c.Index is { } index:
                return table.RetirerPour(sonneur, index);
            case ActionsTelephone.Valider when sonneur is not null:
                return await table.ValiderPourAsync(sonneur);
            case ActionsTelephone.LireSigne when c.Signe is { } signe:
                var (texte, erreur) = table.LireSignePour(signe);
                if (texte is not null) _secrets[a.Jeton] = new SecretVue(signe, Signes.Nom(signe), texte);
                return erreur;
            case ActionsTelephone.DireSecret:
                if (_secrets.Remove(a.Jeton, out var secret)) await table.PartagerSecretAsync(secret.Texte);
                return null;
            case ActionsTelephone.GarderSecret:
                _secrets.Remove(a.Jeton);
                return null;
            case ActionsTelephone.SignerPacte or ActionsTelephone.RefuserPacte:
                if (table.RepondreAuPacteDuTelephone(moi, c.Action == ActionsTelephone.SignerPacte) is { } dit) _secretsDuPacte[a.Jeton] = dit;
                return null;
            default:
                return null;
        }
    }

    private string? Asseoir(string jeton, int? place, string? nom, bool parLaTablette)
    {
        if (place is not { } p || p < 0 || p >= NombreDePlaces) return "Cette place n'existe pas.";
        if (!parLaTablette && _places.TryGetValue(p, out var occupant) && occupant != jeton && EstPresent(occupant))
            return $"La place de {NomPlace(p)} est déjà prise par un autre appareil.";
        foreach (var k in PlacesDe(jeton)) _places.Remove(k);
        _places[p] = jeton;
        if (!string.IsNullOrWhiteSpace(nom)) table.NommerDepuisTelephone(p, nom);
        return null;
    }

    /// <summary>Après chaque changement de la salle : les places à jour, la tablette redessinée, les téléphones prévenus.</summary>
    private void Apres()
    {
        RangerLesPlaces();
        Notifier();
        PrevoirDiffusion();
    }

    private void RangerLesPlaces()
    {
        var max = NombreDePlaces;
        foreach (var k in _places.Keys.Where(k => k >= max).ToList()) _places.Remove(k);
        foreach (var k in _places.Where(p => !_appareils.Any(a => a.Jeton == p.Value)).Select(p => p.Key).ToList()) _places.Remove(k);
        table.DefinirJoueursRelies(_places.Where(p => EstPresent(p.Value)).Select(p => p.Key));
    }

    private void PrevoirDiffusion()
    {
        if (!Ouverte || _diffusionPrevue) return;
        _diffusionPrevue = true;
        _ = Executer(async () =>
        {
            try
            {
                if (Regroupement > TimeSpan.Zero) await Task.Delay(Regroupement);
                RangerLesPlaces();
            }
            finally { _diffusionPrevue = false; }
            await DiffuserAsync();
        });
    }

    /// <summary>Envoie à chaque appareil présent sa vue, si elle a changé depuis la dernière fois.</summary>
    public async Task DiffuserAsync()
    {
        if (!Ouverte) return;
        foreach (var a in _appareils.Where(a => a.Present).ToList())
        {
            var texte = Protocole.Ecrire(new MessageSalle(Vue: Vue(a.Jeton)));
            if (texte == a.Envoye) continue;
            a.Envoye = texte;
            try { await canal.EnvoyerAsync(texte, a.Id); }
            catch (Exception) { a.Envoye = null; } // on réessaiera au prochain changement
        }
    }

    private async Task EnvoyerAsync(MessageSalle message, string appareil)
    {
        try { await canal.EnvoyerAsync(Protocole.Ecrire(message), appareil); }
        catch (Exception) { }
    }

    private async Task BattreAsync(TimeSpan battement, CancellationToken ct)
    {
        using var minuterie = new PeriodicTimer(battement);
        var battements = 0;
        try
        {
            while (await minuterie.WaitForNextTickAsync(ct))
            {
                await Executer(table.TicTelephonesAsync);
                if (++battements % 5 == 0) await Executer(MesurerAsync);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task MesurerAsync()
    {
        var presents = _appareils.Where(a => a.Present).ToList();
        var mesures = await Task.WhenAll(presents.Select(async a =>
        {
            try { return await canal.MesurerAsync(a.Id); }
            catch (Exception) { return null; }
        }));
        var change = false;
        for (var i = 0; i < presents.Count; i++)
        {
            if (presents[i].Latence == mesures[i]) continue;
            presents[i].Latence = mesures[i];
            change = true;
        }
        if (change) Notifier();
    }

    private void Retirer(Appareil a)
    {
        _appareils.Remove(a);
        _secrets.Remove(a.Jeton);
        _erreurs.Remove(a.Jeton);
    }

    private int? JoueurDe(string jeton) => _places.Where(p => p.Value == jeton).Select(p => (int?)p.Key).FirstOrDefault();

    private List<int> PlacesDe(string jeton) => _places.Where(p => p.Value == jeton).Select(p => p.Key).ToList();

    private bool EstPresent(string jeton) => _appareils.Any(a => a.Jeton == jeton && a.Present);

    /// <summary>Avant la nuit, les places sont celles de l'accueil ; pendant la nuit, celles des joueurs de la nuit.</summary>
    private int NombreDePlaces => table.Ecran != Ecran.Accueil && table.Nuit is { } n ? n.Joueurs.Count : table.NombreDeJoueurs;

    private string NomPlace(int joueur)
    {
        if (table.Ecran != Ecran.Accueil && table.Nuit is { } n && joueur < n.Joueurs.Count) return n.Joueurs[joueur].Nom;
        var nom = joueur < table.Noms.Count ? table.Noms[joueur] : "";
        return string.IsNullOrWhiteSpace(nom) ? table.Indication(joueur) : nom.Trim();
    }

    private string Activite(Appareil a, int? joueur)
    {
        if (!a.Present) return "Hors ligne, sa place l'attend";
        if (joueur is not { } j) return "Choisit sa place";
        var n = table.Nuit;
        switch (table.Ecran)
        {
            case Ecran.Accueil:
                return "Prêt pour la nuit";
            case Ecran.Prologue:
                return "Écoute le prologue";
            case Ecran.Voeux:
                return table.VoeuxLus.Contains(j) ? "A lu son vœu" : "Lit son vœu";
            case Ecran.Murmure:
                return table.MurmureSurTelephone && table.SonneurDuJoueur(j)?.Numero == n?.SonneurDuMurmure?.Numero ? "Lit son murmure" : "Attend son murmure";
            case Ecran.PasPassage or Ecran.PasChoix:
                if (table.SonneurDuJoueur(j) is not { } s || n is null) return "Attend";
                if (n.AChoisi(s.Numero)) return "A validé ses pas";
                return table.ChoisitSurTelephone(s) ? $"Choisit ses pas, encore {table.SecondesTelephones} s" : "Choisira sur la tablette";
            case Ecran.Devoilement:
                return "Regarde le dévoilement";
            case Ecran.Glas:
                return "Au glas";
            case Ecran.DernierMot:
                return "Écoute le dernier mot";
            default:
                return "La nuit est finie";
        }
    }

    /// <summary>Tout ce que montre le téléphone qui porte ce jeton : l'état public de la nuit et les secrets de son seul joueur.</summary>
    internal VueTelephone Vue(string jeton)
    {
        var n = table.Nuit;
        var moi = JoueurDe(jeton);
        var places = Enumerable.Range(0, NombreDePlaces).Select(i =>
        {
            var tenue = _places.GetValueOrDefault(i);
            return new PlaceVue(i, NomPlace(i), tenue is not null && tenue != jeton && EstPresent(tenue), tenue == jeton);
        }).ToList();
        var enCours = n is not null && table.Ecran != Ecran.Accueil;
        var sonneur = moi is { } m && enCours ? table.SonneurDuJoueur(m) : null;

        string ecran, titre;
        string? murmure = null, murmurePour = null, pacte = null;
        PasVue? pas = null;
        int? secondes = null;
        IReadOnlyList<ChoixVue> choix = [];
        var voeuLu = moi is { } lu && (table.Ecran != Ecran.Voeux || table.VoeuxLus.Contains(lu));

        if (moi is null)
        {
            ecran = "place";
            titre = enCours ? "La nuit a commencé. Prenez votre place pour la suivre." : "Choisissez votre place autour de la table.";
        }
        else
        {
            switch (table.Ecran)
            {
                case Ecran.Accueil:
                    ecran = "accueil";
                    titre = "La tablette prépare la nuit. Elle commencera bientôt.";
                    break;
                case Ecran.Prologue:
                    ecran = "prologue";
                    titre = "Le conteur ouvre la nuit sur la tablette.";
                    break;
                case Ecran.Voeux:
                    ecran = "voeu";
                    titre = voeuLu ? "Vœu retenu. Les autres lisent encore le leur." : "Lisez votre vœu en secret.";
                    break;
                case Ecran.Murmure:
                    ecran = "murmure";
                    murmurePour = n!.SonneurDuMurmure?.Nom;
                    if (table.MurmureSurTelephone && sonneur is not null && n.SonneurDuMurmure?.Numero == sonneur.Numero)
                    {
                        murmure = n.TexteDuMurmure;
                        titre = "Un murmure monte des cloches, pour vous seul.";
                        if (n.PacteEnAttente(sonneur) is not null) pacte = Pacte.Offre;
                    }
                    else titre = murmurePour is null ? "Les murmures passent de main en main." : $"Le murmure va à {murmurePour}.";
                    break;
                case Ecran.PasPassage or Ecran.PasChoix:
                    ecran = "pas";
                    choix = n!.OrdreDeMaree().Select(s => new ChoixVue(s.Nom, n.AChoisi(s.Numero), table.ChoisitSurTelephone(s))).ToList();
                    if (sonneur is not null && table.ChoisitSurTelephone(sonneur))
                    {
                        pas = table.VuePas(sonneur, telephone: true);
                        secondes = table.SecondesTelephones;
                        titre = pas.Valide ? "Vos pas sont validés. Les autres choisissent encore." : "Choisissez vos pas en secret.";
                    }
                    else if (sonneur is not null && n.AChoisi(sonneur.Numero)) titre = "Vos pas sont choisis. Les autres choisissent encore.";
                    else titre = table.Ecran == Ecran.PasChoix && table.SonneurQuiChoisit?.Numero == sonneur?.Numero
                        ? "C'est à vous, sur la tablette." : "Vos pas se choisiront sur la tablette.";
                    break;
                case Ecran.Devoilement:
                    ecran = "devoilement";
                    titre = "Les pas se dévoilent sur la tablette.";
                    break;
                case Ecran.Glas:
                    ecran = "glas";
                    titre = "Le glas sonne : la table choisit ses notes sur la tablette.";
                    break;
                case Ecran.DernierMot:
                    ecran = "dernierMot";
                    titre = "Un habitant dit son dernier mot. Une perle, vite : la table décide sur la tablette.";
                    break;
                default:
                    ecran = "fin";
                    titre = table.FinTitre;
                    break;
            }
        }

        var fin = moi is not null && table.Ecran == Ecran.Fin;
        return new VueTelephone(
            Protocole.Version,
            Code ?? "",
            moi,
            moi is { } k ? NomPlace(k) : null,
            places,
            ecran,
            titre,
            enCours ? table.TexteMaree : null,
            enCours ? table.TextePaquet : null,
            enCours ? table.TexteBascule : null,
            enCours ? table.Reserves : null,
            enCours ? table.NiveauMaree : 0,
            enCours && table.MareeHaute,
            enCours ? table.Derniers.Select(l => new LigneVue(l.Texte, l.Ton)).ToList() : [],
            moi is { } v && enCours && n!.AvecVoeux && table.Ecran != Ecran.Prologue && v < n.Joueurs.Count ? n.Joueurs[v].Voeu.Texte : null,
            voeuLu,
            murmure,
            murmurePour,
            pas,
            choix,
            secondes,
            moi is not null && table.SignesPossiblesAuxTelephones,
            moi is not null ? table.Lectures : 0,
            _secrets.GetValueOrDefault(jeton),
            fin ? table.FinTitre : null,
            fin ? table.FinTexte : null,
            fin ? table.Voeux : [],
            _erreurs.GetValueOrDefault(jeton),
            pacte,
            table.Ecran == Ecran.Murmure ? _secretsDuPacte.GetValueOrDefault(jeton) : null,
            fin ? table.PactesDevoiles : null);
    }

    private static string Detail(DescriptionAppareil d) =>
        string.Join(", ", new[] { d.Systeme, d.Logiciel }.Where(x => !string.IsNullOrWhiteSpace(x)));

    /// <summary>Ce qu'un appareil dit de lui-même, raccourci : la liste de la tablette reste lisible.</summary>
    private static DescriptionAppareil Propre(DescriptionAppareil d)
    {
        static string Court(string? t) => (t ?? "").Trim() is var x && x.Length > 40 ? x[..40] : (t ?? "").Trim();
        return new DescriptionAppareil(Court(d.Modele) is { Length: > 0 } m ? m : "Appareil", Court(d.Systeme), Court(d.Logiciel), d.Type);
    }

    private static string PremiereLigne(string texte) =>
        texte.Split('\n', 2)[0].Replace("Error: ", "", StringComparison.Ordinal).Trim();

    private void Notifier() => Change?.Invoke();
}
