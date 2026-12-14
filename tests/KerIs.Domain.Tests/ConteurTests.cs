using Microsoft.Extensions.AI;
using KerIs.Application;
using KerIs.Infrastructure;

namespace KerIs.Domain.Tests;

/// <summary>Un modèle de langage factice : répond un texte fixe, ou échoue, ou traîne.</summary>
internal sealed class ClientFactice(Func<CancellationToken, Task<string>> reponse) : IChatClient
{
    public int Appels { get; private set; }
    public IList<ChatMessage> Derniers { get; private set; } = [];

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Appels++;
        Derniers = messages.ToList();
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, await reponse(cancellationToken)));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;
    public void Dispose() { }
}

internal sealed class FabriqueFixe(IConteur conteur) : IFabriqueConteur
{
    public IConteur Creer(ReglagesConteur? reglages) => conteur;
}

public class ConteurTests
{
    private static Nuit NuitOuverte()
    {
        var nuit = new Nuit(["Anne"], new HasardScripte()).Neutre();
        nuit.Commencer();
        return nuit;
    }

    [Fact]
    public async Task Le_service_raconte_l_ouverture_puis_affiche_les_souvenirs_mot_pour_mot()
    {
        var service = new NuitService(new FabriqueConteur());

        var ouverture = await service.CommencerAsync(["Anne"], graine: 7, nuitDeLaCampagne: 1);
        Assert.Equal(Nuit1.Ouverture, ouverture.Single().Texte);

        await service.RecevoirMurmureAsync(garder: true);
        await service.MarcherAsync(1, "quai");
        var lignes = await service.ParlerAsync(1, "mael");

        var souvenir = service.Nuit!.HabitantDe("mael").Souvenirs[4];
        Assert.Contains(lignes, l => l.Ton == TonRecit.Souvenir && l.Texte == $"Maël : « {souvenir.Texte} »");
        Assert.Contains(lignes, l => l.Ton == TonRecit.Conteur);
        Assert.Equal(service.Recit.Count, ouverture.Count + 1 + 1 + lignes.Count);
    }

    [Fact]
    public async Task Une_regle_refusee_remonte_et_ne_change_rien()
    {
        var service = new NuitService(new FabriqueConteur());
        await service.CommencerAsync(["Anne"], graine: 7);
        var avant = service.Recit.Count;

        var refus = await Assert.ThrowsAsync<KerIsException>(() => service.MarcherAsync(1, "quai"));

        Assert.Equal("phase", refus.Code);
        Assert.Equal(avant, service.Recit.Count);
    }

    [Fact]
    public async Task Le_conteur_ecrit_a_une_phrase_pour_chaque_moment_fort()
    {
        var nuit = NuitOuverte();
        var lieu = nuit.LieuDe("port");
        var gwen = nuit.HabitantDe("gwen");
        Evenement[] moments =
        [
            new MareeMonte(2, CauseMaree.Ressac, Nuit1.Ressacs()[3]), new MareeMonte(3, CauseMaree.Vague), new MareeMonte(4, CauseMaree.FausseNote),
            new EauMonte(lieu), new LieuEnglouti(lieu), new SouvenirOublie(gwen, gwen.Souvenirs[2]), new DesLances(gwen, [FaceDe.Perle, FaceDe.Vague]),
            new ChantJoue(Chants.Reflux), new FausseNote(Note.Mi, [Note.Mi]), new NotesReunies(), new NuitGagnee(5), new NuitPerdue(8),
        ];

        var lignes = await new ConteurEcrit().RaconterAsync(moments, nuit);

        Assert.Equal(moments.Length, lignes.Count);
        Assert.Contains("note du Chant est perdue", lignes[5]);
        Assert.Contains("perle, vague", lignes[6]);
    }

    [Fact]
    public async Task Le_conteur_ecrit_raconte_aussi_le_nouveau_tour_mais_jamais_un_secret_lu()
    {
        var nuit = NuitOuverte();
        var s = nuit.SonneurDe(1);
        var gwen = nuit.HabitantDe("gwen");
        var cartes = Nuit1.Ressacs();
        Evenement[] moments =
        [
            new PasChoisi(s), new PasDevoiles([s]), new PasManque(s, new ActionPrevue(TypeAction.Parler, "mael"), "Maël est au Quai des Pêcheurs."),
            new SonneurEcoute(s, gwen), new GreveFouillee(s, nuit.LieuDe("port")), new BasculeRevelee(nuit.Bascule),
            new DernierGlasTente([Note.Re, Note.Do, Note.La, Note.Sol, Note.Re], true), new DernierGlasTente([Note.Re, Note.Re, Note.Re, Note.Re, Note.Re], false),
            new VoeuAccompli(nuit.Joueurs[0]), new MareeTient(7, cartes.First(c => c.Type == TypeRessac.Accalmie)),
            new MareeBaisse(6, cartes.First(c => c.Type == TypeRessac.RefluxDeTempete)), new MareeMonte(8, CauseMaree.DernierGlas), new SecretPartage("La cloche Marie sonne encore."),
        ];

        var lignes = await new ConteurEcrit().RaconterAsync(moments, nuit);

        Assert.Equal(moments.Length, lignes.Count);
        Assert.Contains("Piochez une carte de grève", lignes[4]);
        Assert.StartsWith("Retournement : Un habitant a menti.", lignes[5]);
        Assert.Contains("La marée reste à 7", lignes[9]);
        Assert.Empty(await new ConteurEcrit().RaconterAsync([new SecretRevele(Signe.Cle, "chut")], nuit));
    }

