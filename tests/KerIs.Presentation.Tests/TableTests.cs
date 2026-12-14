using KerIs.Application;
using KerIs.Domain;
using KerIs.Infrastructure;

namespace KerIs.Presentation.Tests;

internal sealed class VoixEspion : IVoix
{
    public List<string> Dits { get; } = [];
    public Task DireAsync(string texte, CancellationToken ct = default) { Dits.Add(texte); return Task.CompletedTask; }
}

public class TableTests
{
    /// <summary>Une table à la troisième nuit de campagne, avec toutes les règles, sauf si l'on en demande une autre.</summary>
    private static (TableViewModel Table, VoixEspion Voix, MemoireVive Memoire) Table(int joueurs = 3, int graine = 7, int nuit = Nuit.NuitDesSurprises)
    {
        var voix = new VoixEspion();
        var memoire = new MemoireVive();
        var table = new TableViewModel(new NuitService(new FabriqueConteur()), voix, memoire) { Graine = graine };
        table.ChoisirNombre(joueurs);
        table.ChoisirNuit(nuit);
        return (table, voix, memoire);
    }

    /// <summary>Du clic « Commencer » jusqu'au premier choix secret : vœux lus, murmures gardés.</summary>
    private static async Task<TableViewModel> JusquAuPas(int joueurs = 3, int graine = 7)
    {
        var (table, _, _) = Table(joueurs, graine);
        await table.CommencerAsync();
        table.OuvrirLaNuit();
        while (table.Ecran == Ecran.Voeux) { table.VoirVoeu(); table.VoeuSuivant(); }
        while (table.Ecran == Ecran.Murmure) await table.GarderMurmureAsync();
        return table;
    }

    private static async Task ToutValider(TableViewModel table)
    {
        while (table.Ecran is Ecran.PasPassage or Ecran.PasChoix)
        {
            if (table.Ecran == Ecran.PasPassage) table.PretAChoisir();
            await table.ValiderMesPasAsync();
        }
    }

    [Fact]
    public async Task Un_clic_commence_la_nuit_et_le_conteur_lit_le_prologue()
    {
        var (table, voix, _) = Table(nuit: 1);

        await table.CommencerAsync();
        await Task.Delay(50);

        Assert.Equal(Ecran.Prologue, table.Ecran);
        Assert.Equal(3, table.Nuit!.Sonneurs.Count);
        Assert.Equal(Nuit1.Prologue[0], voix.Dits.First());
    }

    [Fact]
    public async Task Chaque_joueur_lit_son_voeu_en_secret_puis_la_maree_s_ouvre()
    {
        var (table, _, _) = Table(joueurs: 2);
        await table.CommencerAsync();
        table.OuvrirLaNuit();

        Assert.Equal(Ecran.Voeux, table.Ecran);
        Assert.Equal("Sonneur 1", table.JoueurDuVoeu!.Nom);
        Assert.False(table.VoeuVisible);
        table.VoirVoeu();
        Assert.True(table.VoeuVisible);
        table.VoeuSuivant();
        Assert.Equal("Sonneur 2", table.JoueurDuVoeu!.Nom);
        Assert.False(table.VoeuVisible);
        table.VoeuSuivant();

        Assert.Equal(Ecran.Murmure, table.Ecran);
        Assert.Equal(table.Nuit!.Contenu.Ouverture, table.Derniers.Single().Texte);
    }

    [Fact]
    public async Task Le_sablier_valide_les_pas_prevus_quand_il_est_vide()
    {
        var table = await JusquAuPas();
        Assert.Equal(Ecran.PasPassage, table.Ecran);
        var premier = table.SonneurQuiChoisit!;
        table.PretAChoisir();
        table.Prevoir(TypeAction.Marcher, "palais");

        for (var i = 0; i < TableViewModel.SecondesDuSablier; i++) await table.TicAsync();

        Assert.True(table.Nuit!.AChoisi(premier.Numero));
        Assert.Equal(Ecran.PasPassage, table.Ecran);
        Assert.NotEqual(premier, table.SonneurQuiChoisit);
    }

