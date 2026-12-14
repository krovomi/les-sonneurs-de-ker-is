namespace KerIs.Domain;

/// <summary>
/// Ce que les coffrets scellés ajoutent à la nuit : la plongée et les Revenants (nuit 2), les pactes d'Ahès (nuit 3), les clés (nuit 5),
/// et ce que la campagne garde d'une nuit à l'autre.
/// </summary>
public sealed partial class Nuit
{
    private readonly List<Pacte> _pactes = [];
    private readonly HashSet<Cle> _clesTournees = [];
    private int _repeches;
    private int _plongees;
    private bool _unRevenant;
    private bool _accordDansUnChant;

    // ------------------------------------------------------------------ La campagne

    /// <summary>
    /// Un faubourg perdu pour la campagne remonte sur sa face noyée : deux crans d'eau, et ses habitants ont déjà perdu leur plus vieux souvenir.
    /// À la finale, chaque nuit gagnée rend d'avance une note du Chant, dans l'ordre, sans jamais les rendre toutes.
    /// </summary>
    private void AppliquerLaCampagne()
    {
        foreach (var l in Lieux.Where(l => EtatCampagne.Noyes.Contains(l.Id)))
        {
            l.Eau = Math.Max(l.Eau, 2);
            foreach (var h in Habitants.Where(h => h.LieuId == l.Id))
                if (h.Souvenirs.FirstOrDefault(x => x.Etat == EtatSouvenir.Present && x.Rang is null) is { } perdu)
                {
                    perdu.Etat = EtatSouvenir.Oublie;
                    perdu.OublieAuRessac = 0;
                }
        }
        if (Contenu.Numero != Campagne.Finale) return;
        var rendues = Math.Min(EtatCampagne.Gagnees.Count(n => n < Campagne.Finale) / 2, Fragment.Notes.Count - 3);
        foreach (var (h, souvenir) in Habitants.SelectMany(h => h.Souvenirs.Where(x => x.Rang is not null).Select(x => (h, x)))
                     .OrderBy(x => x.x.Rang).Take(rendues))
        {
            souvenir.Etat = EtatSouvenir.Livre;
            _carnet.Add(new EntreeCarnet(h, souvenir));
        }
        NotesHeritees = rendues;
    }

    /// <summary>Le faubourg que la mer garde pour toute la campagne si cette nuit est perdue.</summary>
    public Lieu Faubourg => Lieux.FirstOrDefault(l => l.Id == Contenu.Faubourg) ?? Lieux.OrderBy(l => l.Altitude).First();

    // ------------------------------------------------------------------ Les pactes d'Ahès

    public IReadOnlyList<Pacte> Pactes => _pactes;

    /// <summary>Le pacte offert à ce Sonneur, s'il en a un.</summary>
    public Pacte? PacteDe(Sonneur s) => _pactes.FirstOrDefault(p => p.Sonneur == s);

    /// <summary>Un pacte attend sa réponse : il se lit en secret, avec le murmure de ce Sonneur.</summary>
    public Pacte? PacteEnAttente(Sonneur s) => PacteDe(s) is { Signe: null } p && !Finie ? p : null;

    /// <summary>
    /// À la Bascule, Ahès choisit ceux qui ont gardé le plus de murmures pour eux, et leur propose un pacte. Un seul pacte, deux dès 8 joueurs,
    /// jamais à toute la table.
    /// </summary>
    private IEnumerable<Evenement> OffrirLesPactes()
    {
        if (!AvecPactes || _pactes.Count > 0) yield break;
        var nombre = Math.Min(Joueurs.Count >= JoueursPourDeuxPactes ? 2 : 1, Sonneurs.Count - 1);
        var depart = MareesJouees % Sonneurs.Count;
        var choisis = Sonneurs.Select((s, i) => (s, rang: (i - depart + Sonneurs.Count) % Sonneurs.Count))
            .OrderByDescending(x => x.s.MurmuresGardes).ThenBy(x => x.rang).Take(nombre).Select(x => x.s);
        foreach (var s in choisis)
        {
            _pactes.Add(new Pacte(s, SecretDAhes()));
            yield return new PacteOffert(s);
        }
    }

    /// <summary>Ce qu'Ahès souffle à celui qui signe : la place d'une note que la table n'a pas encore.</summary>
    private string SecretDAhes()
    {
        var note = Habitants.SelectMany(h => h.Souvenirs.Where(s => s.Rang is not null && s.Etat != EtatSouvenir.Livre).Select(s => (h, s)))
            .OrderBy(x => x.s.Rang).Skip(_pactes.Count).FirstOrDefault();
        return note.h is null
            ? "« Tu connais déjà tout le fragment… Alors écoute la mer : elle ne t'attendra pas. »"
            : $"« La note que garde {Grammaire.Dans(note.h.Nom)} est la {OrdinalFeminin(note.s.Rang!.Value)} du fragment. Garde-le pour toi… »";
    }

