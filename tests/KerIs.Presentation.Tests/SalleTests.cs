using KerIs.Application;
using KerIs.Domain;
using KerIs.Infrastructure;
using KerIs.Presentation.Salle;

namespace KerIs.Presentation.Tests;

/// <summary>Une salle en mémoire : chaque message arrive tout de suite, et l'on garde tout ce que chaque appareil a reçu.</summary>
internal sealed class ReseauMemoire
{
    private readonly Dictionary<string, (string Salle, IRecepteurSalle Recepteur)> _membres = [];
    private int _suivant;

    public Dictionary<string, List<string>> Recus { get; } = [];

    public CanalMemoire Canal() => new(this);

    public string NouvelId() => $"appareil-{++_suivant}";

    public async Task EntrerAsync(string id, string salle, IRecepteurSalle recepteur)
    {
        var deja = _membres.Where(m => m.Value.Salle == salle).ToList();
        _membres[id] = (salle, recepteur);
        Recus[id] = [];
        foreach (var (autre, (_, r)) in deja)
        {
            await r.SurArriveeAsync(id);
            await recepteur.SurArriveeAsync(autre);
        }
    }

    public async Task EnvoyerAsync(string de, string message, string? a)
    {
        var salle = _membres[de].Salle;
        foreach (var (id, (s, r)) in _membres.ToList())
        {
            if (id == de || s != salle || a is not null && a != id) continue;
            Recus[id].Add(message);
            await r.SurMessageAsync(de, message);
        }
    }

    public async Task SortirAsync(string id)
    {
        if (!_membres.Remove(id, out var moi)) return;
        foreach (var (_, (s, r)) in _membres.ToList())
            if (s == moi.Salle) await r.SurDepartAsync(id);
    }
}

internal sealed class CanalMemoire(ReseauMemoire reseau) : ICanalSalle
{
    public string? Id { get; private set; }
    public async Task<string> OuvrirAsync(string code, IRecepteurSalle recepteur, bool local = false)
    {
        Id = reseau.NouvelId(); // comme dans le navigateur : on peut envoyer dès que les autres arrivent
        await reseau.EntrerAsync(Id, code, recepteur);
        return Id;
    }
    public Task EnvoyerAsync(string message, string? appareil = null) => Id is null ? Task.CompletedTask : reseau.EnvoyerAsync(Id, message, appareil);
    public Task<int?> MesurerAsync(string appareil) => Task.FromResult<int?>(12);
    public async Task FermerAsync() { if (Id is { } id) await reseau.SortirAsync(id); Id = null; }
}

internal sealed class AppareilFixe(string jeton, string modele = "Pixel 8") : IAppareilLocal
{
    public Task<DescriptionAppareil> DecrireAsync() => Task.FromResult(new DescriptionAppareil(modele, "Android 15", "Chrome", TypeAppareil.Telephone));
    public Task<string> JetonAsync() => Task.FromResult(jeton);
}

public class SalleTests
{
    private const string Code = "KX74PQ";

    private sealed record Partie(TableViewModel Table, SalleHote Salle, ReseauMemoire Reseau);

    private static async Task<Partie> OuvrirAsync(int joueurs = 4, int graine = 7)
    {
        var table = new TableViewModel(new NuitService(new FabriqueConteur()), new VoixEspion(), new MemoireVive()) { Graine = graine };
        table.ChoisirNombre(joueurs);
        table.ChoisirNuit(Nuit.NuitDesSurprises); // toutes les règles, vœux compris
        var reseau = new ReseauMemoire();
        var salle = new SalleHote(table, reseau.Canal()) { Battement = null, Regroupement = TimeSpan.Zero };
        await salle.OuvrirAsync(code: Code);
        return new Partie(table, salle, reseau);
    }

    private static async Task<(TelephoneViewModel Vm, CanalMemoire Canal)> TelephoneAsync(Partie p, string jeton, int? place = null, string? nom = null)
    {
        var canal = p.Reseau.Canal();
        var tel = new TelephoneViewModel(canal, new AppareilFixe(jeton));
        await tel.RejoindreAsync("kx7 4pq");
        if (place is { } j) await tel.PrendrePlaceAsync(j, nom);
        return (tel, canal);
    }

    /// <summary>La tablette lit son tour des vœux, les téléphones disent qu'ils ont lu.</summary>
    private static async Task VoeuxAsync(Partie p, params TelephoneViewModel[] telephones)
    {
        p.Table.OuvrirLaNuit();
        while (p.Table.JoueurDuVoeu is not null) { p.Table.VoirVoeu(); p.Table.VoeuSuivant(); }
        foreach (var t in telephones) await t.VoeuLuAsync();
    }

