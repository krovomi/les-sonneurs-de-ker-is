namespace KerIs.Domain.Tests;

/// <summary>Les trois idées adoptées le 13/12 au soir : le dernier mot au ressac, un don par Sonneur, une première nuit épurée.</summary>
public class NouveautesTests
{
    private const int Ecume = 3, Vague = 5;

    private static CarteRessac MerDHuile => new(TypeRessac.Calme, "Mer d'huile", "Rien de plus.", PaquetRessac.Calme);

    /// <summary>Une nuit sans dons actifs, arrêtée au Pas de la marée 1. Le dernier mot reste en jeu si on le demande.</summary>
    private static (Nuit Nuit, HasardScripte Hasard) Ouvrir(int joueurs = 3, int nuitDeLaCampagne = Nuit.NuitDesSurprises, bool dernierMot = false,
        Action<HasardScripte>? avant = null)
    {
        var hasard = new HasardScripte();
        avant?.Invoke(hasard);
        var nuit = new Nuit(Enumerable.Range(1, joueurs).Select(i => $"J{i}").ToList(), hasard, nuitDeLaCampagne).Neutre();
        nuit.DernierMotEnJeu = dernierMot;
        nuit.Commencer();
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garder: false);
        return (nuit, hasard);
    }

    private static List<Evenement> Ressac(Nuit nuit)
    {
        if (nuit.Phase == Phase.Pas) nuit.SonnerLeGlas();
        var ev = nuit.LaisserMonterLaMaree().ToList();
        if (nuit.Phase == Phase.DernierMot) ev.AddRange(nuit.RepondreAuDernierMot(sauver: false));
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garder: false);
        return ev;
    }

    // ------------------------------------------------------------------ Le dernier mot

    [Fact]
    public void Au_ressac_un_habitant_menace_dit_son_dernier_mot_et_la_table_attend()
    {
        var (nuit, _) = Ouvrir(dernierMot: true);
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(MerDHuile);

        var ev = nuit.LaisserMonterLaMaree();

        var mot = Assert.Single(ev.OfType<DernierMot>());
        Assert.Equal(Phase.DernierMot, nuit.Phase);
        Assert.Contains(mot.Habitant.Id, new[] { "gwen", "morgane" }); // en Calme, seuls les pieds dans l'eau oublient
        Assert.Same(mot.Habitant.ProchainOubli, mot.Souvenir);
        Assert.StartsWith(mot.Extrait.TrimEnd('…'), mot.Souvenir.Texte);
        Assert.Empty(ev.OfType<SouvenirOublie>());
        Assert.Equal("phase", Assert.Throws<KerIsException>(() => nuit.JouerNote(Note.Re)).Code);
    }

    [Fact]
    public void Une_perle_sauve_le_dernier_mot_et_la_mer_prend_le_suivant()
    {
        var (nuit, _) = Ouvrir(dernierMot: true);
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(MerDHuile);
        var mot = nuit.LaisserMonterLaMaree().OfType<DernierMot>().Single();
        var suivant = mot.Habitant.Souvenirs[mot.Souvenir.Index + 1];

        var ev = nuit.RepondreAuDernierMot(sauver: true);

        Assert.Contains(ev, e => e is SouvenirSauve s && s.Souvenir == mot.Souvenir);
        Assert.Equal(EtatSouvenir.Ancre, mot.Souvenir.Etat);
        Assert.Equal(EtatSouvenir.Oublie, suivant.Etat);
        Assert.Equal(Nuit.PerlesAuDepart - 1, nuit.Perles);
        Assert.Equal(Phase.Murmures, nuit.Phase);
        Assert.Null(nuit.DernierMotEnCours);
    }

    [Fact]
    public void Laisse_partir_le_dernier_mot_est_oublie_et_la_perle_reste()
    {
        var (nuit, _) = Ouvrir(dernierMot: true);
        nuit.SonnerLeGlas();
        nuit.PoserSurLeRessac(MerDHuile);
        var mot = nuit.LaisserMonterLaMaree().OfType<DernierMot>().Single();

        var ev = nuit.RepondreAuDernierMot(sauver: false);

        Assert.Contains(ev, e => e is DernierMotPerdu);
        Assert.Contains(ev, e => e is SouvenirOublie o && o.Souvenir == mot.Souvenir);
        Assert.Equal(Nuit.PerlesAuDepart, nuit.Perles);
        Assert.Equal(2, nuit.Maree);
    }

    // ------------------------------------------------------------------ Les dons

    [Fact]
    public void Chaque_sonneur_a_un_don_different()
    {
        var nuit = new Nuit(["A", "B", "C", "D", "E"], new HasardGraine(3));

        Assert.Equal(5, nuit.Sonneurs.Select(s => s.Don).Distinct().Count());
    }

    [Fact]
    public void Le_veilleur_voit_la_prochaine_carte_de_ressac_et_les_autres_rien()
    {
        var (nuit, _) = Ouvrir();
        nuit.SonneurDe(1).Don = Don.Veilleur;
        nuit.SonneurDe(2).Don = Don.Passeur;
        nuit.PoserSurLeRessac(MerDHuile);

        Assert.Equal("Mer d'huile", nuit.VisionDuVeilleur(nuit.SonneurDe(1))!.Titre);
        Assert.Null(nuit.VisionDuVeilleur(nuit.SonneurDe(2)));
    }

    [Fact]
    public void La_brodeuse_ancre_une_fois_par_nuit_sans_perle()
    {
        var (nuit, _) = Ouvrir(joueurs: 1);
        nuit.SonneurDe(1).Don = Don.Brodeuse;
        nuit.Marcher(1, "port");

        var ev = nuit.Ancrer(1, "gwen", 0);
        nuit.Ancrer(1, "gwen", 1);

        Assert.True(Assert.IsType<SouvenirAncre>(ev[0]).ParLeFil);
        Assert.Equal(Nuit.PerlesAuDepart - 1, nuit.Perles);
        Assert.False(nuit.FilDisponible(1));
    }

    [Fact]
    public void Le_passeur_marche_une_fois_gratuitement_par_maree()
    {
        var (nuit, _) = Ouvrir();
        nuit.SonneurDe(1).Don = Don.Passeur;
        var souffles = nuit.SonneurDe(1).Souffles;

        Assert.Equal(0, nuit.CoutDe(1, TypeAction.Marcher));
        nuit.Prevoir(1, TypeAction.Marcher, "marche");
        Assert.Equal(1, nuit.CoutDe(1, TypeAction.Marcher));
        nuit.Prevoir(1, TypeAction.Marcher, "tanneurs");
        Assert.Equal(1, nuit.SoufflesPrevus(1));

        nuit.Devoiler();

        Assert.Equal("tanneurs", nuit.SonneurDe(1).LieuId);
        Assert.Equal(nuit.Sonneurs.Count * souffles - 1, nuit.SoufflesGardes); // deux marches, une seule payée
    }

    [Fact]
    public void La_chanteuse_rattrape_une_seule_fausse_note_par_nuit()
    {
        var (nuit, _) = Ouvrir();
        nuit.SonneurDe(2).Don = Don.Chanteuse;
        nuit.SonnerLeGlas();

        var ev = nuit.JouerNote(Note.Mi);
        Assert.Contains(ev, e => e is FausseNoteRetenue r && r.Chanteuse.Numero == 2);
        Assert.Equal(1, nuit.Maree);

        nuit.JouerNote(Note.Mi);
        Assert.Equal(2, nuit.Maree);
    }

    [Fact]
    public void Le_pecheur_change_sa_premiere_vague_de_la_maree_en_ecume()
    {
        var (nuit, hasard) = Ouvrir(joueurs: 1);
        nuit.SonneurDe(1).Don = Don.Pecheur;
        nuit.Marcher(1, "port");
        foreach (var f in new[] { Vague, Ecume, Vague, Ecume }) hasard.File.Enqueue(f);

        var ev = nuit.Convaincre(1, "gwen");
        Assert.Contains(ev, e => e is VagueApaisee);
        Assert.Equal(1, nuit.LieuDe("port").Eau);
        Assert.Equal(1, nuit.Maree);

        nuit.Convaincre(1, "gwen");
        Assert.Equal(2, nuit.LieuDe("port").Eau);
        Assert.Equal(2, nuit.Maree);
    }

    // ------------------------------------------------------------------ Les premières nuits

    [Fact]
    public void La_premiere_nuit_n_a_ni_voeux_ni_bascule_ni_dernier_glas()
    {
        var (nuit, _) = Ouvrir(nuitDeLaCampagne: 1, avant: h => h.File.Enqueue((int)TypeBascule.Menteur));
        Assert.NotEqual(TypeBascule.Menteur, nuit.Bascule.Type); // personne ne ment si la Bascule ne vient pas le démentir
        Assert.False(nuit.AvecVoeux);

        var evenements = new List<Evenement>();
        for (var k = 0; k < 20 && !nuit.Finie && nuit.Maree < Nuit.MareeDuDernierGlas; k++) evenements.AddRange(Ressac(nuit));

        Assert.False(nuit.BasculeFaite);
        Assert.DoesNotContain(evenements, e => e is BasculeRevelee or VoeuAccompli);
        if (nuit.Phase == Phase.Pas) nuit.SonnerLeGlas();
        if (!nuit.Finie)
        {
            Assert.False(nuit.DernierGlasPossible);
            Assert.Equal("pas_cette_nuit", Assert.Throws<KerIsException>(() => nuit.TenterLeDernierGlas([Note.Re, Note.Do, Note.La, Note.Sol, Note.Re])).Code);
        }
    }

    [Fact]
    public void Les_voeux_arrivent_a_la_deuxieme_nuit_et_la_bascule_a_la_troisieme()
    {
        var (deuxieme, _) = Ouvrir(nuitDeLaCampagne: 2);
        var (troisieme, _) = Ouvrir(nuitDeLaCampagne: 3);

        Assert.True(deuxieme.AvecVoeux);
        Assert.False(deuxieme.AvecBascule);
        Assert.False(deuxieme.AvecDernierGlas);
        Assert.True(troisieme.AvecVoeux && troisieme.AvecBascule && troisieme.AvecDernierGlas);

        for (var k = 0; k < Nuit.RessacDeLaBascule; k++) { Ressac(deuxieme); Ressac(troisieme); }
        Assert.False(deuxieme.BasculeFaite);
        Assert.True(troisieme.BasculeFaite || troisieme.Finie);
    }
}