    [Fact]
    public async Task Le_devoilement_se_raconte_pas_a_pas_et_le_secret_d_un_signe_reste_dans_la_main()
    {
        var service = new NuitService(new FabriqueConteur());
        await service.CommencerAsync(["Anne", "Brieuc"], graine: 7);
        while (service.Nuit!.Phase == Phase.Murmures) await service.RecevoirMurmureAsync(garder: true);
        var avant = service.Recit.Count;

        service.Prevoir(1, TypeAction.Marcher, "marche");
        service.Prevoir(2, TypeAction.Fouiller);
        Assert.Equal(avant, service.Recit.Count);
        await service.ChoisirEnSecretAsync(1);
        var lignes = await service.DevoilerAsync();

        Assert.StartsWith("On dévoile les pas", lignes[0].Texte);
        Assert.Contains(lignes, l => l.Texte.Contains("rejoint le Marché"));
        Assert.Contains(lignes, l => l.Texte.Contains("Piochez une carte de grève"));
        Assert.Contains(lignes, l => l.Texte.StartsWith("Le glas sonne"));

        var secret = service.LireSigne(Signe.Coquille);
        Assert.False(string.IsNullOrWhiteSpace(secret));
        Assert.DoesNotContain(service.Recit, l => l.Texte.Contains(secret));
        await service.DireALaTableAsync(secret);
        Assert.Contains(service.Recit, l => l.Texte.EndsWith(secret));
    }

    [Fact]
    public async Task Le_conteur_IA_laisse_le_devoilement_mot_pour_mot()
    {
        var nuit = NuitOuverte();
        var client = new ClientFactice(_ => Task.FromResult("La mer gronde."));
        var conteur = new ConteurIA(client, new ConteurEcrit());

        var lignes = await conteur.RaconterAsync([new PasDevoiles([nuit.SonneurDe(1)]), new MareeMonte(2, CauseMaree.Vague)], nuit);

        Assert.Equal(0, client.Appels);
        Assert.Equal(2, lignes.Count);
    }

    [Fact]
    public async Task Le_conteur_IA_reformule_les_moments_forts_mais_laisse_les_pas_ordinaires_tels_quels()
    {
        var nuit = NuitOuverte();
        var client = new ClientFactice(_ => Task.FromResult("La mer gronde sous les quais."));
        var conteur = new ConteurIA(client, new ConteurEcrit());

        var fort = await conteur.RaconterAsync([new MareeMonte(2, CauseMaree.Vague)], nuit);
        var ordinaire = await conteur.RaconterAsync([new SonneurMarche(nuit.SonneurDe(1), nuit.LieuDe("quai"))], nuit);

        Assert.Equal(["La mer gronde sous les quais."], fort);
        Assert.Equal(1, client.Appels);
        Assert.Contains("La marée monte à 2", client.Derniers.Last().Text);
        Assert.Contains("le Quai des Pêcheurs", ordinaire.Single());
    }

    [Fact]
    public async Task Si_l_IA_echoue_le_conteur_ecrit_prend_le_relais()
    {
        var nuit = NuitOuverte();
        var panne = new ConteurIA(new ClientFactice(_ => throw new HttpRequestException("hors ligne")), new ConteurEcrit());
        var conteur = new ConteurAvecRepli(panne, new ConteurEcrit(), TimeSpan.FromSeconds(5));

        var lignes = await conteur.RaconterAsync([new MareeMonte(2, CauseMaree.Vague)], nuit);

        Assert.Equal("La vague frappe la digue. Une fois. La marée monte à 2…", lignes.Single());
    }

    [Fact]
    public async Task Si_l_IA_traine_le_conteur_ecrit_prend_le_relais()
    {
        var nuit = NuitOuverte();
        var lente = new ConteurIA(new ClientFactice(async ct => { await Task.Delay(TimeSpan.FromSeconds(30), ct); return "trop tard"; }), new ConteurEcrit());
        var conteur = new ConteurAvecRepli(lente, new ConteurEcrit(), TimeSpan.FromMilliseconds(100));

        var lignes = await conteur.RaconterAsync([new MareeMonte(2, CauseMaree.Vague)], nuit);

        Assert.Equal("La vague frappe la digue. Une fois. La marée monte à 2…", lignes.Single());
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "llama3.2")]
    [InlineData("pas une adresse", "llama3.2")]
    public void Sans_reglage_valide_c_est_le_conteur_ecrit(string? url, string? modele)
    {
        var reglages = ReglagesConteur.Depuis(url, modele, null);

        Assert.IsType<ConteurEcrit>(new FabriqueConteur().Creer(reglages));
    }

    [Fact]
    public void Avec_une_adresse_et_un_modele_c_est_l_IA_avec_repli()
    {
        var reglages = ReglagesConteur.Depuis(" http://192.168.1.20:11434/v1 ", "llama3.2", "");

        Assert.Equal("http://192.168.1.20:11434/v1", reglages!.Url);
        Assert.Null(reglages.Cle);
        Assert.IsType<ConteurAvecRepli>(new FabriqueConteur().Creer(reglages));
    }
}
