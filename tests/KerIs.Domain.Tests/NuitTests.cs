namespace KerIs.Domain.Tests;

/// <summary>Hasard pipé : renvoie les valeurs mises en file, puis 0. Les dés : 0-1 perle, 2 cloche, 3-4 écume, 5 vague.</summary>
internal sealed class HasardScripte : IHasard
{
    public Queue<int> File { get; } = new();
    public int Tirer(int nombre) => File.Count > 0 ? File.Dequeue() % nombre : 0;
}

public class NuitTests
{
    private const int Perle = 0, Cloche = 2, Ecume = 3, Vague = 5;

    private static (Nuit Nuit, HasardScripte Hasard) Ouvrir(int joueurs = 3, bool garderMurmures = false)
    {
        var hasard = new HasardScripte();
        var nuit = new Nuit(Enumerable.Range(1, joueurs).Select(i => $"S{i}").ToList(), hasard);
        nuit.Commencer();
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garderMurmures);
        return (nuit, hasard);
    }

    private static void Ressac(Nuit nuit)
    {
        if (nuit.Phase == Phase.Pas) nuit.SonnerLeGlas();
        nuit.LaisserMonterLaMaree();
        while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(false);
    }

    private static KerIsException Refus(Action action) => Assert.Throws<KerIsException>(action);

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 4)]
    [InlineData(3, 3)]
    [InlineData(4, 3)]
    [InlineData(5, 2)]
    public void Commencer_ouvre_la_maree_1_avec_les_souffles_selon_le_nombre_de_joueurs(int joueurs, int souffles)
    {
        var nuit = new Nuit(Enumerable.Repeat("", joueurs).ToList(), new HasardScripte());

        var ev = nuit.Commencer();

        Assert.IsType<NuitCommencee>(ev[0]);
        Assert.Equal(1, nuit.Maree);
        Assert.Equal(Phase.Murmures, nuit.Phase);
        Assert.All(nuit.Sonneurs, s => Assert.Equal(souffles, s.Souffles));
        Assert.All(nuit.Sonneurs, s => Assert.Equal(Nuit1.LieuDeDepart, s.LieuId));
        Assert.Equal($"Sonneur {joueurs}", nuit.Sonneurs[^1].Nom);
    }

    [Fact]
    public void Onze_joueurs_c_est_trop()
    {
        Assert.Equal("joueurs", Refus(() => new Nuit(Enumerable.Repeat("x", 11).ToList(), new HasardScripte())).Code);
        Assert.Equal("joueurs", Refus(() => new Nuit([], new HasardScripte())).Code);
    }

    [Fact]
    public void Le_fragment_de_la_nuit_1_est_Re_Do_La_Sol_Re_et_reste_cache()
    {
        var (nuit, _) = Ouvrir();

        Assert.Equal([Note.Re, Note.Do, Note.La, Note.Sol, Note.Re], nuit.Fragment.Notes);
        Assert.False(nuit.FragmentConnu);
        Assert.DoesNotContain(nuit.ChantsJouables, c => c.Id == "fragment");
    }

    [Fact]
    public void Les_murmures_passent_de_main_en_main_puis_les_pas_commencent()
    {
        var nuit = new Nuit(["Anne", "Brieuc", "Cléo"], new HasardScripte());
        nuit.Commencer();

        Assert.Equal("Anne", nuit.SonneurDuMurmure!.Nom);
        Assert.False(string.IsNullOrWhiteSpace(nuit.TexteDuMurmure));
        nuit.RecevoirMurmure(garder: true);
        Assert.Equal(4, nuit.SonneurDe(1).Souffles);

        var texte = nuit.TexteDuMurmure;
        nuit.RecevoirMurmure(garder: false);
        Assert.Equal([texte!], nuit.Journal);

        nuit.RecevoirMurmure(garder: false);
        Assert.Equal(Phase.Pas, nuit.Phase);
        Assert.Null(nuit.SonneurDuMurmure);
    }

    [Fact]
    public void Parler_baisse_la_mefiance_puis_livre_le_souvenir_le_plus_recent()
    {
        var (nuit, _) = Ouvrir(garderMurmures: true); // 4 souffles chacun
        var guenole = nuit.HabitantDe("guenole");

        Assert.IsType<MefianceBaisse>(Assert.Single(nuit.Parler(1, "guenole")));
        nuit.Parler(1, "guenole");
        var ev = nuit.Parler(1, "guenole");

        Assert.Equal(0, guenole.Mefiance);
        var confie = Assert.IsType<SouvenirConfie>(Assert.Single(ev));
        Assert.Equal(4, confie.Souvenir.Index);
        Assert.Equal(EtatSouvenir.Livre, confie.Souvenir.Etat);
        Assert.Single(nuit.Carnet);
        Assert.Equal(1, nuit.SonneurDe(1).Souffles);
    }

    [Fact]
    public void Parler_a_un_habitant_d_un_autre_lieu_est_refuse_sans_rien_couter()
    {
        var (nuit, _) = Ouvrir();

        Assert.Equal("pas_ici", Refus(() => nuit.Parler(1, "gwen")).Code);
        Assert.Equal(3, nuit.SonneurDe(1).Souffles);
    }

    [Fact]
    public void Marcher_coute_un_souffle_et_on_ne_marche_pas_dans_un_lieu_englouti()
    {
        var (nuit, _) = Ouvrir();
        nuit.LieuDe("quai").Eau = Lieu.EauMax;

        nuit.Marcher(1, "port");

        Assert.Equal("port", nuit.SonneurDe(1).LieuId);
        Assert.Equal(2, nuit.SonneurDe(1).Souffles);
        Assert.Equal("englouti", Refus(() => nuit.Marcher(1, "quai")).Code);
        Assert.Equal("deja_la", Refus(() => nuit.Marcher(1, "port")).Code);
    }

    [Fact]
    public void Convaincre_livre_le_souvenir_le_plus_ancien_pour_chaque_perle_ou_cloche()
    {
        var (nuit, hasard) = Ouvrir();
        nuit.Marcher(1, "quai");
        hasard.File.Enqueue(Perle);
        hasard.File.Enqueue(Cloche);

        var ev = nuit.Convaincre(1, "mael");

        Assert.Equal([FaceDe.Perle, FaceDe.Cloche], Assert.IsType<DesLances>(ev[0]).Faces);
        var mael = nuit.HabitantDe("mael");
        Assert.Equal(EtatSouvenir.Livre, mael.Souvenirs[0].Etat);
        Assert.Equal(EtatSouvenir.Livre, mael.Souvenirs[1].Etat);
        Assert.Equal(Note.Sol, nuit.NotesRetrouvees.Single().Souvenir.Note);
        Assert.Equal(1, nuit.Cloches);
        Assert.Equal(0, nuit.SonneurDe(1).Souffles);
    }

    [Fact]
    public void Les_liens_connus_ajoutent_des_des_et_la_mefiance_en_retire()
    {
        var (nuit, _) = Ouvrir();
        var morgane = nuit.HabitantDe("morgane");
        Assert.Equal(1, nuit.DesPour(morgane)); // 2 - méfiance 1

        nuit.Marcher(1, "quai");
        nuit.Parler(1, "mael"); // méfiance 0 : livre le plus récent (4)
        nuit.Parler(1, "mael"); // puis 3
        nuit.Marcher(2, "quai");
        nuit.Parler(2, "mael"); // puis 2, qui parle de Morgane

        Assert.Equal(1, nuit.LiensConnus(morgane));
        Assert.Equal(2, nuit.DesPour(morgane));
    }

    [Fact]
    public void Une_vague_sur_un_lieu_deja_mouille_fait_monter_l_eau_et_la_maree()
    {
        var (nuit, hasard) = Ouvrir();
        nuit.Marcher(1, "port"); // eau 1 au départ
        hasard.File.Enqueue(Vague); // Gwen : méfiance 1, un seul dé

        var ev = nuit.Convaincre(1, "gwen");

        Assert.Equal(2, nuit.LieuDe("port").Eau);
        Assert.Equal(2, nuit.Maree);
        Assert.Contains(ev, e => e is MareeMonte { Cause: CauseMaree.Vague });
    }

    [Fact]
    public void Un_lieu_englouti_fait_fuir_habitants_et_sonneurs_vers_le_lieu_le_plus_proche_au_dessus()
    {
        var (nuit, hasard) = Ouvrir(joueurs: 1); // 5 souffles
        nuit.LieuDe("port").Eau = 2;
        nuit.Marcher(1, "port");
        hasard.File.Enqueue(Vague);

        var ev = nuit.Convaincre(1, "gwen");

        Assert.True(nuit.LieuDe("port").Englouti);
        Assert.Contains(ev, e => e is LieuEnglouti);
        Assert.Equal("ecluse", nuit.HabitantDe("gwen").LieuId);
        Assert.Equal("ecluse", nuit.SonneurDe(1).LieuId);
    }

    [Fact]
    public void Ancrer_coute_une_perle_et_protege_le_prochain_souvenir_menace()
    {
        var (nuit, _) = Ouvrir();
        var guenole = nuit.HabitantDe("guenole");

        nuit.Ancrer(1, "guenole");
        Assert.Equal(Nuit.PerlesAuDepart - 1, nuit.Perles);
        Assert.Equal(EtatSouvenir.Ancre, guenole.Souvenirs[0].Etat);

        Ressac(nuit);

        Assert.Equal(EtatSouvenir.Ancre, guenole.Souvenirs[0].Etat);
        Assert.Equal(EtatSouvenir.Oublie, guenole.Souvenirs[1].Etat);
        Assert.Equal(EtatSouvenir.Oublie, nuit.HabitantDe("gwen").Souvenirs[0].Etat);
        Assert.Equal(2, nuit.Maree);
    }

    [Fact]
    public void Le_ressac_ouvre_une_nouvelle_maree_avec_des_souffles_neufs()
    {
        var (nuit, _) = Ouvrir();
        nuit.Marcher(1, "palais");
        var carte = nuit.ProchainRessac;

        nuit.SonnerLeGlas();
        var ev = nuit.LaisserMonterLaMaree();

        Assert.Equal(carte, Assert.IsType<MareeMonte>(ev[0]).Carte);
        Assert.Equal(7, ev.OfType<SouvenirOublie>().Count());
        Assert.Equal(Phase.Murmures, nuit.Phase);
        Assert.All(nuit.Sonneurs, s => Assert.Equal(3, s.Souffles));
    }

    [Fact]
    public void A_maree_8_la_nuit_est_perdue_et_plus_rien_ne_se_joue()
    {
        var (nuit, _) = Ouvrir();
        while (!nuit.Finie) Ressac(nuit);

        Assert.Equal(Phase.Perdue, nuit.Phase);
        Assert.Equal(Nuit.MareeFatale, nuit.Maree);
        Assert.Equal("phase", Refus(() => nuit.SonnerLeGlas()).Code);
    }

    [Fact]
    public void Une_fausse_note_fait_monter_la_maree_et_efface_la_suite()
    {
        var (nuit, _) = Ouvrir();
        nuit.SonnerLeGlas();
        Assert.Equal(9, nuit.SoufflesGardes);

        var ev = nuit.JouerNote(Note.Mi);

        Assert.Contains(ev, e => e is FausseNote);
        Assert.Equal(2, nuit.Maree);
        Assert.Empty(nuit.Suite);
        Assert.Equal(8, nuit.SoufflesGardes);
    }

    [Fact]
    public void La_note_de_naissance_est_offerte_une_fois_par_glas_et_le_reflux_baisse_la_maree_une_seule_fois()
    {
        var (nuit, _) = Ouvrir(joueurs: 1); // note de naissance : Ré
        Ressac(nuit);
        Assert.Equal(2, nuit.Maree);
        nuit.SonnerLeGlas();

        Assert.StartsWith("offerte", Assert.IsType<NoteJouee>(nuit.JouerNote(Note.Re)[0]).Paiement);
        Assert.Equal(5, nuit.SoufflesGardes);
        nuit.JouerNote(Note.Fa);
        var ev = nuit.JouerNote(Note.La);

        Assert.Contains(ev, e => e is ChantJoue { Chant.Id: "reflux" });
        Assert.Equal(1, nuit.Maree);
        Assert.True(nuit.RefluxChante);
        Assert.Equal(3, nuit.SoufflesGardes);

        // Le reflux est usé : un Ré ne mène plus à aucun chant connu.
        Assert.Contains(nuit.JouerNote(Note.Re), e => e is FausseNote);
    }

    [Fact]
    public void Sans_jeton_ni_souffle_garde_la_note_est_refusee()
    {
        var (nuit, _) = Ouvrir(joueurs: 1);
        nuit.Marcher(1, "palais");
        nuit.Marcher(1, "marche");
        nuit.Marcher(1, "tanneurs");
        nuit.Marcher(1, "quai");
        nuit.Marcher(1, "palais");
        nuit.SonnerLeGlas();

        Assert.Equal("plus_de_souffle", Refus(() => nuit.JouerNote(Note.Mi)).Code);
        Assert.Equal(1, nuit.Maree);
    }

    [Fact]
    public void L_appel_efface_la_mefiance_des_habitants_la_ou_sont_les_sonneurs()
    {
        var (nuit, _) = Ouvrir(joueurs: 1);
        nuit.SonnerLeGlas();

        nuit.JouerNote(Note.Sol);
        nuit.JouerNote(Note.Sol);
        var ev = nuit.JouerNote(Note.Re);

        Assert.Contains(ev, e => e is ChantJoue { Chant.Id: "appel" });
        Assert.Equal(0, nuit.HabitantDe("guenole").Mefiance);
        Assert.Equal(2, nuit.HabitantDe("gradlon").Mefiance);
    }

    [Fact]
    public void L_eveil_rend_d_abord_un_souvenir_qui_portait_une_note()
    {
        var (nuit, _) = Ouvrir(joueurs: 1);
        Ressac(nuit);
        Ressac(nuit); // le Sol de Maël (2e souvenir) est perdu
        var sol = nuit.HabitantDe("mael").Souvenirs[1];
        Assert.Equal(EtatSouvenir.Oublie, sol.Etat);
        nuit.SonnerLeGlas();

        foreach (var n in new[] { Note.La, Note.Si, Note.Do }) nuit.JouerNote(n);
        var ev = nuit.JouerNote(Note.Re);

        Assert.Equal(sol, Assert.IsType<SouvenirRevenu>(ev.Last()).Souvenir);
        Assert.Equal(EtatSouvenir.Ancre, sol.Etat);
    }

    [Fact]
    public void Le_fragment_se_joue_quand_les_cinq_notes_sont_connues_dans_le_bon_ordre_et_gagne_la_nuit()
    {
        var (nuit, _) = Ouvrir(); // notes offertes : Ré, La, Sol ; 9 souffles gardés
        foreach (var s in nuit.Habitants.SelectMany(h => h.Souvenirs).Where(s => s.Rang is not null)) s.Etat = EtatSouvenir.Livre;
        Assert.True(nuit.FragmentConnu);
        nuit.SonnerLeGlas();

        // Mauvais ordre : Ré puis La, fausse note.
        nuit.JouerNote(Note.Re);
        Assert.Contains(nuit.JouerNote(Note.La), e => e is FausseNote);
        Assert.Equal(2, nuit.Maree);

        IReadOnlyList<Evenement> ev = [];
        foreach (var n in new[] { Note.Re, Note.Do, Note.La }) ev = nuit.JouerNote(n);
        Assert.Equal(Phase.Glas, nuit.Phase);
        nuit.JouerNote(Note.Sol);
        ev = nuit.JouerNote(Note.Re);

        Assert.Contains(ev, e => e is NuitGagnee);
        Assert.Equal(Phase.Gagnee, nuit.Phase);
    }

    [Fact]
    public void Confier_la_cinquieme_note_annonce_que_les_notes_sont_reunies()
    {
        var (nuit, _) = Ouvrir();
        var notes = nuit.Habitants.SelectMany(h => h.Souvenirs).Where(s => s.Rang is not null).ToList();
        foreach (var s in notes.Where(s => s.Note != Note.Re || s.Rang == 5)) s.Etat = EtatSouvenir.Livre; // reste le Ré de Guénolé (4e souvenir)
        var guenole = nuit.HabitantDe("guenole");
        guenole.Mefiance = 0;
        guenole.Souvenirs[4].Etat = EtatSouvenir.Livre;

        var ev = nuit.Parler(1, "guenole");

        Assert.IsType<NotesReunies>(ev[^1]);
        Assert.True(nuit.FragmentConnu);
        Assert.Contains(nuit.ChantsJouables, c => c.Id == "fragment");
    }

    [Fact]
    public void La_meme_graine_donne_la_meme_nuit()
    {
        var a = new Nuit(["A", "B"], new HasardGraine(42));
        var b = new Nuit(["A", "B"], new HasardGraine(42));
        a.Commencer();
        b.Commencer();

        Assert.Equal(a.TexteDuMurmure, b.TexteDuMurmure);
        Assert.Equal(a.ProchainRessac, b.ProchainRessac);
    }
}

public class GrammaireTests
{
    [Theory]
    [InlineData("Le Port", "au Port", "du Port", "le Port")]
    [InlineData("Les Tanneurs", "aux Tanneurs", "des Tanneurs", "les Tanneurs")]
    [InlineData("La Grande Écluse", "à la Grande Écluse", "de la Grande Écluse", "la Grande Écluse")]
    [InlineData("L'Île", "à l'Île", "de l'Île", "l'Île")]
    [InlineData("Kêr-Is", "à Kêr-Is", "de Kêr-Is", "Kêr-Is")]
    public void Les_lieux_se_contractent_dans_une_phrase(string lieu, string a, string de, string dans)
    {
        Assert.Equal(a, KerIs.Domain.Grammaire.A(lieu));
        Assert.Equal(de, KerIs.Domain.Grammaire.De(lieu));
        Assert.Equal(dans, KerIs.Domain.Grammaire.Dans(lieu));
    }
}