    [Fact]
    public async Task Le_devoilement_se_raconte_puis_la_table_monte_au_clocher()
    {
        var table = await JusquAuPas();
        table.PretAChoisir();
        table.Prevoir(TypeAction.Marcher, "marche");
        await table.ValiderMesPasAsync();
        await ToutValider(table);

        Assert.Equal(Ecran.Devoilement, table.Ecran);
        Assert.False(table.Devoile);
        await table.DevoilerAsync();

        Assert.True(table.Devoile);
        Assert.StartsWith("On dévoile les pas", table.Derniers[0].Texte);
        Assert.Contains(table.Derniers, l => l.Texte.Contains("rejoint le Marché"));
        table.MonterAuClocher();
        Assert.Equal(Ecran.Glas, table.Ecran);
        Assert.Contains("souffles gardés", table.Reserves);
    }

    [Fact]
    public async Task Le_choix_secret_ne_propose_que_ce_qui_est_possible()
    {
        var table = await JusquAuPas();
        table.PretAChoisir();
        var nuit = table.Nuit!;

        Assert.Empty(table.OptionsPour(nuit.HabitantDe("mael"))); // au quai, trop loin
        Assert.Contains(table.OptionsPour(nuit.HabitantDe("guenole")), o => o.Type == TypeAction.Parler && o.Possible);
        table.Prevoir(TypeAction.Parler, "mael");
        Assert.Contains("Maël", table.Erreur);
        table.Prevoir(TypeAction.Marcher, "quai");

        Assert.Null(table.Erreur);
        Assert.Contains(table.OptionsPour(nuit.HabitantDe("mael")), o => o.Type == TypeAction.Convaincre);
        Assert.Equal("Le Quai des Pêcheurs", table.LieuPrevu(table.SonneurQuiChoisit!));
        Assert.Equal(["Marcher jusqu'au Quai des Pêcheurs"], table.Plan(table.SonneurQuiChoisit!).Select(p => p.Libelle));
        table.Retirer(0);
        Assert.Empty(table.Plan(table.SonneurQuiChoisit!));
    }

    [Fact]
    public async Task En_duo_l_ecran_dit_qui_est_le_Pas_et_qui_est_l_Oreille()
    {
        var table = await JusquAuPas(joueurs: 6);
        table.PretAChoisir();
        var s = table.SonneurQuiChoisit!;

        Assert.Contains("est le Pas", table.Roles(s));
        Assert.Contains("est l'Oreille", table.Roles(s));
        Assert.Contains(table.OptionsPour(table.Nuit!.HabitantDe("guenole")), o => o.Type == TypeAction.Ecouter && o.Cout == 0);
        Assert.Contains("3 duos", table.Composition);
    }

    [Fact]
    public async Task Un_secret_lu_reste_dans_la_main_tant_qu_on_ne_le_dit_pas()
    {
        var table = await JusquAuPas();
        Assert.False(table.SignesPossibles); // personne n'a encore fouillé la grève
        table.Nuit!.LecturesDeSignes = 1;
        Assert.True(table.SignesPossibles);
        table.Ouvrir(Panneau.Signes);

        table.LireSigne(Signe.Mouette);
        var secret = table.SecretLu!;

        Assert.DoesNotContain(table.Recit, l => l.Texte.Contains(secret));
        await table.DireLeSecretAsync();
        Assert.Null(table.SecretLu);
        Assert.Equal(Panneau.Aucun, table.Panneau);
        Assert.Contains(table.Recit, l => l.Texte.EndsWith(secret));
        Assert.Equal(Ecran.PasPassage, table.Ecran);
    }