    /// <summary>Les murmures : sur le téléphone de son Sonneur s'il est relié, sinon sur la tablette.</summary>
    private static async Task MurmuresAsync(Partie p, params TelephoneViewModel[] telephones)
    {
        for (var garde = 0; p.Table.Ecran == Ecran.Murmure && garde < 20; garde++)
        {
            if (p.Table.MurmureSurTelephone)
            {
                var porteur = telephones.First(t => t.Vue?.Murmure is not null);
                await porteur.GarderMurmureAsync();
            }
            else await p.Table.GarderMurmureAsync();
        }
    }

    [Fact]
    public async Task Un_telephone_rejoint_avec_le_code_et_prend_sa_place_avec_son_prenom()
    {
        var p = await OuvrirAsync();

        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 1, nom: "Maël");

        Assert.Equal(EtatTelephone.Relie, a.Etat);
        Assert.Equal(1, a.Vue!.Joueur);
        Assert.Equal("Maël", a.Vue.Nom);
        Assert.Equal("Maël", p.Table.Noms[1]);
        Assert.Equal(4, a.Vue.Places.Count);
        var appareil = Assert.Single(p.Salle.Appareils);
        Assert.Equal("Pixel 8", appareil.Modele);
        Assert.Equal("Android 15, Chrome", appareil.Detail);
        Assert.Equal(1, appareil.Joueur);
        Assert.Contains(1, p.Table.JoueursRelies);
    }

    [Fact]
    public async Task Une_place_tenue_par_un_telephone_present_est_refusee_a_un_autre()
    {
        var p = await OuvrirAsync();
        await TelephoneAsync(p, "jeton-a", place: 1);

        var (b, _) = await TelephoneAsync(p, "jeton-b", place: 1);

        Assert.Null(b.Vue!.Joueur);
        Assert.Contains("déjà prise", b.Erreur);
        await b.PrendrePlaceAsync(2);
        Assert.Equal(2, b.Vue!.Joueur);
        Assert.Null(b.Erreur);
    }

    [Fact]
    public async Task Chaque_telephone_ne_recoit_que_son_propre_voeu_et_la_tablette_saute_les_joueurs_relies()
    {
        var p = await OuvrirAsync();
        var (a, ca) = await TelephoneAsync(p, "jeton-a", place: 1);
        var (b, _) = await TelephoneAsync(p, "jeton-b", place: 2);
        await p.Table.CommencerAsync();
        var n = p.Table.Nuit!;

        p.Table.OuvrirLaNuit();

        Assert.Equal(n.Joueurs[0], p.Table.JoueurDuVoeu);
        Assert.Equal(n.Joueurs[1].Voeu.Texte, a.Vue!.Voeu);
        Assert.Equal(n.Joueurs[2].Voeu.Texte, b.Vue!.Voeu);
        Assert.DoesNotContain(p.Reseau.Recus[ca.Id!], m => m.Contains(n.Joueurs[2].Voeu.Texte) || m.Contains(n.Joueurs[0].Voeu.Texte));

        p.Table.VoirVoeu();
        p.Table.VoeuSuivant();
        Assert.Equal(n.Joueurs[3], p.Table.JoueurDuVoeu);
        p.Table.VoirVoeu();
        p.Table.VoeuSuivant();

        Assert.Equal(Ecran.Voeux, p.Table.Ecran);
        Assert.Equal([1, 2], p.Table.VoeuxEnAttente);
        await a.VoeuLuAsync();
        Assert.Equal(Ecran.Voeux, p.Table.Ecran);
        Assert.True(a.Vue!.VoeuLu);
        await b.VoeuLuAsync();
        Assert.NotEqual(Ecran.Voeux, p.Table.Ecran);
    }

    [Fact]
    public async Task Le_murmure_s_affiche_sur_le_seul_telephone_de_son_sonneur()
    {
        var p = await OuvrirAsync(joueurs: 3);
        var (a, ca) = await TelephoneAsync(p, "jeton-a", place: 0);
        var (b, cb) = await TelephoneAsync(p, "jeton-b", place: 1);
        await p.Table.CommencerAsync();
        await VoeuxAsync(p, a, b);
        var n = p.Table.Nuit!;
        var vus = new HashSet<string>();

        for (var garde = 0; p.Table.Ecran == Ecran.Murmure && garde < 10; garde++)
        {
            var texte = n.TexteDuMurmure!;
            var pour = n.SonneurDuMurmure!.Numero;
            if (pour == n.Joueurs[0].Sonneur)
            {
                Assert.True(p.Table.MurmureSurTelephone);
                Assert.Equal(texte, a.Vue!.Murmure);
                Assert.Null(b.Vue!.Murmure);
                Assert.DoesNotContain(p.Reseau.Recus[cb.Id!], m => m.Contains(texte));
                await a.DireMurmureAsync();
                vus.Add("a");
            }
            else if (pour == n.Joueurs[1].Sonneur)
            {
                Assert.Equal(texte, b.Vue!.Murmure);
                Assert.Null(a.Vue!.Murmure);
                Assert.DoesNotContain(p.Reseau.Recus[ca.Id!], m => m.Contains(texte));
                await b.GarderMurmureAsync();
                vus.Add("b");
            }
            else
            {
                Assert.False(p.Table.MurmureSurTelephone);
                await p.Table.GarderMurmureAsync();
            }
        }

        Assert.Equal(["a", "b"], vus.Order());
        Assert.Equal(Ecran.PasPassage, p.Table.Ecran);
    }

    [Fact]
    public async Task Les_telephones_choisissent_en_meme_temps_que_la_tablette_et_le_sablier_valide_les_retardataires()
    {
        var p = await OuvrirAsync(joueurs: 4);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 1);
        var (b, _) = await TelephoneAsync(p, "jeton-b", place: 2);
        await p.Table.CommencerAsync();
        await VoeuxAsync(p, a, b);
        await MurmuresAsync(p, a, b);
        var n = p.Table.Nuit!;
        var sa = n.SonneurDe(n.Joueurs[1].Sonneur);
        var sb = n.SonneurDe(n.Joueurs[2].Sonneur);

        Assert.Equal(Ecran.PasPassage, p.Table.Ecran);
        Assert.Equal(TableViewModel.SecondesDuSablier, p.Table.SecondesTelephones);
        Assert.NotNull(a.Vue!.Pas);
        Assert.Equal(sa.Numero, a.Vue.Pas!.Sonneur);
        Assert.Equal(TableViewModel.SecondesDuSablier, a.Vue.Secondes);
        Assert.DoesNotContain(p.Table.SonneurQuiChoisit!.Numero, new[] { sa.Numero, sb.Numero });

        // La tablette fait choisir son premier Sonneur pendant que le téléphone A prévoit et valide.
        var tablette = p.Table.SonneurQuiChoisit!;
        p.Table.PretAChoisir();
        await a.PrevoirAsync(TypeAction.Fouiller);
        Assert.Single(a.Vue!.Pas!.Plan);
        Assert.Equal(sa.Souffles - 1, a.Vue.Pas.Restants);
        await a.ValiderAsync();
        Assert.True(n.AChoisi(sa.Numero));
        Assert.True(a.Vue!.Pas!.Valide);
        Assert.Equal(Ecran.PasChoix, p.Table.Ecran);
        Assert.Equal(tablette.Numero, p.Table.SonneurQuiChoisit!.Numero);
        await p.Table.ValiderMesPasAsync();
        while (p.Table.SonneurQuiChoisit is not null)
        {
            p.Table.PretAChoisir();
            await p.Table.ValiderMesPasAsync();
        }

        // B ne valide pas : la tablette attend, puis le sablier des téléphones valide pour lui.
        Assert.Equal(Ecran.PasPassage, p.Table.Ecran);
        Assert.Equal([sb.Numero], p.Table.TelephonesEnAttente.Select(s => s.Numero));
        for (var i = 0; i < TableViewModel.SecondesDuSablier; i++) await p.Table.TicTelephonesAsync();

        Assert.True(n.AChoisi(sb.Numero));
        Assert.Equal(Ecran.Devoilement, p.Table.Ecran);
        Assert.Equal("devoilement", b.Vue!.Ecran);
    }

    [Fact]
    public async Task Le_secret_d_un_signe_ne_va_qu_au_telephone_qui_l_a_lu_jusqu_a_ce_qu_il_le_dise()
    {
        var p = await OuvrirAsync(joueurs: 3);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 0);
        var (b, cb) = await TelephoneAsync(p, "jeton-b", place: 1);
        await p.Table.CommencerAsync();
        await VoeuxAsync(p, a, b);
        Assert.Equal(Ecran.Murmure, p.Table.Ecran);

        // Sans grève fouillée, pas de carte : le téléphone le dit, et rien n'est lu.
        Assert.Equal(0, a.Vue!.Lectures);
        Assert.False(a.Vue.SignesPossibles);
        await a.LireSigneAsync(Signe.Cloche);
        Assert.Null(a.Vue!.Secret);
        Assert.Contains("fouillez", a.Vue.Erreur);
        a.FermerErreur();

        // A fouille la grève depuis son téléphone ; au dévoilement, la table gagne une lecture.
        await MurmuresAsync(p, a, b);
        await a.PrevoirAsync(TypeAction.Fouiller);
        await a.ValiderAsync();
        await b.ValiderAsync();
        while (p.Table.SonneurQuiChoisit is not null)
        {
            p.Table.PretAChoisir();
            await p.Table.ValiderMesPasAsync();
        }
        Assert.Equal(Ecran.Devoilement, p.Table.Ecran);
        await p.Table.DevoilerAsync();
        Assert.Equal(1, p.Table.Lectures);
        Assert.Equal(1, b.Vue!.Lectures);
        Assert.True(a.Vue!.SignesPossibles);

        await a.LireSigneAsync(Signe.Cloche);

        var secret = a.Vue!.Secret!;
        Assert.Equal(Signe.Cloche, secret.Signe);
        Assert.Null(b.Vue!.Secret);
        Assert.Equal(0, b.Vue.Lectures); // la carte est lue pour toute la table
        Assert.False(b.Vue.SignesPossibles);
        Assert.DoesNotContain(p.Reseau.Recus[cb.Id!], m => m.Contains(secret.Texte));
        Assert.DoesNotContain(p.Table.Recit, l => l.Texte.Contains(secret.Texte));

        await a.DireSecretAsync();

        Assert.Null(a.Vue!.Secret);
        Assert.Contains(secret.Texte, p.Table.Nuit!.Journal);
    }

    [Fact]
    public async Task Un_telephone_qui_revient_retrouve_sa_place_et_la_tablette_reprend_son_tour_en_attendant()
    {
        var p = await OuvrirAsync(joueurs: 3);
        var (a, ca) = await TelephoneAsync(p, "jeton-a", place: 1);
        await p.Table.CommencerAsync();

        await ca.FermerAsync(); // le téléphone s'éteint sans prévenir
        Assert.False(p.Table.JoueurRelie(1));
        var hors = Assert.Single(p.Salle.Appareils);
        Assert.False(hors.Present);
        Assert.Equal(1, hors.Joueur);

        p.Table.OuvrirLaNuit();
        Assert.Equal(p.Table.Nuit!.Joueurs[0], p.Table.JoueurDuVoeu);
        p.Table.VoirVoeu();
        p.Table.VoeuSuivant();
        Assert.Equal(p.Table.Nuit!.Joueurs[1], p.Table.JoueurDuVoeu); // sans téléphone, la tablette passe au joueur 2

        var (retour, _) = await TelephoneAsync(p, "jeton-a");
        Assert.Equal(1, retour.Vue!.Joueur);
        Assert.True(p.Table.JoueurRelie(1));
        Assert.True(Assert.Single(p.Salle.Appareils).Present);
    }

    [Fact]
    public async Task La_tablette_reprend_le_pas_d_un_telephone_muet_avec_ce_qu_il_avait_prevu()
    {
        var p = await OuvrirAsync(joueurs: 2);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 1);
        await p.Table.CommencerAsync();
        await VoeuxAsync(p, a);
        await MurmuresAsync(p, a);
        var n = p.Table.Nuit!;
        var sa = n.SonneurDe(n.Joueurs[1].Sonneur);
        await a.PrevoirAsync(TypeAction.Fouiller);

        p.Table.ReprendreLePas(sa.Numero);

        Assert.False(p.Table.ChoisitSurTelephone(sa));
        Assert.Null(a.Vue!.Pas);
        Assert.Single(n.PlanDe(sa.Numero));
        while (p.Table.SonneurQuiChoisit is { } s)
        {
            p.Table.PretAChoisir();
            await p.Table.ValiderMesPasAsync();
        }
        Assert.Equal(Ecran.Devoilement, p.Table.Ecran);
    }

    [Fact]
    public async Task Sur_son_telephone_on_choisit_quel_souvenir_ancrer()
    {
        var p = await OuvrirAsync(joueurs: 3);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 0);
        await p.Table.CommencerAsync();
        await VoeuxAsync(p, a);
        await MurmuresAsync(p, a);

        // Marcher, s'il le faut, jusqu'à un lieu habité, puis ancrer le souvenir le plus récent d'un habitant.
        var pas = a.Vue!.Pas!;
        if (!pas.Lieux.Any(l => l.Ici && l.Habitants.Count > 0))
            await a.PrevoirAsync(TypeAction.Marcher, pas.Lieux.First(l => l.PeutMarcher && l.Habitants.Count > 0).Id);
        var ancres = a.Vue!.Pas!.Lieux.Single(l => l.Ici).Habitants
            .SelectMany(h => h.Options).Where(o => o.Type == TypeAction.Ancrer && o.Possible).ToList();
        Assert.True(ancres.Count > 1);
        var choisi = ancres.MaxBy(o => o.Souvenir)!;
        Assert.True(choisi.Souvenir > 0);

        await a.PrevoirAsync(choisi.Type, choisi.Cible, choisi.Souvenir);

        var plan = a.Vue!.Pas!.Plan;
        Assert.Contains(plan, x => x.Libelle.StartsWith($"Ancrer le {TableViewModel.Rang(choisi.Souvenir)} souvenir"));
        var deja = a.Vue.Pas.Lieux.Single(l => l.Ici).Habitants.SelectMany(h => h.Options)
            .Single(o => o.Type == TypeAction.Ancrer && o.Cible == choisi.Cible && o.Souvenir == choisi.Souvenir);
        Assert.False(deja.Possible); // le même souvenir ne s'ancre pas deux fois
    }

    [Fact]
    public async Task En_duo_les_deux_telephones_du_sonneur_voient_et_composent_le_meme_plan()
    {
        var p = await OuvrirAsync(joueurs: 6);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 0);
        var (b, _) = await TelephoneAsync(p, "jeton-b", place: 1);
        await p.Table.CommencerAsync();
        var n = p.Table.Nuit!;
        Assert.Equal(n.Joueurs[0].Sonneur, n.Joueurs[1].Sonneur);
        await VoeuxAsync(p, a, b);
        await MurmuresAsync(p, a, b);

        await a.PrevoirAsync(TypeAction.Fouiller);

        Assert.True(a.Vue!.Pas!.Duo);
        Assert.Equal(a.Vue.Pas.Plan, b.Vue!.Pas!.Plan);
        await b.RetirerAsync(0);
        Assert.Empty(a.Vue!.Pas!.Plan);
    }

    [Fact]
    public async Task La_liste_des_appareils_dit_ce_que_fait_chaque_joueur()
    {
        var p = await OuvrirAsync(joueurs: 3);
        var (a, _) = await TelephoneAsync(p, "jeton-a", place: 0);
        var (b, _) = await TelephoneAsync(p, "jeton-b");
        Assert.Equal("Prêt pour la nuit", p.Salle.Appareils.Single(x => x.Joueur == 0).Activite);
        Assert.Equal("Choisit sa place", p.Salle.Appareils.Single(x => x.Joueur is null).Activite);

        await p.Table.CommencerAsync();
        p.Table.OuvrirLaNuit();

        Assert.Equal("Lit son vœu", p.Salle.Appareils.Single(x => x.Joueur == 0).Activite);
        p.Salle.Attribuer(p.Salle.Appareils.Single(x => x.Joueur is null).Id, 2);
        Assert.Equal(2, b.Vue!.Joueur);
        p.Salle.Liberer(p.Salle.Appareils.Single(x => x.Joueur == 2).Id);
        Assert.Null(b.Vue!.Joueur);
        Assert.Equal("place", b.Vue.Ecran);
    }

    [Fact]
    public async Task L_adresse_a_scanner_porte_le_code_et_l_appli_installee_donne_l_adresse_en_ligne()
    {
        var p = await OuvrirAsync();

        Assert.Equal("https://krovomi.github.io/les-sonneurs-de-ker-is/jouer/?salle=KX74PQ", p.Salle.AdresseRejoindre("https://0.0.0.1/"));
        Assert.Equal("https://krovomi.github.io/les-sonneurs-de-ker-is/jouer/?salle=KX74PQ", p.Salle.AdresseRejoindre("app://0.0.0.1/"));
        Assert.Equal("http://127.0.0.1:8089/jeu/jouer/?salle=KX74PQ", p.Salle.AdresseRejoindre("http://127.0.0.1:8089/jeu/jouer/"));
        Assert.Equal("KX7 4PQ", CodeSalle.Afficher(p.Salle.Code!));
        Assert.Null(CodeSalle.Normaliser("KX0 4PQ"));
        Assert.Equal("KX74PQ", CodeSalle.Normaliser(" kx7-4pq "));
    }
}
