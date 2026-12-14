using KerIs.Domain;

namespace KerIs.Presentation.Tests;

public class PersonnagesTests
{
    [Fact]
    public void Chaque_habitant_de_la_nuit_a_sa_fiche()
    {
        var habitants = Nuit1.Habitants();
        foreach (var h in habitants)
            Assert.NotNull(Personnages.De(h.Id));
        Assert.Equal(habitants.Count, Personnages.DeLaNuit(habitants).Count);
    }

    [Fact]
    public void Les_fiches_sont_completes_et_ne_disent_aucune_note()
    {
        string[] notes = ["Ré", "Do", "Sol", "Fa", "Mi"]; // « La » et « Si » sont aussi des mots courants
        foreach (var p in Personnages.Tous)
        {
            Assert.InRange(p.Age, 12, 100);
            Assert.False(string.IsNullOrWhiteSpace(p.Biographie));
            Assert.False(string.IsNullOrWhiteSpace(p.PourLAborder));
            var mots = $"{p.Biographie} {p.PourLAborder} {p.Accroche}".Split([' ', ',', '.', ':', ';'], StringSplitOptions.RemoveEmptyEntries);
            Assert.DoesNotContain(mots, m => notes.Contains(m));
        }
    }

    [Fact]
    public void Ahes_se_croise_mais_ne_se_rencontre_pas()
    {
        var ahes = Personnages.De("ahes");
        Assert.NotNull(ahes);
        Assert.False(ahes.Rencontre);
        Assert.DoesNotContain(Nuit1.Habitants(), h => h.Id == "ahes");
    }

    [Theory]
    [InlineData("gwen", "Portrait de Gwen")]
    [InlineData("ahes", "Portrait d'Ahès")]
    [InlineData("gradlon", "Portrait du roi Gradlon")]
    public void Le_texte_du_portrait_fait_l_elision(string id, string attendu) =>
        Assert.Equal(attendu, Personnages.De(id)!.Portrait);
}