    /// <summary>Le Sonneur répond au pacte, en secret. Signé, il gagne tout de suite deux souffles (ou à la prochaine marée si ses pas sont choisis).</summary>
    public IReadOnlyList<Evenement> RepondreAuPacte(int numero, bool signer)
    {
        var s = SonneurDe(numero);
        if (PacteEnAttente(s) is not { } pacte) throw new KerIsException("pas_de_pacte", "Ahès n'attend rien de ce Sonneur.");
        pacte.Signe = signer;
        if (signer)
        {
            if (Phase == Phase.Murmures || Phase == Phase.Pas && !AChoisi(numero)) s.Souffles += 2;
            else _bonusDeMaree[numero] = _bonusDeMaree.GetValueOrDefault(numero) + 2;
        }
        return [new PacteRepondu(s, signer)];
    }

    /// <summary>Les notes du Chant que la mer a prises cette nuit et qui ne sont pas revenues.</summary>
    public int NotesOubliees => Habitants.SelectMany(h => h.Souvenirs).Count(s => s.Rang is not null && s.Etat == EtatSouvenir.Oublie);

    /// <summary>Le but caché d'Ahès est atteint pour ce pacte signé.</summary>
    public bool PacteTenu(Pacte p) => p.Signe == true && NotesOubliees >= Pacte.NotesOublieesPourAhes;

    // ------------------------------------------------------------------ Plonger, repêcher, aider

