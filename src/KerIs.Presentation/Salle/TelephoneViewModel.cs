using KerIs.Domain;

namespace KerIs.Presentation.Salle;

/// <summary>Où en est le téléphone : pas encore relié, en train de trouver la tablette, relié, perdu, ou refusé.</summary>
public enum EtatTelephone { Inactif, Connexion, Relie, Perdu, Refuse }

/// <summary>
/// Le téléphone d'un joueur : il rejoint la salle de la tablette, montre ce qu'elle lui envoie et lui renvoie ce que
/// le joueur touche. Il ne garde aucune règle ni aucun secret à lui : tout vient de la tablette.
/// </summary>
public sealed class TelephoneViewModel(ICanalSalle canal, IAppareilLocal appareil) : IRecepteurSalle
{
    private readonly HashSet<string> _pairs = [];
    private string? _hote;
    private string? _jeton;
    private DescriptionAppareil? _description;
    private bool _local;

    /// <summary>Fait passer chaque événement du canal par le fil de l'interface. L'hôte Blazor y met InvokeAsync.</summary>
    public Func<Func<Task>, Task> Executer { get; set; } = action => action();

    public EtatTelephone Etat { get; private set; }
    public string? Code { get; private set; }
    public VueTelephone? Vue { get; private set; }

    /// <summary>Ce qui empêche de rejoindre : un code mal tapé, un canal qui ne s'ouvre pas, une tablette qui refuse.</summary>
    public string? Probleme { get; private set; }

    public bool Actif => Etat != EtatTelephone.Inactif;

    /// <summary>Le dernier message d'erreur que le joueur a fermé : on ne le remontre pas.</summary>
    public string? ErreurFermee { get; private set; }

    public string? Erreur => Vue?.Erreur is { } e && e != ErreurFermee ? e : null;

    public event Action? Change;

    /// <summary>Le joueur a ouvert le formulaire « Rejoindre une table » : il tape le code.</summary>
    public bool Saisie { get; private set; }

    public void OuvrirSaisie() { Saisie = true; Probleme = null; Notifier(); }

    public void FermerSaisie() { Saisie = false; Probleme = null; Notifier(); }

    public async Task RejoindreAsync(string? saisi, bool local = false)
    {
        var code = CodeSalle.Normaliser(saisi);
        if (code is null)
        {
            Probleme = "Ce code ne ressemble pas à un code de salle : six lettres ou chiffres, comme KX7 4PQ, écrits sur la tablette.";
            Notifier();
            return;
        }
        _hote = null;
        _pairs.Clear();
        _local = local;
        Code = code;
        Vue = null;
        Probleme = null;
        Saisie = false;
        Etat = EtatTelephone.Connexion;
        Notifier();
        try
        {
            _description ??= await appareil.DecrireAsync();
            _jeton ??= await appareil.JetonAsync();
            await canal.OuvrirAsync(code, this, local);
        }
        catch (Exception e)
        {
            Etat = EtatTelephone.Inactif;
            Saisie = true;
            Probleme = "Ce téléphone n'a pas pu entrer dans la salle. " + e.Message.Split('\n', 2)[0].Replace("Error: ", "", StringComparison.Ordinal);
            Notifier();
        }
    }

    /// <summary>Le joueur quitte la salle : sa place reste à la table, la tablette reprend son tour.</summary>
    public async Task QuitterAsync()
    {
        if (_hote is { } hote) await EnvoyerAsync(new CommandeTelephone(ActionsTelephone.Liberer), hote);
        try { await canal.FermerAsync(); }
        catch (Exception) { }
        _hote = null;
        Vue = null;
        Code = null;
        Etat = EtatTelephone.Inactif;
        Notifier();
    }

    /// <summary>Réessayer après une coupure : on rentre dans la même salle, la tablette nous reconnaît à notre jeton.</summary>
    public async Task ReessayerAsync()
    {
        if (Code is not { } code) return;
        try { await canal.FermerAsync(); }
        catch (Exception) { }
        await RejoindreAsync(code, _local);
    }

    // ------------------------------------------------------------------ Ce que le joueur touche

