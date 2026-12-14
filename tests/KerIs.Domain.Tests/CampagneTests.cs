using KerIs.Domain;

namespace KerIs.Domain.Tests;

public class CampagneTests
{
    public static TheoryData<int> LesDouzeNuits() => [.. Enumerable.Range(1, Campagne.NombreDeNuits)];

    [Theory]
    [MemberData(nameof(LesDouzeNuits))]
    public void Chaque_nuit_a_un_fragment_complet_et_des_rangs_uniques(int numero)
    {
        var contenu = Campagne.Nuit(numero);
        var habitants = contenu.Habitants();
        var rangs = habitants.SelectMany(h => h.Souvenirs).Where(s => s.Rang is not null).Select(s => s.Rang!.Value).Order().ToList();
        var attendu = numero == Campagne.Finale ? 7 : 5;

        Assert.Equal(Enumerable.Range(1, attendu), rangs);
        Assert.Contains(contenu.Lieux(), l => l.Id == contenu.LieuDeDepart);
        Assert.All(habitants, h => Assert.Contains(contenu.Lieux(), l => l.Id == h.LieuId));
        Assert.All(contenu.RangsDAccord, r => Assert.InRange(r, 1, attendu - 1));
        Assert.Equal(numero >= Campagne.NuitDesAccords, contenu.RangsDAccord.Count > 0);
    }

    [Theory]
    [MemberData(nameof(LesDouzeNuits))]
    public void Aucun_texte_ne_nomme_l_ancienne_ville_ni_l_ancien_nom_d_Ahes(int numero)
    {
        var contenu = Campagne.Nuit(numero);
        var textes = new List<string> { contenu.Titre, contenu.Ouverture };
        textes.AddRange(contenu.Rumeurs);
        textes.AddRange(contenu.Voeux.Select(v => v.Texte));
        textes.AddRange(contenu.Habitants().SelectMany(h => h.Souvenirs).Select(s => s.Texte));
        textes.AddRange(Campagne.Coffrets.Select(c => c.Texte + c.Regle));

        Assert.All(textes, t =>
        {
            // Les anciens noms, écrits en morceaux pour qu'ils n'apparaissent nulle part en entier, même ici.
            Assert.DoesNotContain("Da" + "hut", t);
            Assert.DoesNotMatch(@"\b" + "Y" + "s" + @"\b", t);
        });
    }

    [Fact]
    public void L_etat_de_la_campagne_se_garde_et_se_relit()
    {
        var etat = EtatCampagne.Vierge.Gagner(1).Gagner(3).Noyer("port");
        var relu = EtatCampagne.Lire(etat.Ecrire());

        Assert.Equal([1, 3], relu.Gagnees.Order());
        Assert.Equal(["port"], relu.Noyes);
        Assert.Empty(EtatCampagne.Lire("n'importe quoi|").Gagnees);
    }

    [Fact]
    public void Un_faubourg_noye_commence_la_nuit_sous_l_eau()
    {
        var contenu = Campagne.Nuit(4);
        var nuit = new Nuit(["Anne", "Bea"], new HasardScripte(), 4, contenu, EtatCampagne.Vierge.Noyer(contenu.Faubourg));

        Assert.True(nuit.Lieux.Single(l => l.Id == contenu.Faubourg).Eau >= 2);
    }

    [Fact]
    public void La_finale_rend_une_note_toutes_les_deux_nuits_gagnees_et_en_laisse_trois()
    {
        var tout = Enumerable.Range(1, 11).Aggregate(EtatCampagne.Vierge, (e, n) => e.Gagner(n));
        var quatre = new Nuit(["Anne"], new HasardScripte(), 12, Campagne.Nuit(12), EtatCampagne.Vierge.Gagner(1).Gagner(2).Gagner(3).Gagner(4));
        var toutes = new Nuit(["Anne"], new HasardScripte(), 12, Campagne.Nuit(12), tout);

        Assert.Equal(2, quatre.NotesHeritees);
        Assert.Equal(4, toutes.NotesHeritees);
    }
}

public class CodesDesSignesTests
{
    [Fact]
    public void Chaque_signe_a_un_code_que_l_appareil_photo_relit()
    {
        Assert.All(Signes.Tous, s => Assert.Equal(s, Signes.DepuisCode(Signes.Code(s))));
        Assert.Equal(Signe.Chene, Signes.DepuisCode("  keris:signe:chene "));
        Assert.Null(Signes.DepuisCode("https://exemple.fr"));
        Assert.Null(Signes.DepuisCode("KERIS:SIGNE:BALEINE"));
    }
}
