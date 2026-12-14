namespace KerIs.Domain;

/// <summary>Ce qui vient de se passer dans la nuit : le conteur le raconte, la tablette l'affiche.</summary>
public abstract record Evenement;

/// <summary>La nuit commence : le conteur lit son histoire d'ouverture.</summary>
public sealed record NuitCommencee(int Maree, IReadOnlyList<Sonneur> Sonneurs, string Ouverture = "") : Evenement;

/// <summary>La marée monte : au ressac (avec sa carte), sur une vague des dés ou sur une fausse note.</summary>
public sealed record MareeMonte(int Maree, CauseMaree Cause, CarteRessac? Carte = null) : Evenement;

public enum CauseMaree { Ressac, Vague, FausseNote, DernierGlas }

/// <summary>La marée redescend : chant du Reflux, carte de ressac qui recule, ou Bascule de la basse mer.</summary>
public sealed record MareeBaisse(int Maree, CarteRessac? Carte = null) : Evenement;

/// <summary>Une carte d'accalmie : la marée ne monte pas à ce ressac.</summary>
public sealed record MareeTient(int Maree, CarteRessac Carte) : Evenement;

public sealed record MurmuresEtouffes : Evenement;

public sealed record MurmureGarde(Sonneur Sonneur) : Evenement;

public sealed record MurmurePartage(Sonneur Sonneur, string Texte) : Evenement;

public sealed record SonneurMarche(Sonneur Sonneur, Lieu Vers) : Evenement;

public sealed record MefianceBaisse(Habitant Habitant) : Evenement;

public sealed record DesLances(Habitant Habitant, IReadOnlyList<FaceDe> Faces) : Evenement;

public sealed record SouvenirConfie(Habitant Habitant, Souvenir Souvenir) : Evenement;

/// <summary>Une perle protège ce souvenir. <paramref name="ParLeFil"/> : la Brodeuse l'a ancré sans perle.</summary>
public sealed record SouvenirAncre(Habitant Habitant, Souvenir Souvenir, bool ParLeFil = false) : Evenement;

/// <summary>Au ressac, avant l'oubli, un habitant dit une dernière fois le début d'un souvenir que la mer va prendre.</summary>
public sealed record DernierMot(Habitant Habitant, Souvenir Souvenir, string Extrait) : Evenement;

/// <summary>La table a posé une perle à temps : le dernier mot est sauvé.</summary>
public sealed record SouvenirSauve(Habitant Habitant, Souvenir Souvenir) : Evenement;

/// <summary>La table a laissé partir le dernier mot.</summary>
public sealed record DernierMotPerdu(Habitant Habitant) : Evenement;

/// <summary>La Chanteuse rattrape une fausse note : la marée ne monte pas.</summary>
public sealed record FausseNoteRetenue(Sonneur Chanteuse) : Evenement;

/// <summary>Le Pêcheur lit la houle : la vague de ses dés devient écume.</summary>
public sealed record VagueApaisee(Sonneur Pecheur, Habitant Habitant) : Evenement;

public sealed record SouvenirOublie(Habitant Habitant, Souvenir Souvenir) : Evenement;

public sealed record SouvenirRevenu(Habitant Habitant, Souvenir Souvenir) : Evenement;

public sealed record JetonCloche(int Total) : Evenement;

public sealed record EauMonte(Lieu Lieu) : Evenement;

public sealed record EauBaisse(Lieu Lieu) : Evenement;

public sealed record LieuEnglouti(Lieu Lieu) : Evenement;

public sealed record HabitantFuit(Habitant Habitant, Lieu Vers) : Evenement;

public sealed record SonneurFuit(Sonneur Sonneur, Lieu Vers) : Evenement;

public sealed record GlasSonne(int SoufflesGardes) : Evenement;

public sealed record NoteJouee(Note Note, string Paiement) : Evenement;

public sealed record FausseNote(Note Note, IReadOnlyList<Note> Suite) : Evenement;

public sealed record ChantJoue(Chant Chant) : Evenement;

/// <summary>Toutes les notes du fragment sont connues : il reste à deviner leur ordre.</summary>
public sealed record NotesReunies(int Nombre = 5) : Evenement;