    public Task PrendrePlaceAsync(int joueur, string? nom = null) => CommanderAsync(new(ActionsTelephone.Place, Joueur: joueur, Nom: nom));
    public Task LibererPlaceAsync() => CommanderAsync(new(ActionsTelephone.Liberer));
    public Task VoeuLuAsync() => CommanderAsync(new(ActionsTelephone.VoeuLu));
    public Task GarderMurmureAsync() => CommanderAsync(new(ActionsTelephone.GarderMurmure));
    public Task DireMurmureAsync() => CommanderAsync(new(ActionsTelephone.DireMurmure));
    public Task PrevoirAsync(TypeAction type, string cible = "", int souvenir = -1) =>
        CommanderAsync(new(ActionsTelephone.Prevoir, Type: type, Cible: cible, Souvenir: souvenir >= 0 ? souvenir : null));
    public Task RetirerAsync(int index) => CommanderAsync(new(ActionsTelephone.Retirer, Index: index));
    public Task ValiderAsync() => CommanderAsync(new(ActionsTelephone.Valider));
    public Task LireSigneAsync(Signe signe) => CommanderAsync(new(ActionsTelephone.LireSigne, Signe: signe));
    public Task DireSecretAsync() => CommanderAsync(new(ActionsTelephone.DireSecret));
    public Task GarderSecretAsync() => CommanderAsync(new(ActionsTelephone.GarderSecret));
    public Task SignerPacteAsync() => CommanderAsync(new(ActionsTelephone.SignerPacte));
    public Task RefuserPacteAsync() => CommanderAsync(new(ActionsTelephone.RefuserPacte));

    public void FermerErreur() { ErreurFermee = Vue?.Erreur; Notifier(); }

    private async Task CommanderAsync(CommandeTelephone commande)
    {
        if (_hote is not { } hote) return;
        ErreurFermee = null;
        await EnvoyerAsync(commande, hote);
    }

    private async Task EnvoyerAsync(CommandeTelephone commande, string? a)
    {
        try { await canal.EnvoyerAsync(Protocole.Ecrire(new MessageSalle(Commande: commande)), a); }
        catch (Exception) { } // le canal se reprend tout seul ; la vue suivante dira où l'on en est
    }

    // ------------------------------------------------------------------ Le canal

    /// <summary>Un appareil entre : tant que la tablette n'est pas connue, chacun reçoit notre bonjour ; seule la tablette y répond.</summary>
    public Task SurArriveeAsync(string id) => Executer(async () =>
    {
        _pairs.Add(id);
        if (_hote is not null || !Actif) return;
        await EnvoyerAsync(Bonjour(), id);
    });

    /// <summary>Toutes les quelques secondes tant que la tablette n'a pas répondu : on redit bonjour, au cas où le premier s'est perdu.</summary>
    public async Task RelancerAsync()
    {
        if (Etat is not (EtatTelephone.Connexion or EtatTelephone.Perdu) || _hote is not null) return;
        foreach (var pair in _pairs.ToList()) await EnvoyerAsync(Bonjour(), pair);
    }

    private CommandeTelephone Bonjour() => new(ActionsTelephone.Bonjour, Appareil: _description, Jeton: _jeton);

    public Task SurDepartAsync(string id) => Executer(() =>
    {
        _pairs.Remove(id);
        if (id == _hote)
        {
            _hote = null;
            Etat = EtatTelephone.Perdu;
            Notifier();
        }
        return Task.CompletedTask;
    });

    public Task SurMessageAsync(string id, string texte) => Executer(() =>
    {
        if (!Actif || Protocole.Lire(texte) is not { } message) return Task.CompletedTask;
        if (_hote is not null && _hote != id) return Task.CompletedTask;
        if (message.Refus is { } refus)
        {
            Etat = EtatTelephone.Refuse;
            Probleme = refus;
            Notifier();
        }
        else if (message.Vue is { } vue)
        {
            if (vue.Version != Protocole.Version)
            {
                Etat = EtatTelephone.Refuse;
                Probleme = "La tablette et ce téléphone n'ont pas la même version du jeu. Mettez-les à jour tous les deux, puis rejoignez la salle.";
            }
            else
            {
                _hote = id;
                Vue = vue;
                Etat = EtatTelephone.Relie;
                Probleme = null;
            }
            Notifier();
        }
        return Task.CompletedTask;
    });

    public Task SurErreurAsync(string code, string message) => Executer(() =>
    {
        if (Etat == EtatTelephone.Relie) return Task.CompletedTask;
        Probleme = code switch
        {
            "relay-failed" => "Les relais qui servent à retrouver la tablette ne répondent pas. Vérifiez que ce téléphone a internet.",
            "peer-connect-failed" or "handshake-failed" => "Ce téléphone ne parvient pas à joindre la tablette. Mettez-les sur le même Wi-Fi.",
            "decrypt-failed" => "Le code ne correspond pas à la salle de la tablette. Vérifiez-le.",
            "room-full" => "La salle est pleine.",
            _ => Probleme,
        };
        Notifier();
        return Task.CompletedTask;
    });

    private void Notifier() => Change?.Invoke();
}