    /// <summary>Plonger depuis un lieu mouillé : on passe dans la ville engloutie, où la mer garde ce qu'elle a pris.</summary>
    public IReadOnlyList<Evenement> Plonger(int numero)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        ExigerPlongee(s);
        var l = LieuDe(s.LieuId);
        if (s.SousLeau) throw new KerIsException("deja_sous_l_eau", $"{s.Nom} est déjà sous l'eau.");
        if (l.Eau == 0) throw new KerIsException("au_sec", $"{l.Nom} est au sec : on ne plonge que depuis un lieu mouillé.");
        if (s.Air == 0) throw new KerIsException("plus_d_air", $"{s.Nom} n'a plus d'air.");
        Payer(s, 2);
        s.SousLeau = true;
        _plongees++;
        return Conclure([new SonneurPlonge(s, l)]);
    }

    public IReadOnlyList<Evenement> Remonter(int numero)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        if (!s.SousLeau) throw new KerIsException("pas_sous_l_eau", $"{s.Nom} n'est pas sous l'eau.");
        Payer(s, 1);
        s.SousLeau = false;
        var l = LieuDe(s.LieuId);
        if (l.Englouti && Refuge(l) is { } refuge) s.LieuId = refuge.Id;
        return Conclure([new SonneurRemonte(s, LieuDe(s.LieuId))]);
    }

    /// <summary>
    /// Repêcher, sous l'eau ou en Revenant : un souvenir que la mer a pris à cet habitant lui est rendu, ancré. Il reste à le lui faire confier.
    /// Celui qui garde une note revient d'abord, puis le dernier perdu.
    /// </summary>
    public IReadOnlyList<Evenement> Repecher(int numero, string habitantId)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        ExigerPlongee(s);
        if (!s.SousLeau && !s.Revenant) throw new KerIsException("pas_sous_l_eau", $"Il faut plonger pour repêcher : {s.Nom} est à la surface.");
        var h = HabitantDe(habitantId);
        var perdu = h.Souvenirs.Where(x => x.Etat == EtatSouvenir.Oublie)
            .OrderByDescending(x => x.Rang is not null).ThenByDescending(x => x.OublieAuRessac).FirstOrDefault()
            ?? throw new KerIsException("rien_a_repecher", $"La mer n'a rien pris {Grammaire.A(h.Nom)}.");
        Payer(s, 1);
        _repeches++;
        // Le souvenir est rendu à son propriétaire, ancré : la mer ne le reprendra plus, mais il faut encore qu'il le confie.
        perdu.Etat = EtatSouvenir.Ancre;
        perdu.OublieAuRessac = null;
        return Conclure([new SouvenirRepeche(s, h, perdu)]);
    }

    /// <summary>Aider un Sonneur au même endroit : deux Air s'il est sous l'eau, sinon un souffle de plus à la prochaine marée.</summary>
    public IReadOnlyList<Evenement> Aider(int numero, int aide)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        ExigerPlongee(s);
        var a = SonneurDe(aide);
        if (a == s) throw new KerIsException("soi_meme", "On n'aide que les autres.");
        if (s.Revenant) throw new KerIsException("revenant", $"{s.Nom} est un Revenant : ses mains passent à travers les vivants.");
        if (a.LieuId != s.LieuId) throw new KerIsException("pas_ici", $"{a.Nom} n'est pas au même endroit.");
        Payer(s, 1);
        if (a.SousLeau) a.Air = Math.Min(AirAuDepart, a.Air + 2);
        else _bonusDeMaree[a.Numero] = _bonusDeMaree.GetValueOrDefault(a.Numero) + 1;
        return Conclure([new SonneurAide(s, a, a.SousLeau)]);
    }

    private void ExigerPlongee(Sonneur s)
    {
        if (!AvecPlongee) throw new KerIsException("pas_cette_nuit", $"La plongée arrive avec le coffret des Noyés, à la nuit {Campagne.NuitDesNoyes}.");
    }

    // ------------------------------------------------------------------ Les clés

    public IReadOnlySet<Cle> ClesTournees => _clesTournees;

    public bool CleDisponible(Cle c) => AvecCles && !_clesTournees.Contains(c);

    /// <summary>Poser une clé sur l'écran : l'Écluse fait baisser la marée, la Loupe montre le passé, la Porte chasse l'eau d'un lieu.</summary>
    public IReadOnlyList<Evenement> PoserCle(int numero, Cle cle)
    {
        Exiger(Phase.Pas);
        var s = SonneurDe(numero);
        VerifierCle(s, cle, s.LieuId);
        Payer(s, 1);
        _clesTournees.Add(cle);
        var l = LieuDe(s.LieuId);
        switch (cle)
        {
            case Cle.Ecluse:
                Maree = Math.Max(1, Maree - 1);
                return Conclure([new CleTournee(s, cle), new MareeBaisse(Maree)]);
            case Cle.Porte:
                l.Eau--;
                return Conclure([new CleTournee(s, cle), new EauBaisse(l)]);
            default:
                var vu = VuALaLoupe(l);
                _journal.Add(vu);
                return Conclure([new CleTournee(s, cle, vu)]);
        }
    }

    private void VerifierCle(Sonneur s, Cle cle, string lieuId)
    {
        if (!AvecCles) throw new KerIsException("pas_cette_nuit", $"Les clés arrivent avec leur coffret, à la nuit {Campagne.NuitDesCles}.");
        if (_clesTournees.Contains(cle)) throw new KerIsException("cle_tournee", $"{char.ToUpperInvariant(Cles.Nom(cle)[0])}{Cles.Nom(cle)[1..]} a déjà servi cette nuit.");
        if (s.SousLeau || s.Revenant) throw new KerIsException("cle_mains", $"{s.Nom} ne peut pas tenir une clé {(s.Revenant ? "en Revenant" : "sous l'eau")}.");
        var l = LieuDe(lieuId);
        if (cle == Cle.Ecluse && l.Id is not ("ecluse" or "port"))
            throw new KerIsException("pas_d_ecluse", "La clé de l'Écluse ne tourne qu'à la Grande Écluse ou au Port.");
        if (cle == Cle.Porte && l.Eau == 0) throw new KerIsException("au_sec", $"{l.Nom} est au sec : la Porte n'a rien à chasser.");
    }

    /// <summary>La Loupe : la place d'une note gardée ici, ou ce que la mer a déjà pris à un habitant d'ici.</summary>
    private string VuALaLoupe(Lieu l)
    {
        var ici = Habitants.Where(h => h.LieuId == l.Id).ToList();
        if (ici.SelectMany(h => h.Souvenirs.Where(x => x.Rang is not null && x.Disponible && x.Etat != EtatSouvenir.Livre).Select(x => (h, x))).FirstOrDefault() is { h: not null } note)
            return $"La Loupe montre le passé {Grammaire.De(l.Nom)} : la note que garde {Grammaire.Dans(note.h.Nom)} est la {OrdinalFeminin(note.x.Rang!.Value)} du fragment.";
        if (ici.SelectMany(h => h.Souvenirs.Where(x => x.Etat == EtatSouvenir.Oublie).Select(x => (h, x))).LastOrDefault() is { h: not null } perdu)
            return $"La Loupe montre le passé {Grammaire.De(l.Nom)} : {perdu.h.Nom} se souvenait de ceci… « {Debut(perdu.x.Texte)} » La mer l'a pris.";
        return $"La Loupe montre le passé {Grammaire.De(l.Nom)} : des rues pleines de monde, des lampes, des rires. Rien qui chante.";
    }
}