/// <summary>Deux notes frappées ensemble, à deux mains.</summary>
public sealed record AccordFrappe(Note Premiere, Note Seconde) : Evenement;

/// <summary>Un Sonneur plonge dans la ville engloutie, depuis un lieu mouillé.</summary>
public sealed record SonneurPlonge(Sonneur Sonneur, Lieu Depuis) : Evenement;

/// <summary>Un plongeur remonte à la surface.</summary>
public sealed record SonneurRemonte(Sonneur Sonneur, Lieu Vers) : Evenement;

/// <summary>Dans la ville engloutie, un souvenir que la mer avait pris est repêché et rendu : il entre au carnet.</summary>
public sealed record SouvenirRepeche(Sonneur Sonneur, Habitant Habitant, Souvenir Souvenir) : Evenement;

/// <summary>Un Sonneur en aide un autre au même endroit : de l'Air s'il est sous l'eau, sinon un souffle à la prochaine marée.</summary>
public sealed record SonneurAide(Sonneur Sonneur, Sonneur Aide, bool Air) : Evenement;

/// <summary>À court d'air, un plongeur devient un Revenant.</summary>
public sealed record DevenuRevenant(Sonneur Sonneur) : Evenement;

/// <summary>L'Appel ramène un Revenant parmi les vivants.</summary>
public sealed record RevenantRappele(Sonneur Sonneur) : Evenement;

/// <summary>Une clé posée sur l'écran. La Loupe dit ce qu'elle a vu du passé.</summary>
public sealed record CleTournee(Sonneur Sonneur, Cle Cle, string? Vu = null) : Evenement;

/// <summary>Ahès propose un pacte, en secret. Le conteur ne dit jamais à qui.</summary>
public sealed record PacteOffert(Sonneur Sonneur) : Evenement;

/// <summary>La réponse au pacte : secrète, elle aussi.</summary>
public sealed record PacteRepondu(Sonneur Sonneur, bool Signe) : Evenement;

/// <summary>Au début de la finale, les nuits gagnées rendent chacune une note du Chant.</summary>
public sealed record HeritageRendu(int Notes) : Evenement;

/// <summary>Un Sonneur a fini de choisir ses pas, en secret.</summary>
public sealed record PasChoisi(Sonneur Sonneur) : Evenement;

/// <summary>Le sablier est vide : la tablette dévoile les pas, joués à tour de rôle dans cet ordre.</summary>
public sealed record PasDevoiles(IReadOnlyList<Sonneur> Ordre) : Evenement;

/// <summary>Une action prévue en secret qui ne peut plus se faire au dévoilement : elle ne coûte rien.</summary>
public sealed record PasManque(Sonneur Sonneur, ActionPrevue Action, string Raison) : Evenement;

/// <summary>Un autre Sonneur est arrivé le premier auprès de cet habitant : celui-ci écoute, sans dépenser de souffle.</summary>
public sealed record SonneurEcoute(Sonneur Sonneur, Habitant Habitant) : Evenement;

/// <summary>Un Sonneur fouille la grève : la table pioche une carte de grève du lieu.</summary>
public sealed record GreveFouillee(Sonneur Sonneur, Lieu Lieu) : Evenement;

/// <summary>Le retournement de la nuit.</summary>
public sealed record BasculeRevelee(Bascule Bascule) : Evenement;

/// <summary>À la marée 7, la table tente le fragment en entier, en devinant ce qui manque. Quitte ou double.</summary>
public sealed record DernierGlasTente(IReadOnlyList<Note> Notes, bool Juste) : Evenement;

public sealed record VoeuAccompli(Joueur Joueur) : Evenement;

/// <summary>Ce que cache un signe cette nuit. Seul celui qui tient la carte le lit.</summary>
public sealed record SecretRevele(Signe Signe, string Texte) : Evenement;

/// <summary>Un secret de carte dit à toute la table.</summary>
public sealed record SecretPartage(string Texte) : Evenement;

public sealed record NuitGagnee(int Maree) : Evenement;

public sealed record NuitPerdue(int Maree) : Evenement;
