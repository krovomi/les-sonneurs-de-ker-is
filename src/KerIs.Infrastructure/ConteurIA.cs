using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;
using KerIs.Application;
using KerIs.Domain;

namespace KerIs.Infrastructure;

/// <summary>
/// Le conteur IA : il reformule les faits du conteur écrit avec une vraie voix.
/// Il ne parle qu'aux moments forts ; les murmures et l'ouverture restent mot pour mot, car ils portent les règles et les indices.
/// </summary>
public sealed class ConteurIA(IChatClient client, ConteurEcrit faits) : IConteur
{
    private const string Consigne = """
        Tu es le conteur des Sonneurs de Kêr-Is, un jeu de société coopératif inspiré de la légende bretonne de Kêr-Is, la ville d'Is engloutie par la mer.
        Appelle toujours la ville Kêr-Is. La fille du roi Gradlon s'appelle Ahès.
        On te donne ce qui vient de se passer dans la partie. Raconte-le en français, au présent, en une à trois phrases courtes,
        comme la voix off d'un film de légende maritime : concret, sensoriel, des phrases courtes, des silences,
        et parfois une phrase laissée en suspens par des points de suspension pour faire monter l'attente.
        Règles strictes : n'invente aucun fait, aucun chiffre, aucune règle ; ne donne aucun conseil de jeu ;
        ne cite et ne résume jamais les souvenirs des habitants ; ne nomme aucune note de musique que les faits ne nomment pas ;
        recopie exactement les nombres donnés (marée, niveau d'eau).
        """;

    public async Task<IReadOnlyList<string>> RaconterAsync(IReadOnlyList<Evenement> evenements, Nuit nuit, CancellationToken ct = default)
    {
        var lignes = faits.Lignes(evenements).ToList();
        // Le dévoilement se raconte pas à pas, mot pour mot : chaque ligne dit ce qu'a fait un Sonneur.
        if (lignes.Count == 0 || evenements.Any(e => e is PasDevoiles) || !evenements.Any(Marquant)) return lignes;
        List<ChatMessage> messages =
        [
            new(ChatRole.System, Consigne),
            new(ChatRole.User, $"Marée {nuit.Maree} sur {Nuit.MareeFatale}.\nCe qui vient de se passer :\n- {string.Join("\n- ", lignes)}"),
        ];
        var reponse = await client.GetResponseAsync(messages, new ChatOptions { Temperature = 0.8f, MaxOutputTokens = 180 }, ct);
        var texte = reponse.Text?.Trim();
        return string.IsNullOrWhiteSpace(texte) ? lignes : [texte];
    }

    private static bool Marquant(Evenement e) =>
        e is MareeMonte or MareeTient or LieuEnglouti or ChantJoue or FausseNote or NuitGagnee or NuitPerdue or NotesReunies or DesLances
            or SouvenirOublie or BasculeRevelee or DernierGlasTente or DernierMot or SouvenirSauve;
}

/// <summary>Essaie l'IA ; si elle se tait, se trompe ou traîne, le conteur écrit prend le relais. La partie ne s'arrête jamais.</summary>
public sealed class ConteurAvecRepli(IConteur principal, IConteur repli, TimeSpan delai) : IConteur
{
    public async Task<IReadOnlyList<string>> RaconterAsync(IReadOnlyList<Evenement> evenements, Nuit nuit, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(delai);
        try
        {
            return await principal.RaconterAsync(evenements, nuit, cts.Token);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return await repli.RaconterAsync(evenements, nuit, ct);
        }
    }
}

/// <summary>Sans réglage, le conteur écrit. Avec une adresse et un modèle, l'IA choisie par les joueurs, avec repli.</summary>
public sealed class FabriqueConteur : IFabriqueConteur
{
    public static readonly TimeSpan Delai = TimeSpan.FromSeconds(10);

    public IConteur Creer(ReglagesConteur? reglages)
    {
        if (reglages is null || !Uri.TryCreate(reglages.Url, UriKind.Absolute, out var adresse)) return new ConteurEcrit();
        try
        {
            var client = new OpenAIClient(new ApiKeyCredential(reglages.Cle ?? "sans-cle"), new OpenAIClientOptions { Endpoint = adresse })
                .GetChatClient(reglages.Modele)
                .AsIChatClient();
            return new ConteurAvecRepli(new ConteurIA(client, new ConteurEcrit()), new ConteurEcrit(), Delai);
        }
        catch (Exception)
        {
            // Un appareil qui ne sait pas créer le client (navigateur trop strict, réglage illisible) : la nuit se joue quand même.
            return new ConteurEcrit();
        }
    }
}