    [Fact]
    public async Task Le_dernier_glas_se_compose_note_par_note_a_partir_de_la_maree_7()
    {
        TableViewModel? table = null;
        for (var graine = 0; graine < 200 && table is null; graine++)
        {
            var t = await JusquAuPas(graine: graine);
            while (t.Ecran != Ecran.Fin && !(t.Ecran == Ecran.Glas && t.Nuit!.Maree >= Nuit.MareeDuDernierGlas))
            {
                if (t.Ecran == Ecran.Murmure) await t.GarderMurmureAsync();
                else if (t.Ecran is Ecran.PasPassage or Ecran.PasChoix) await ToutValider(t);
                else if (t.Ecran == Ecran.Devoilement) { await t.DevoilerAsync(); t.MonterAuClocher(); }
                else if (t.Ecran == Ecran.Glas) await t.LaisserMonterAsync();
                else if (t.Ecran == Ecran.DernierMot) await t.LaisserPartirAsync();
            }
            if (t.Ecran == Ecran.Glas) table = t;
        }
        Assert.NotNull(table);

        table.OuvrirComposeur();
        Assert.True(table.ComposeurOuvert);
        await table.TenterLeDernierGlasAsync();
        Assert.Contains("cinq notes", table.Erreur);
        var fragment = table.Nuit!.Fragment.Notes;
        for (var i = 0; i < 5; i++) table.ComposerNote(i, fragment[i]);
        await table.TenterLeDernierGlasAsync();

        Assert.Equal(Ecran.Fin, table.Ecran);
        Assert.True(table.Gagnee);
        Assert.Equal(3, table.Voeux.Count);
    }

    [Fact]
    public async Task Les_prenoms_et_le_conteur_sont_retenus_pour_la_prochaine_fois()
    {
        var (table, _, memoire) = Table(joueurs: 2);
        table.Nommer(0, "Anne");
        table.Nommer(1, "Brieuc");
        table.IaUrl = "http://192.168.1.20:11434/v1";
        table.IaModele = "llama3.2";
        await table.CommencerAsync();

        var suivante = new TableViewModel(new NuitService(new FabriqueConteur()), new VoixEspion(), memoire);
        await suivante.InitialiserAsync();

        Assert.Equal(["Anne", "Brieuc"], suivante.Noms);
        Assert.Equal("llama3.2", suivante.IaModele);
        Assert.StartsWith("Conteur IA", suivante.ConteurChoisi);
    }

    [Fact]
    public async Task La_premiere_nuit_saute_les_voeux_et_s_en_souvient()
    {
        var (table, _, memoire) = Table(nuit: 1);
        Assert.Contains("Première nuit", table.ReglesDeLaNuit);
        await table.CommencerAsync();
        table.OuvrirLaNuit();

        Assert.Equal(Ecran.Murmure, table.Ecran);
        Assert.Empty(table.Voeux);
        Assert.StartsWith("Pas de Bascule", table.TexteBascule);

        var suivante = new TableViewModel(new NuitService(new FabriqueConteur()), new VoixEspion(), memoire);
        await suivante.InitialiserAsync();
        Assert.Equal(1, suivante.NuitDeLaCampagne);
    }

    [Fact]
    public async Task Le_dernier_mot_part_tout_seul_quand_les_secondes_sont_ecoulees()
    {
        var table = await JusquAuPas();
        while (table.Ecran != Ecran.DernierMot && table.Ecran != Ecran.Fin)
        {
            if (table.Ecran == Ecran.Murmure) await table.GarderMurmureAsync();
            else if (table.Ecran is Ecran.PasPassage or Ecran.PasChoix) await ToutValider(table);
            else if (table.Ecran == Ecran.Devoilement) { await table.DevoilerAsync(); table.MonterAuClocher(); }
            else if (table.Ecran == Ecran.Glas) await table.LaisserMonterAsync();
        }
        Assert.Equal(Ecran.DernierMot, table.Ecran);
        var mot = table.DernierMot!;
        Assert.Equal(TableViewModel.SecondesDuDernierMot, table.SecondesDuMot);
        Assert.Contains(table.Derniers, l => l.Texte.Contains(mot.Extrait));

        for (var i = 0; i < TableViewModel.SecondesDuDernierMot; i++) await table.TicAsync();

        Assert.NotEqual(Ecran.DernierMot, table.Ecran);
        Assert.Equal(EtatSouvenir.Oublie, mot.Souvenir.Etat);
    }

    [Fact]
    public async Task Chaque_sonneur_montre_son_don()
    {
        var table = await JusquAuPas();
        var s = table.SonneurQuiChoisit!;

        Assert.StartsWith(Dons.Titre(s.Don), TableViewModel.Don(s));
        Assert.Equal(s.Don == Don.Veilleur, table.Vision(s) is not null);
    }
}
