using Xunit.Abstractions;

namespace KerIs.Domain.Tests;

/// <summary>
/// Équilibre des douze nuits de la campagne, avec toutes leurs règles. Le joueur automatique sait où sont les notes, plonge pour repêcher
/// une note perdue, tourne la clé de l'Écluse quand la mer est haute, frappe les accords et refuse les pactes : c'est un plafond, de vraies
/// tables gagneront moins souvent. Chaque nuit doit rester gagnable sans être donnée, de 1 à 10 joueurs.
/// </summary>
public class CampagneEquilibreTests(ITestOutputHelper sortie)
{
    public static TheoryData<int, int> Cas()
    {
        var d = new TheoryData<int, int>();
        for (var nuit = 2; nuit <= Campagne.NombreDeNuits; nuit++)
            foreach (var joueurs in new[] { 1, 2, 3, 4, 5, 8 }) d.Add(nuit, joueurs);
        return d;
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Chaque_nuit_de_la_campagne_se_gagne_souvent_mais_pas_toujours(int numero, int joueurs)
    {
        var (taux, ligne) = Mesurer(numero, joueurs, EtatCampagne.Vierge);
        sortie.WriteLine(ligne);
        // La finale se joue avec l'héritage des nuits gagnées : sans aucune victoire, elle peut être très dure.
        if (numero == Campagne.Finale) Assert.InRange(taux, 5, 95);
        else Assert.InRange(taux, 35, 95);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    public void La_finale_se_gagne_avec_l_heritage_d_une_bonne_campagne(int joueurs)
    {
        var bonne = new EtatCampagne(Enumerable.Range(1, 9).ToHashSet(), new HashSet<string> { "port" });
        var (taux, ligne) = Mesurer(Campagne.Finale, joueurs, bonne);
        sortie.WriteLine("Avec 9 nuits gagnées : " + ligne);
        Assert.InRange(taux, 40, 98);
    }

    private static (double Taux, string Ligne) Mesurer(int numero, int joueurs, EtatCampagne campagne)
    {
        const int nuits = 300;
        var gagnees = 0;
        var plongees = 0;
        var marees = new List<int>();
        for (var graine = 0; graine < nuits; graine++)
        {
            var nuit = new Nuit(Enumerable.Range(1, joueurs).Select(i => $"J{i}").ToList(), new HasardGraine(graine), numero, Campagne.Nuit(numero), campagne);
            nuit.Commencer();
            plongees += Bot.Jouer(nuit, new Random(graine));
            if (nuit.Phase == Phase.Gagnee) { gagnees++; marees.Add(nuit.Maree); }
        }
        var taux = 100.0 * gagnees / nuits;
        if (Environment.GetEnvironmentVariable("KERIS_EQUILIBRE") is { } fichier)
            File.AppendAllText(fichier, $"{numero};{joueurs};{campagne.Gagnees.Count};{taux:0};{plongees}\n");
        return (taux, $"Nuit {numero}, {joueurs} joueur(s) : {taux:0}% gagnées, marée moyenne {(marees.Count > 0 ? marees.Average() : 0):0.0}, {plongees} plongée(s)");
    }
}

/// <summary>Le joueur automatique des tests d'équilibre, pour toutes les règles de la campagne.</summary>
internal static class Bot
{
    /// <summary>Joue la nuit jusqu'au bout ; renvoie le nombre de plongées.</summary>
    public static int Jouer(Nuit nuit, Random devin)
    {
        var plongees = 0;
        while (!nuit.Finie)
        {
            while (nuit.Phase == Phase.Murmures)
            {
                if (nuit.SonneurDuMurmure is { } m && nuit.PacteEnAttente(m) is not null) nuit.RepondreAuPacte(m.Numero, signer: false);
                nuit.RecevoirMurmure(garder: true);
            }
            if (nuit.Phase == Phase.Pas)
            {
                var prises = new HashSet<string>();
                foreach (var s in nuit.OrdreDeMaree())
                {
                    plongees += Planifier(nuit, s, prises);
                    nuit.ChoisirEnSecret(s.Numero);
                }
                nuit.Devoiler();
                if (nuit.Finie) break;
            }
            Chanter(nuit, devin);
            if (!nuit.Finie) nuit.LaisserMonterLaMaree();
            if (nuit.Phase == Phase.DernierMot) nuit.RepondreAuDernierMot(sauver: nuit.DernierMotEnCours!.Souvenir.Rang is not null);
        }
        return plongees;
    }

    private static bool Prevoir(Nuit nuit, Sonneur s, TypeAction type, string quoi = "", int souvenir = -1)
    {
        try { nuit.Prevoir(s.Numero, type, quoi, souvenir); return true; }
        catch (KerIsException) { return false; }
    }

    private static int Planifier(Nuit nuit, Sonneur s, HashSet<string> prises)
    {
        // Une note perdue : on la repêche, sous l'eau ou en Revenant.
        var perdue = nuit.Habitants.FirstOrDefault(h => h.Souvenirs.Any(x => x.Rang is not null && x.Etat == EtatSouvenir.Oublie) && !prises.Contains("eau:" + h.Id));
        if (s.SousLeau || s.Revenant)
        {
            if (perdue is not null && Prevoir(nuit, s, TypeAction.Repecher, perdue.Id)) prises.Add("eau:" + perdue.Id);
            if (s.SousLeau && (perdue is null || s.Air <= 1)) Prevoir(nuit, s, TypeAction.Remonter);
            return 0;
        }
        if (nuit.AvecPlongee && perdue is not null && Environment.GetEnvironmentVariable("KERIS_SANS_PLONGEE") is null && !prises.Contains("plongeur") && s.Air > 1)
        {
            var mouille = nuit.LieuDe(s.LieuId).Eau > 0 && !nuit.LieuDe(s.LieuId).Englouti ? nuit.LieuDe(s.LieuId)
                : nuit.Lieux.Where(l => l.Eau > 0 && !l.Englouti).OrderByDescending(l => l.Altitude).FirstOrDefault();
            if (mouille is not null)
            {
                var budget = s.Souffles - (mouille.Id == s.LieuId ? 0 : nuit.CoutDe(s.Numero, TypeAction.Marcher));
                if (budget >= 3 && (mouille.Id == s.LieuId || Prevoir(nuit, s, TypeAction.Marcher, mouille.Id))
                    && Prevoir(nuit, s, TypeAction.Plonger) && Prevoir(nuit, s, TypeAction.Repecher, perdue.Id))
                {
                    prises.Add("plongeur");
                    prises.Add("eau:" + perdue.Id);
                    return 1;
                }
                nuit.Retirer(s.Numero, 0); // la marche seule ne sert à rien
                while (nuit.PlanDe(s.Numero).Count > 0) nuit.Retirer(s.Numero, 0);
            }
        }
        // La clé de l'Écluse, quand la mer devient dangereuse.
        if (nuit.CleDisponible(Cle.Ecluse) && nuit.Maree >= 5 && s.LieuId is "ecluse" or "port") Prevoir(nuit, s, TypeAction.PoserCle, "ecluse");

        var cible = nuit.Habitants
            .Select(h => (h, note: h.Souvenirs.FirstOrDefault(x => x.Rang is not null && x.Disponible && x.Etat != EtatSouvenir.Livre)))
            .Where(x => x.note is not null && !nuit.LieuDe(x.h.LieuId).Englouti && !prises.Contains(x.h.Id))
            .OrderBy(x => x.h.Souvenirs.Count(y => y.Etat == EtatSouvenir.Present && y.Index < x.note!.Index))
            .ThenBy(x => x.h.LieuId == s.LieuId ? 0 : 1)
            .FirstOrDefault();
        if (cible.h is null) return 0;
        var (h, note) = (cible.h, cible.note!);
        prises.Add(h.Id);

        var reste = s.Souffles - nuit.SoufflesPrevus(s.Numero);
        var mefiance = h.Mefiance;
        if (nuit.EstDuo(s) && h.LieuId == s.LieuId && mefiance > 0 && Prevoir(nuit, s, TypeAction.Ecouter, h.Id)) mefiance--;
        if (h.LieuId != s.LieuId && Prevoir(nuit, s, TypeAction.Marcher, h.LieuId)) reste -= nuit.PlanDe(s.Numero)[^1].Type == TypeAction.Marcher ? nuit.CoutPrevu(s.Numero, nuit.PlanDe(s.Numero).Count - 1) : 0;

        var restants = h.Souvenirs.Where(x => x.Disponible).ToList();
        var ancre = false;
        while (reste > 0 && restants.Contains(note))
        {
            var des = nuit.DesPour(h);
            if (mefiance > 0 && (reste < 2 || des < 2 * mefiance))
            {
                if (!Prevoir(nuit, s, TypeAction.Parler, h.Id)) break;
                mefiance--; reste--;
            }
            else if (mefiance == 0 && restants[^1] == note)
            {
                if (!Prevoir(nuit, s, TypeAction.Parler, h.Id)) break;
                reste--; restants.RemoveAt(restants.Count - 1);
            }
            else if (!ancre && note.Etat == EtatSouvenir.Present && nuit.Perles > 0 && reste < 2)
            {
                if (!Prevoir(nuit, s, TypeAction.Ancrer, h.Id, note.Index)) break;
                reste--; ancre = true;
            }
            else if (reste >= 2)
            {
                if (!Prevoir(nuit, s, TypeAction.Convaincre, h.Id)) break;
                reste -= 2; restants.RemoveAt(0);
            }
            else if (mefiance == 0)
            {
                if (!Prevoir(nuit, s, TypeAction.Parler, h.Id)) break;
                reste--; restants.RemoveAt(restants.Count - 1);
            }
            else break;
        }
        return 0;
    }

    /// <summary>Sonne le fragment s'il est connu (accords compris), sinon l'Appel pour un Revenant, l'Éveil ou le Reflux ; dos au mur, le Dernier Glas.</summary>
    private static void Chanter(Nuit nuit, Random devin)
    {
        if (!nuit.FragmentConnu && nuit.DernierGlasPossible && nuit.RefluxChante)
        {
            var total = nuit.Fragment.Notes.Count;
            var connues = nuit.Habitants.SelectMany(h => h.Souvenirs).Where(x => x.Rang is not null && x.Etat == EtatSouvenir.Livre)
                .ToDictionary(x => x.Rang!.Value, x => x.Note!.Value);
            if (connues.Count >= total - 1)
            {
                nuit.TenterLeDernierGlas(Enumerable.Range(1, total).Select(r => connues.TryGetValue(r, out var n) ? n : Notes.Gamme[devin.Next(Notes.Gamme.Count)]).ToList());
                return;
            }
        }

        Chant? chant = nuit.FragmentConnu ? nuit.Fragment
            : nuit.Sonneurs.Any(s => s.Revenant) ? Chants.Appel
            : nuit.Habitants.Any(h => h.Souvenirs.Any(x => x.Rang is not null && x.Etat == EtatSouvenir.Oublie)) ? Chants.Eveil
            : nuit.Maree >= 5 && !nuit.RefluxChante ? Chants.Reflux
            : null;
        if (chant is null) return;
        var reserve = nuit.Cloches + nuit.SoufflesGardes + nuit.Sonneurs.Count(s => chant.Notes.Contains(s.NoteDeNaissance));
        if (reserve < chant.Notes.Count) return;
        foreach (var f in chant.Frappes)
        {
            try { if (f.Count == 1) nuit.JouerNote(f[0]); else nuit.JouerAccord(f[0], f[1]); }
            catch (KerIsException) { return; }
            if (nuit.Finie) return;
        }
    }
}
