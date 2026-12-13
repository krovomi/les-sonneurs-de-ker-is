namespace KerIs.Domain.Tests;

/// <summary>Le tour adopté le 13/12 : pas choisis en secret puis dévoilés, duos de 6 à 10, trois paquets, Bascule, Dernier Glas, vœux, signes.</summary>
public class TourTests
{
    private static (Nuit Nuit, HasardScripte Hasard) Ouvrir(int joueurs = 3, Action<HasardScripte>? avant = null)
    {
        var hasard = new HasardScripte();
        avant?.Invoke(hasard);
        var nuit = new Nuit(Enumerable.Range(1, joueurs).Select(i => $"J{i}").ToList(), hasard).Neutre();
        nuit.Commencer();
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garder: false);
        return (nuit, hasard);
    }

    /// <summary>Un ressac sans rien jouer ; renvoie ce qui s'est passé.</summary>
    private static List<Evenement> Ressac(Nuit nuit)
    {
        if (nuit.Phase == Phase.Pas) nuit.SonnerLeGlas();
        var ev = nuit.LaisserMonterLaMaree().ToList();
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garder: false);
        return ev;
    }

    private static KerIsException Refus(Action action) => Assert.Throws<KerIsException>(action);

    // ------------------------------------------------------------------ Les duos

    [Theory]
    [InlineData(5, 5)]
    [InlineData(6, 3)]
    [InlineData(7, 4)]
    [InlineData(8, 4)]
    [InlineData(10, 5)]
    public void Le_nombre_de_sonneurs_suit_le_nombre_de_joueurs(int joueurs, int sonneurs)
    {
        var nuit = new Nuit(Enumerable.Repeat("", joueurs).ToList(), new HasardScripte()).Neutre();

        Assert.Equal(sonneurs, nuit.Sonneurs.Count);
        Assert.Equal(joueurs, nuit.Joueurs.Count);
        Assert.Equal(joueurs, nuit.Joueurs.Select(j => j.Voeu.Id).Distinct().Count());
    }

    [Fact]
    public void De_6_a_10_joueurs_on_joue_en_duos_et_le_dernier_seul_si_le_compte_est_impair()
    {
        var nuit = new Nuit(["Anne", "Brieuc", "Cléo", "Dewi", "Enora", "Fañch", "Gaël"], new HasardScripte()).Neutre();

        Assert.Equal("Anne et Brieuc", nuit.Sonneurs[0].Nom);
        Assert.Equal("Gaël", nuit.Sonneurs[3].Nom);
        Assert.True(nuit.EstDuo(nuit.Sonneurs[0]));
        Assert.False(nuit.EstDuo(nuit.Sonneurs[3]));
        Assert.Null(nuit.OreilleDe(nuit.Sonneurs[3]));
    }

    [Fact]
    public void Dans_un_duo_le_Pas_et_l_Oreille_echangent_a_chaque_maree()
    {
        var (nuit, _) = Ouvrir(6);
        var duo = nuit.Sonneurs[0];
        Assert.Equal("J1", nuit.PasDe(duo).Nom);
        Assert.Equal("J2", nuit.OreilleDe(duo)!.Nom);

        Ressac(nuit);

        Assert.Equal(2, nuit.Maree);
        Assert.Equal("J2", nuit.PasDe(duo).Nom);
        Assert.Equal("J1", nuit.OreilleDe(duo)!.Nom);
    }

    [Fact]
    public void L_Oreille_ecoute_en_premier_et_gratuitement_une_fois_par_maree()
    {
        var (nuit, _) = Ouvrir(6); // 3 duos, 3 souffles chacun, tous à la cathédrale
        var guenole = nuit.HabitantDe("guenole"); // méfiance 2

        nuit.Prevoir(1, TypeAction.Ecouter, "guenole");
        Assert.Equal("une_oreille", Refus(() => nuit.Prevoir(1, TypeAction.Ecouter, "guenole")).Code);
        Assert.Equal("pas_ici", Refus(() => nuit.Prevoir(2, TypeAction.Ecouter, "gwen")).Code);
        nuit.Prevoir(1, TypeAction.Parler, "guenole");
        nuit.Prevoir(1, TypeAction.Parler, "guenole");
        Assert.Equal(2, nuit.SoufflesPrevus(1));

        nuit.Devoiler();

        Assert.Equal(0, guenole.Mefiance);
        Assert.Equal(4, Assert.Single(nuit.Carnet).Souvenir.Index); // le plus récent
        Assert.Equal(1 + 3 + 3, nuit.SoufflesGardes);
    }

    [Fact]
    public void Seule_l_Oreille_d_un_duo_ecoute()
    {
        var (nuit, _) = Ouvrir(3);

        Assert.Equal("pas_de_duo", Refus(() => nuit.Prevoir(1, TypeAction.Ecouter, "guenole")).Code);
    }

    // ------------------------------------------------------------------ Le choix secret et le dévoilement

    [Fact]
    public void Choisir_en_secret_ne_change_rien_a_la_ville_avant_le_devoilement()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.Prevoir(1, TypeAction.Marcher, "palais");

        Assert.IsType<PasChoisi>(Assert.Single(nuit.ChoisirEnSecret(1)));
        Assert.Empty(nuit.ChoisirEnSecret(1));
        Assert.Equal("deja_choisi", Refus(() => nuit.Prevoir(1, TypeAction.Fouiller)).Code);
        Assert.False(nuit.TousOntChoisi);
        nuit.ChoisirEnSecret(2);
        nuit.ChoisirEnSecret(3);

        Assert.True(nuit.TousOntChoisi);
        Assert.Equal("cathedrale", nuit.SonneurDe(1).LieuId);
        Assert.Equal(3, nuit.SonneurDe(1).Souffles);
    }

    [Fact]
    public void Prevoir_verifie_le_lieu_le_souffle_et_la_mer()
    {
        var (nuit, _) = Ouvrir(3); // 3 souffles, tous à la cathédrale

        Assert.Equal("pas_ici", Refus(() => nuit.Prevoir(1, TypeAction.Parler, "mael")).Code);
        nuit.Prevoir(1, TypeAction.Marcher, "quai");
        Assert.Equal("quai", nuit.LieuPrevu(1));
        Assert.Equal("deja_la", Refus(() => nuit.Prevoir(1, TypeAction.Marcher, "quai")).Code);
        nuit.Prevoir(1, TypeAction.Convaincre, "mael");
        Assert.Equal("souffle", Refus(() => nuit.Prevoir(1, TypeAction.Parler, "mael")).Code);
        nuit.LieuDe("port").Eau = Lieu.EauMax;
        Assert.Equal("englouti", Refus(() => nuit.Prevoir(2, TypeAction.Marcher, "port")).Code);

        nuit.Retirer(1, 1);

        Assert.Equal(1, nuit.SoufflesPrevus(1));
    }

    [Fact]
    public void Au_devoilement_le_premier_arrive_parle_et_l_autre_ecoute_sans_payer()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.Prevoir(1, TypeAction.Marcher, "marche");
        nuit.Prevoir(1, TypeAction.Parler, "azilis");
        nuit.Prevoir(2, TypeAction.Parler, "guenole");
        nuit.Prevoir(3, TypeAction.Parler, "guenole");

        var ev = nuit.Devoiler();

        Assert.Equal([1, 2, 3], Assert.IsType<PasDevoiles>(ev[0]).Ordre.Select(s => s.Numero));
        Assert.Equal(3, Assert.IsType<SonneurEcoute>(Assert.Single(ev, e => e is SonneurEcoute)).Sonneur.Numero);
        Assert.Equal(1, nuit.HabitantDe("guenole").Mefiance);
        Assert.Equal(0, nuit.HabitantDe("azilis").Mefiance);
        Assert.Equal(Phase.Glas, nuit.Phase);
        Assert.Equal(1 + 2 + 3, nuit.SoufflesGardes);
    }

    [Fact]
    public void Une_action_devenue_impossible_ne_coute_rien()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.Prevoir(1, TypeAction.Marcher, "quai");
        nuit.Prevoir(1, TypeAction.Parler, "mael");
        nuit.Retirer(1, 0); // sans la marche, Maël est trop loin

        var ev = nuit.Devoiler();

        var manque = Assert.IsType<PasManque>(Assert.Single(ev, e => e is PasManque));
        Assert.Contains("Maël", manque.Raison);
        Assert.Equal(9, nuit.SoufflesGardes);
    }

    [Fact]
    public void A_chaque_maree_un_autre_sonneur_ouvre_le_devoilement()
    {
        var (nuit, _) = Ouvrir(3);
        Ressac(nuit);

        Assert.Equal([2, 3, 1], nuit.OrdreDeMaree().Select(s => s.Numero));
    }

    [Fact]
    public void Fouiller_la_greve_coute_un_souffle()
    {
        var (nuit, _) = Ouvrir(1); // 6 souffles
        Assert.Equal("pas_de_carte", Refus(() => nuit.LireSigne(Signe.Cle)).Code);

        var ev = nuit.Fouiller(1);

        Assert.Equal("cathedrale", Assert.IsType<GreveFouillee>(Assert.Single(ev)).Lieu.Id);
        Assert.Equal(5, nuit.SonneurDe(1).Souffles);
        Assert.Equal(1, nuit.LecturesDeSignes);
        nuit.LireSigne(Signe.Cle);
        Assert.Equal(0, nuit.LecturesDeSignes);
        Assert.Equal("pas_de_carte", Refus(() => nuit.LireSigne(Signe.Cle)).Code);
    }

    // ------------------------------------------------------------------ Les trois paquets du ressac

    [Theory]
    [InlineData(1, PaquetRessac.Calme)]
    [InlineData(3, PaquetRessac.Calme)]
    [InlineData(4, PaquetRessac.Houle)]
    [InlineData(6, PaquetRessac.Houle)]
    [InlineData(7, PaquetRessac.Tempete)]
    public void Chaque_maree_pioche_dans_son_paquet(int maree, PaquetRessac paquet) => Assert.Equal(paquet, Nuit.PaquetPour(maree));

    [Fact]
    public void Trente_cartes_de_ressac_dix_par_paquet()
    {
        var cartes = Nuit1.Ressacs();

        Assert.Equal(30, cartes.Count);
        Assert.All(Enum.GetValues<PaquetRessac>(), p => Assert.Equal(10, cartes.Count(c => c.Paquet == p)));
        Assert.All(cartes.Where(c => c.Type == TypeRessac.Accalmie), c => Assert.Equal(PaquetRessac.Tempete, c.Paquet));
    }

    [Fact]
    public void L_accalmie_tient_la_maree_mais_la_mer_prend_quand_meme_les_souvenirs()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(Nuit1.Ressacs().First(c => c.Type == TypeRessac.Accalmie));

        var ev = nuit.LaisserMonterLaMaree();

        Assert.IsType<MareeTient>(ev[0]);
        Assert.Equal(1, nuit.Maree);
        Assert.Equal(2, ev.OfType<SouvenirOublie>().Count()); // tirée en Calme : le Port et la Grande Écluse
    }

    [Fact]
    public void La_grande_maree_mouille_les_lieux_deja_mouilles_et_s_arrete_a_7()
    {
        var (nuit, _) = Ouvrir(3);
        while (nuit.Maree < 6) Ressac(nuit);
        var eauPort = nuit.LieuDe("port").Eau;
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(Nuit1.Ressacs().First(c => c.Type == TypeRessac.GrandeMaree));

        nuit.LaisserMonterLaMaree();

        Assert.Equal(Nuit.MareeDuDernierGlas, nuit.Maree);
        Assert.False(nuit.Finie);
        Assert.True(nuit.LieuDe("port").Eau > eauPort || nuit.LieuDe("port").Englouti);
    }

    [Fact]
    public void Les_roles_et_l_ordre_tournent_a_chaque_maree_meme_quand_la_maree_tient()
    {
        var (nuit, _) = Ouvrir(6);
        var duo = nuit.Sonneurs[0];
        var pas = nuit.PasDe(duo).Nom;
        var ouvreur = nuit.OrdreDeMaree()[0].Numero;
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(Nuit1.Ressacs().First(c => c.Type == TypeRessac.Accalmie));

        nuit.LaisserMonterLaMaree();

        Assert.Equal(1, nuit.Maree);
        Assert.NotEqual(pas, nuit.PasDe(duo).Nom);
        Assert.NotEqual(ouvreur, nuit.OrdreDeMaree()[0].Numero);
    }

    [Fact]
    public void Le_reflux_de_tempete_fait_reculer_la_maree_et_noie_le_lieu_le_plus_bas()
    {
        var (nuit, _) = Ouvrir(3);
        Ressac(nuit);
        Ressac(nuit);
        Assert.Equal(3, nuit.Maree);
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(Nuit1.Ressacs().First(c => c.Type == TypeRessac.RefluxDeTempete));

        var ev = nuit.LaisserMonterLaMaree();

        Assert.Equal(2, Assert.IsType<MareeBaisse>(ev[0]).Maree);
        Assert.Equal("port", Assert.IsType<EauMonte>(ev[1]).Lieu.Id);
        Assert.Equal(2, nuit.LieuDe("port").Eau);
    }

    // ------------------------------------------------------------------ La Bascule

    [Fact]
    public void Bascule_un_habitant_a_menti_et_le_vrai_ordre_vaut_des_le_debut()
    {
        var (nuit, _) = Ouvrir(3); // le hasard à zéro tire le menteur : Gwen, qui a échangé sa place avec Maël
        Assert.Equal(TypeBascule.Menteur, nuit.Bascule.Type);
        Assert.Equal([Note.Re, Note.Sol, Note.La, Note.Do, Note.Re], nuit.Fragment.Notes);
        Assert.Null(nuit.HabitantDe("gwen").Souvenirs[2].Dementi);
        var ev = new List<Evenement>();

        while (!nuit.BasculeFaite) ev.AddRange(Ressac(nuit));

        Assert.Equal(1 + Nuit.RessacDeLaBascule, nuit.Maree); // au troisième Ressac
        Assert.Contains(ev, e => e is BasculeRevelee);
        Assert.Equal([Note.Re, Note.Sol, Note.La, Note.Do, Note.Re], nuit.Fragment.Notes);
        Assert.NotNull(nuit.HabitantDe("gwen").Souvenirs[2].Dementi);
    }

    [Fact]
    public void Bascule_Ahes_est_passee_et_deux_ancres_lachent()
    {
        var (nuit, _) = Ouvrir(3, h => h.File.Enqueue((int)TypeBascule.AhesPassee));
        Assert.Equal(TypeBascule.AhesPassee, nuit.Bascule.Type);
        nuit.Ancrer(1, "guenole");
        nuit.Ancrer(2, "guenole");
        var guenole = nuit.HabitantDe("guenole");

        while (!nuit.BasculeFaite) Ressac(nuit);

        Assert.DoesNotContain(nuit.Habitants.SelectMany(h => h.Souvenirs), s => s.Etat == EtatSouvenir.Ancre);
        Assert.Equal(EtatSouvenir.Present, guenole.Souvenirs[0].Etat); // la perle est perdue : la mer pourra le prendre
        Assert.Equal(EtatSouvenir.Present, guenole.Souvenirs[1].Etat);
        Assert.Equal(Habitant.MefianceMax, guenole.Mefiance);
    }

    [Fact]
    public void Bascule_la_mer_se_retire_de_deux_crans()
    {
        var (nuit, _) = Ouvrir(3, h => h.File.Enqueue((int)TypeBascule.BasseMer));
        var ev = new List<Evenement>();

        while (!nuit.BasculeFaite) ev.AddRange(Ressac(nuit));

        Assert.Equal(2, nuit.Maree); // marée 4 au troisième Ressac, moins deux
        Assert.Contains(ev, e => e is MareeBaisse { Maree: 2 });
        Assert.Contains(ev, e => e is EauBaisse);
    }

    // ------------------------------------------------------------------ Le Dernier Glas

    private static Nuit AuGlasDeLaMaree7()
    {
        var (nuit, _) = Ouvrir(3);
        while (nuit.Maree < Nuit.MareeDuDernierGlas) Ressac(nuit);
        nuit.SonnerLeGlas();
        return nuit;
    }

    [Fact]
    public void Le_dernier_glas_ne_se_tente_qu_a_partir_de_la_maree_7()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.SonnerLeGlas();

        Assert.False(nuit.DernierGlasPossible);
        Assert.Equal("trop_tot", Refus(() => nuit.TenterLeDernierGlas(nuit.Fragment.Notes)).Code);
    }

    [Fact]
    public void Le_dernier_glas_juste_gagne_la_nuit_meme_sans_toutes_les_notes()
    {
        var nuit = AuGlasDeLaMaree7();
        Assert.True(nuit.DernierGlasPossible);
        Assert.False(nuit.FragmentConnu);
        Assert.Equal("cinq_notes", Refus(() => nuit.TenterLeDernierGlas([Note.Re, Note.Sol])).Code);

        var ev = nuit.TenterLeDernierGlas(nuit.Fragment.Notes);

        Assert.True(Assert.IsType<DernierGlasTente>(ev[0]).Juste);
        Assert.Equal(Phase.Gagnee, nuit.Phase);
    }

    [Fact]
    public void Le_dernier_glas_faux_donne_la_ville_a_la_mer()
    {
        var nuit = AuGlasDeLaMaree7(); // Gwen a menti : l'ancien ordre est faux

        var ev = nuit.TenterLeDernierGlas([Note.Re, Note.Do, Note.La, Note.Sol, Note.Re]);

        Assert.False(Assert.IsType<DernierGlasTente>(ev[0]).Juste);
        Assert.Contains(ev, e => e is MareeMonte { Cause: CauseMaree.DernierGlas });
        Assert.Equal(Phase.Perdue, nuit.Phase);
    }

    // ------------------------------------------------------------------ Les vœux secrets

    [Fact]
    public void Un_voeu_accompli_s_annonce_une_seule_fois()
    {
        var (nuit, _) = Ouvrir(3);
        var j1 = nuit.Joueurs[0];
        Assert.Equal("deux_ancres", j1.Voeu.Id);

        Assert.DoesNotContain(nuit.Ancrer(1, "guenole"), e => e is VoeuAccompli);
        var ev = nuit.Ancrer(2, "guenole");

        Assert.Same(j1, Assert.IsType<VoeuAccompli>(ev[^1]).Joueur);
        Assert.True(j1.Accompli);
        Assert.DoesNotContain(nuit.Ancrer(3, "guenole"), e => e is VoeuAccompli);
    }

    // ------------------------------------------------------------------ Les signes sous l'encre

    [Fact]
    public void Un_signe_souffle_un_secret_different_a_chaque_lecture_sans_rien_dire_a_la_table()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.LecturesDeSignes = 2;
        var journal = nuit.Journal.Count;

        var premier = Assert.IsType<SecretRevele>(Assert.Single(nuit.LireSigne(Signe.Cloche)));
        var second = Assert.IsType<SecretRevele>(Assert.Single(nuit.LireSigne(Signe.Cloche)));

        Assert.Equal(nuit.Bascule.Indice, premier.Texte);
        Assert.NotEqual(premier.Texte, second.Texte);
        Assert.Equal(journal, nuit.Journal.Count);
        Assert.IsType<SecretPartage>(Assert.Single(nuit.DireALaTable(second.Texte)));
        Assert.Equal(journal + 1, nuit.Journal.Count);
    }

    [Fact]
    public void Un_signe_finit_par_se_taire_mais_ne_se_repete_jamais()
    {
        var (nuit, _) = Ouvrir(3);
        nuit.LecturesDeSignes = 60;

        var textes = Enumerable.Range(0, 60).Select(_ => ((SecretRevele)nuit.LireSigne(Signe.Ancre)[0]).Texte).ToList();

        var parles = textes.Where(t => !t.StartsWith("La mer se tait")).ToList();
        Assert.Equal(parles.Count, parles.Distinct().Count());
        Assert.StartsWith("La mer se tait", textes[^1]);
    }

    [Fact]
    public void On_ne_lit_pas_un_signe_avant_la_nuit()
    {
        Assert.Equal("phase", Refus(() => new Nuit(["A"], new HasardScripte()).LireSigne(Signe.Cle)).Code);
    }
}
