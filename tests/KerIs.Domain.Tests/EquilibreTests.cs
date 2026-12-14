using Xunit.Abstractions;

namespace KerIs.Domain.Tests;

/// <summary>
/// Équilibre de la nuit 1, de 1 à 10 joueurs, avec le vrai tour : chaque Sonneur choisit ses pas en secret, puis la tablette les dévoile.
/// Le joueur automatique sait où sont les notes et dans quel ordre les jouer, ce que de vrais joueurs doivent découvrir :
/// il gagne donc plus souvent qu'eux. Visée : environ 3 nuits sur 4 pour lui, quel que soit le nombre de joueurs,
/// ce qui laisse à une vraie table un peu plus d'une chance sur deux. Gagnable, jamais donnée.
/// </summary>
public class EquilibreTests(ITestOutputHelper sortie)
{
    private const int Nuits = 400;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void La_nuit_1_se_gagne_souvent_mais_pas_toujours(int joueurs) => Assert.InRange(Mesurer(joueurs, Nuit.NuitDesSurprises), 60, 82);

    /// <summary>La deuxième nuit : les vœux arrivent, pas encore la Bascule ni le Dernier Glas. Un peu plus serrée que la troisième.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(8)]
    public void La_deuxieme_nuit_reste_jouable(int joueurs) => Assert.InRange(Mesurer(joueurs, 2), 55, 82);

    /// <summary>
    /// La nuit de découverte (première nuit de campagne) : sans vœux, sans Bascule ni Dernier Glas, et la marée part toujours de 1.
    /// Elle doit rester gagnable par une table qui apprend, sans être donnée : le joueur automatique, qui sait tout, y gagne un peu plus.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(8)]
    public void La_nuit_de_decouverte_se_gagne_aussi(int joueurs) => Assert.InRange(Mesurer(joueurs, 1), 60, 90);

    /// <summary>La courbe est à peu près plate : jouer à 1 ou à 10 ne change pas la difficulté de plus de 15 points.</summary>
    [Fact]
    public void La_difficulte_ne_depend_presque_pas_du_nombre_de_joueurs()
    {
        var taux = Enumerable.Range(1, Nuit.JoueursMax).Select(j => Mesurer(j, Nuit.NuitDesSurprises, bavard: false)).ToList();
        sortie.WriteLine($"De 1 à {Nuit.JoueursMax} joueurs : {string.Join(" · ", taux.Select(t => $"{t:0}%"))}");
        Assert.InRange(taux.Max() - taux.Min(), 0, 15);
    }

    private double Mesurer(int joueurs, int nuitDeLaCampagne, bool bavard = true)
    {
        var gagnees = 0;
        var parDernierGlas = 0;
        var marees = new List<int>(); var sansBascule = 0;
        for (var graine = 0; graine < Nuits; graine++)
        {
            var nuit = new Nuit(Enumerable.Range(1, joueurs).Select(i => $"J{i}").ToList(), new HasardGraine(graine), nuitDeLaCampagne);
            nuit.Commencer();
            if (Jouer(nuit, new Random(graine))) parDernierGlas++;
            if (nuit.Phase == Phase.Gagnee) { gagnees++; marees.Add(nuit.Maree); if (!nuit.BasculeFaite) sansBascule++; }
        }
        var taux = 100.0 * gagnees / Nuits;
        if (bavard)
            sortie.WriteLine($"Nuit de campagne {nuitDeLaCampagne}, {joueurs} joueur(s), {Nuit.SonneursPour(joueurs)} Sonneur(s) : {taux:0}% de nuits gagnées, " +
                             $"marée moyenne à la victoire {(marees.Count > 0 ? marees.Average() : 0):0.0}, Dernier Glas tenté {parDernierGlas} fois, victoires avant la Bascule {sansBascule}");
        return taux;
    }

    /// <summary>Joue la nuit jusqu'au bout. Renvoie vrai si la table a tenté le Dernier Glas.</summary>
    private static bool Jouer(Nuit nuit, Random devin)
    {
        var dernierGlas = false;
        while (!nuit.Finie)
        {
            while (nuit.Phase == Phase.Murmures) nuit.RecevoirMurmure(garder: true);
            if (nuit.Phase == Phase.Pas)
            {
                var prises = new HashSet<string>();
                foreach (var s in nuit.OrdreDeMaree())
                {
                    Planifier(nuit, s, prises);
                    nuit.ChoisirEnSecret(s.Numero);
                }
                nuit.Devoiler();
                if (nuit.Finie) break;
            }
            dernierGlas |= Chanter(nuit, devin);
            if (!nuit.Finie) nuit.LaisserMonterLaMaree();
            // Le dernier mot : la table pose une perle si le souvenir garde une note, et le laisse partir sinon.
            if (nuit.Phase == Phase.DernierMot) nuit.RepondreAuDernierMot(sauver: nuit.DernierMotEnCours!.Souvenir.Rang is not null);
        }
        return dernierGlas;
    }

    /// <summary>
    /// Le choix secret, sans voir l'avenir : chaque Sonneur vise la note la plus menacée que personne d'autre ne vise,
    /// l'Oreille d'un duo l'écoute si elle est là, puis le Pas prévoit le chemin le moins cher pour se la faire confier.
    /// S'il lui reste du souffle après sa note, il en vise une autre, comme le ferait une vraie table.
    /// </summary>
    private static void Planifier(Nuit nuit, Sonneur s, HashSet<string> prises)
    {
        var budget = s.Souffles;
        var premiere = true;
        while (budget > 0)
        {
            var avant = budget;
            budget = ViserUneNote(nuit, s, prises, budget, premiere);
            premiere = false;
            if (budget == avant) break;
        }
    }

    /// <summary>Prévoit les pas vers une note de plus. Renvoie le souffle qui reste ; s'il n'a pas bougé, il n'y avait rien à viser.</summary>
    private static int ViserUneNote(Nuit nuit, Sonneur s, HashSet<string> prises, int budget, bool premiere)
    {
        var ici = nuit.LieuPrevu(s.Numero);
        var cible = nuit.Habitants
            .Select(h => (h, note: h.Souvenirs.FirstOrDefault(x => x.Rang is not null && x.Disponible)))
            .Where(x => x.note is not null && !nuit.LieuDe(x.h.LieuId).Englouti && !prises.Contains(x.h.Id))
            .OrderBy(x => x.h.Souvenirs.Count(y => y.Etat == EtatSouvenir.Present && y.Index < x.note!.Index))
            .ThenBy(x => x.h.LieuId == ici ? 0 : 1)
            .FirstOrDefault();
        if (cible.h is null) return budget;
        var (h, note) = (cible.h, cible.note!);
        // Une deuxième note ne se tente que si elle est à portée : sur place, ou à une marche avec de quoi la convaincre.
        if (!premiere && h.LieuId != ici && budget < 3) return budget;
        prises.Add(h.Id);

        bool Prevoir(TypeAction type, string quoi = "", int souvenir = -1)
        {
            try { nuit.Prevoir(s.Numero, type, quoi, souvenir); return true; }
            catch (KerIsException) { return false; }
        }

        var mefiance = h.Mefiance;
        if (premiere && nuit.EstDuo(s) && h.LieuId == s.LieuId && mefiance > 0 && Prevoir(TypeAction.Ecouter, h.Id)) mefiance--;
        if (h.LieuId != ici)
        {
            var cout = nuit.CoutDe(s.Numero, TypeAction.Marcher);
            if (!Prevoir(TypeAction.Marcher, h.LieuId)) return budget;
            budget -= cout;
        }

        // Ce que l'habitant garde encore, du plus ancien au plus récent : Parler prend le plus récent, Convaincre le plus ancien.
        var restants = h.Souvenirs.Where(x => x.Disponible).ToList();
        var ancre = false;
        while (budget > 0 && restants.Contains(note))
        {
            // Convaincre demande autant de succès que la méfiance : on parle d'abord si les dés ont trop peu de chances.
            var des = nuit.DesPour(h);
            if (mefiance > 0 && (budget < 2 || des < 2 * mefiance))
            {
                if (!Prevoir(TypeAction.Parler, h.Id)) break;
                mefiance--; budget--;
            }
            else if (mefiance == 0 && restants[^1] == note)
            {
                if (!Prevoir(TypeAction.Parler, h.Id)) break;
                budget--; restants.RemoveAt(restants.Count - 1);
            }
            else if (!ancre && note.Etat == EtatSouvenir.Present && nuit.Perles > 0 && budget < 2)
            {
                if (!Prevoir(TypeAction.Ancrer, h.Id, note.Index)) break;
                budget--; ancre = true;
            }
            else if (budget >= 2)
            {
                if (!Prevoir(TypeAction.Convaincre, h.Id)) break;
                budget -= 2; restants.RemoveAt(0);
            }
            else if (mefiance == 0)
            {
                if (!Prevoir(TypeAction.Parler, h.Id)) break;
                budget--; restants.RemoveAt(restants.Count - 1);
            }
            else break;
        }
        return budget;
    }

    /// <summary>Sonne le fragment s'il est connu, sinon l'Éveil ou le Reflux ; à la marée 7, dos au mur, tente le Dernier Glas.</summary>
    private static bool Chanter(Nuit nuit, Random devin)
    {
        if (!nuit.FragmentConnu && nuit.DernierGlasPossible && nuit.RefluxChante)
        {
            var connues = nuit.Habitants.SelectMany(h => h.Souvenirs).Where(x => x.Rang is not null && x.Etat == EtatSouvenir.Livre)
                .ToDictionary(x => x.Rang!.Value, x => x.Note!.Value);
            if (connues.Count >= 4)
            {
                var notes = Enumerable.Range(1, 5).Select(r => connues.TryGetValue(r, out var n) ? n : Notes.Gamme[devin.Next(Notes.Gamme.Count)]).ToList();
                nuit.TenterLeDernierGlas(notes);
                return true;
            }
        }

        Chant? chant = nuit.FragmentConnu ? nuit.Fragment
            : nuit.Habitants.Any(h => h.Souvenirs.Any(x => x.Rang is not null && x.Etat == EtatSouvenir.Oublie)) ? Chants.Eveil
            : nuit.Maree >= 5 && !nuit.RefluxChante ? Chants.Reflux
            : null;
        if (chant is null) return false;
        var reserve = nuit.Cloches + nuit.SoufflesGardes + nuit.Sonneurs.Count(s => chant.Notes.Contains(s.NoteDeNaissance));
        if (reserve < chant.Notes.Count) return false;
        foreach (var n in chant.Notes)
        {
            try { nuit.JouerNote(n); }
            catch (KerIsException) { return false; }
            if (nuit.Finie) return false;
        }
        return false;
    }
}
