using KerIs.Domain;

namespace KerIs.Presentation;

/// <summary>Une étape des règles en 2 minutes : un titre court et une ou deux phrases.</summary>
public sealed record EtapeRapide(string Titre, string Texte);

/// <summary>Une rubrique des règles détaillées.</summary>
public sealed record Rubrique(string Titre, IReadOnlyList<string> Paragraphes);

/// <summary>
/// Les règles des Sonneurs de Kêr-Is, en deux niveaux : de quoi jouer tout de suite, puis le détail.
/// Elles décrivent ce que fait l'appli, et la boîte joue exactement pareil sur la table.
/// </summary>
public static class Regles
{
    public const string Accroche = "Chaque marée, la ville oublie.";
    public const string Faits = "1 à 10 joueurs · 60 à 90 minutes par nuit · dès 12 ans";
    public const string But = "Retrouver les cinq notes du Chant de Kêr-Is dans les souvenirs des habitants, deviner leur ordre, et les sonner avant que la marée n'atteigne 8.";

    public static IReadOnlyList<EtapeRapide> EnDeuxMinutes { get; } =
    [
        new("Le but",
            "Kêr-Is remonte de la mer pour une nuit. Cinq habitants gardent, sans le savoir, une note du Chant. Retrouvez les cinq, devinez leur ordre, sonnez-les avant la marée 8. Douze nuits en campagne, sept notes à la finale."),
        new("Murmures",
            "Chaque Sonneur lit en secret un indice sur la tablette. Il le garde pour lui (un souffle de plus, et il n'en dit rien) ou le dit à la table (la table gagne un jeton cloche)."),
        new("Pas, en secret",
            "La tablette passe de main en main : chaque Sonneur choisit ses actions en secret, avec un sablier (90 secondes à un ou deux Sonneurs, 60 à trois, 45 à quatre ou cinq). Marcher, parler, convaincre aux dés, ancrer un souvenir, fouiller la grève. Puis la tablette dévoile tout, dans l'ordre de la marée. Deux Sonneurs sur le même habitant : le premier arrivé parle, l'autre écoute."),
        new("Les habitants",
            "Parler fait baisser leur méfiance ; sans méfiance, ils confient leur souvenir le plus récent. Pour convaincre, il faut aux dés autant de succès que leur méfiance : ils confient alors le plus ancien, et un de plus par succès en trop. Une vague fait monter l'eau."),
        new("Glas",
            "Avec les souffles qui restent et les jetons cloche, sonnez des chants sur les cloches. Chaque Sonneur offre sa note de naissance une fois par glas. Une fausse note fait monter la marée."),
        new("Ressac",
            "Une carte de ressac est tirée et la marée monte. Un habitant menacé dit une dernière fois le début de son souvenir : 10 secondes pour le sauver d'une perle. Puis la mer prend à chaque habitant son plus vieux souvenir non protégé : en Calme, seulement là où il y a de l'eau ; en Houle et en Tempête, partout."),
        new("Les dons",
            "Chaque Sonneur reçoit un don : le Veilleur voit la prochaine carte de ressac, la Brodeuse ancre une fois sans perle, le Passeur marche une fois gratuitement par marée, la Chanteuse rattrape une fausse note, le Pêcheur change une vague en écume."),
        new("Les surprises",
            "Les coffrets scellés en ajoutent au fil des douze nuits : la plongée et les Revenants à la nuit 2 ; la Bascule, le Dernier Glas et les pactes d'Ahès à la nuit 3 ; les clés à la nuit 5 ; les accords à deux mains à la nuit 8 ; la finale à la nuit 12."),
        new("À 6 joueurs et plus",
            "Deux joueurs par Sonneur. Le Pas tient la tablette, décide où aller, ce qu'on fouille et ce qu'on ancre ; l'Oreille décide à qui parler, qui convaincre, et peut écouter un habitant gratuitement. Les rôles s'échangent à chaque marée."),
        new("Vœux et signes",
            "À partir de la deuxième nuit, chacun reçoit un vœu secret ; accompli, il vaut un autocollant d'héritage. Fouiller la grève donne une carte : une carte noyée ou de braise cache un signe sous son encre, l'appli dit ce qu'il cache cette nuit."),
        new("Les téléphones",
            "Facultatif : la tablette ouvre la salle des téléphones, chacun scanne le code et prend sa place. Vœu, murmures, pas et signes s'affichent alors sur son téléphone, et tous choisissent leurs pas en même temps."),
    ];

    public static IReadOnlyList<Rubrique> Detaillees { get; } =
    [
        new("L'histoire", [.. Nuit1.Prologue]),
        new("Le matériel", [
            "Pour jouer dans l'appli, une tablette ou un téléphone suffit : l'appli tient la marée, les dés, les paquets de ressac, les souvenirs, les vœux et les signes.",
            "Avec la boîte, les mêmes règles se jouent sur la table : la tablette couchée dans son écrin de laiton fait la mer, le grand plateau de la baie porte les quartiers, les figurines se déplacent de lieu en lieu, et les dés de nacre ont deux perles, une cloche, deux écumes et une vague.",
            "Les cartes de grève se piochent en fouillant. Parmi elles, les cartes noyées et les cartes de braise cachent un signe sous leur encre. Sans la boîte, chaque fouille donne quand même une lecture de signe dans l'appli."]),
        new("Mise en place", [
            "Choisissez la nuit de la campagne, de 1 à 12, le nombre de joueurs, de 1 à 10, et vos prénoms si vous voulez. Jusqu'à 5, chaque joueur fait vivre un Sonneur. De 6 à 10, on joue à deux par Sonneur (voir « Les duos »).",
            "Chaque Sonneur a une note de naissance : Ré pour le premier, puis La, Sol, Do et Fa. Tous commencent au clocher de la cathédrale.",
            "La marée est à 1. Dès la deuxième nuit, à partir de 3 Sonneurs, elle part de 2 : une ville qui sonne fort attire la mer plus vite. Chaque nuit dit quels lieux ont déjà de l'eau (à la nuit 1, le Port et la Grande Écluse). Il y a 12 perles.",
            "Seul, vous n'avez qu'une note de naissance à offrir au glas : vous commencez avec 3 jetons cloche.",
            "Chaque Sonneur reçoit un don, tiré au hasard et montré à toute la table (voir « Les dons »).",
            "À partir de la deuxième nuit, chaque joueur prend la tablette à son tour et lit son vœu secret. Personne d'autre ne le voit."]),
        new("La campagne", [
            "Douze nuits, et chacune a sa ville : les mêmes habitants se souviennent d'autres choses, cinq d'entre eux gardent une note, et le fragment change. L'histoire d'ouverture de chaque nuit est lue au début de la première marée.",
            "Les règles arrivent une à une. Nuit 1 : le cœur du jeu. Nuit 2 (coffret des Noyés) : les vœux secrets, Plonger, l'Air, Aider et les Revenants. Nuit 3 (coffret d'Ahès) : la Bascule, le Dernier Glas et les pactes d'Ahès. Nuit 5 (coffret des Clés) : les trois clés. Nuit 8 (coffret des Accords) : les accords et la Tour d'Ahès. Nuit 12 : la finale.",
            "Une nuit gagnée passe à la suivante, et toutes les deux nuits gagnées, la finale vous rendra une note d'avance. Une nuit perdue se rejoue, ou bien on continue : son faubourg passe alors sur sa face noyée pour toute la campagne (deux crans d'eau au départ, et ses habitants y ont déjà perdu leur plus vieux souvenir).",
            "Une table qui connaît le jeu peut choisir n'importe quelle nuit à l'accueil. « Recommencer la campagne » efface les nuits gagnées et les faubourgs noyés."]),
        new("Plonger, l'Air et les Revenants", [
            "À partir de la nuit 2. Chaque Sonneur a 5 Air par nuit.",
            "Plonger (2 souffles) depuis un lieu qui a de l'eau : le Sonneur passe dans la ville engloutie, sous ce lieu. Chaque nouvelle marée passée sous l'eau coûte 1 Air.",
            "Sous l'eau, on ne parle plus aux vivants ; on repêche. Repêcher (1 souffle) : un souvenir que la mer a pris à un habitant, où qu'il soit, revient à son habitant, protégé d'une perle : il faudra encore aller le lui faire dire. Celui qui garde une note revient d'abord.",
            "Remonter (1 souffle) : retour à la surface, dans le lieu d'où l'on a plongé, ou au refuge s'il a été englouti entre-temps.",
            "Aider (1 souffle) un Sonneur au même endroit : 2 Air s'il est sous l'eau, sinon un souffle de plus à la prochaine marée.",
            "À 0 Air, le plongeur devient un Revenant : il remonte, marche et repêche sans plonger, mais ne parle plus aux vivants, ne fouille plus et ne tient plus de clé. L'Appel (Sol Sol Ré) le rappelle parmi les vivants, avec 3 Air."]),
        new("Les pactes d'Ahès", [
            "À partir de la nuit 3, dès 3 joueurs. Ahès se souvient de ceux qui gardent leurs murmures pour eux.",
            "À la Bascule, elle choisit le Sonneur qui a gardé le plus de murmures (deux Sonneurs dès 8 joueurs, jamais toute la table) et lui propose un pacte, en secret, avec son prochain murmure.",
            "Signé, le pacte donne tout de suite 2 souffles et la place d'une note du fragment. En échange, un but caché : qu'au moins deux notes du Chant soient oubliées à la fin de la nuit.",
            "Personne ne sait qui a reçu l'offre, ni qui a signé. À la fin de la nuit, l'appli dévoile les pactes, comme les vœux."]),
        new("Les clés", [
            "À partir de la nuit 5. Trois clés de laiton, chacune une fois par nuit : Poser une clé coûte 1 souffle.",
            "La clé de l'Écluse, à la Grande Écluse ou au Port : la marée baisse d'un cran.",
            "La Loupe, partout : elle montre le passé, la place d'une note qu'un habitant du lieu garde encore, ou ce qu'il a déjà oublié. Ce qu'elle montre entre au journal.",
            "La clé de la Porte, dans un lieu mouillé : l'eau y baisse d'un cran.",
            "Sous l'eau ou en Revenant, on ne tient pas de clé."]),
        new("Les accords", [
            "À partir de la nuit 8. Dans le fragment, deux notes voisines se frappent parfois ensemble, à deux mains : un accord. Les souvenirs le disent.",
            "Au glas, touchez « Frapper un accord », puis les deux cloches. Chacune se paie comme une note seule. Un accord là où le chant attend une note seule, ou l'inverse, est une fausse note.",
            "La Tour d'Ahès s'ouvre aussi à la nuit 8, tout en haut de la ville : Ahès y attend, et elle garde parfois une note."]),
        new("La finale", [
            "Nuit 12 : les sept habitants gardent chacun une note, et le Chant de Kêr-Is se sonne en entier, sept notes et deux accords.",
            "Toutes les deux nuits gagnées de la campagne, une note est rendue d'avance, dans l'ordre, déjà confiée au carnet. Il en reste toujours au moins trois à trouver.",
            "Le Dernier Glas, à la finale, demande les sept notes."]),
        new("Les dons", [
            "Au début de la nuit, chaque Sonneur reçoit un don différent, tiré au hasard. En duo, le don sert au Sonneur : le Pas et l'Oreille s'en servent tour à tour.",
            "Le Veilleur voit venir la mer : pendant ses pas, il lit en secret la prochaine carte de ressac, si la marée ne change pas de paquet d'ici là.",
            "La Brodeuse ancre un souvenir sans perle, une fois par nuit : son fil suffit. Elle paie quand même le souffle.",
            "Le Passeur connaît les ponts : sa première marche de chaque marée ne coûte pas de souffle.",
            "La Chanteuse rattrape une fausse note, une fois par nuit : la suite repart de zéro, mais la marée ne monte pas.",
            "Le Pêcheur lit la houle : à chaque marée, la première vague de ses dés devient écume."]),
        new("Une marée", [
            "Une marée se joue en quatre temps : les Murmures, les Pas, le Glas, puis le Ressac.",
            "Chaque Sonneur reçoit des souffles neufs à chaque marée : 6 seul, 4 à deux Sonneurs, 3 à trois ou quatre, 2 à cinq.",
            "La nuit dure tant que la marée n'a pas atteint 8."]),
        new("Les Murmures", [
            "La tablette passe de Sonneur en Sonneur. Chacun lit en secret un murmure : quel souvenir garde une note, quel souvenir la mer prendra au prochain ressac, quel habitant aide à en convaincre un autre, ou ce que la mer prépare.",
            "Le garder pour soi donne 1 souffle de plus pour cette marée, à une condition : ne pas le répéter. Le dire à la table l'inscrit au journal, que tout le monde peut relire, et donne un jeton cloche à la table.",
            "Après une carte Brume, il n'y a pas de murmures à la marée suivante."]),
        new("Les Pas, choisis en secret", [
            "Tant que les téléphones ne sont pas reliés, la tablette passe de main en main, dans l'ordre de la marée. Chaque Sonneur choisit ses actions en secret pendant que son sablier tourne : 90 secondes à un ou deux Sonneurs, 60 à trois, 45 à quatre ou cinq. Quand il est vide, ce qui est prévu est validé.",
            "Marcher (1 souffle) : aller dans un autre lieu, sauf un lieu englouti.",
            "Parler (1 souffle) à un habitant du lieu où l'on sera : sa méfiance baisse d'un cran. S'il n'a plus de méfiance, il confie son souvenir le plus récent.",
            "Convaincre (2 souffles) : on lance les dés de nacre, voir plus bas.",
            "Ancrer (1 souffle et 1 perle) : choisissez lequel de ses souvenirs protéger, du 1er (le plus ancien) au 5e. La mer ne le prendra plus ; elle prendra le suivant à sa place. Les murmures disent quel souvenir garde une note : c'est lui qu'il faut ancrer.",
            "Fouiller la grève (1 souffle) : la table pioche une carte de grève du lieu, et gagne une lecture de signe (voir « Les cartes noyées et de braise »).",
            "Quand tout le monde a choisi, posez la tablette au milieu : elle dévoile les pas et le conteur les raconte. Les Sonneurs jouent une action chacun à leur tour, en commençant par celui que désigne la marée ; à chaque marée, un autre ouvre la marche.",
            "Deux Sonneurs vont parler ou convaincre le même habitant ? Le premier arrivé parle ; l'autre écoute en silence et garde son souffle.",
            "Une action devenue impossible au dévoilement (un habitant parti, plus de perle, un lieu englouti) ne se fait pas et ne coûte rien.",
            "Les souffles que vous ne dépensez pas serviront au glas."]),
        new("Convaincre et les dés de nacre", [
            "On lance 2 dés, plus 1 par souvenir déjà entendu qui parle de cet habitant (2 au plus).",
            "Perle ou cloche : un succès, une chance sur deux par dé. Il faut autant de succès que sa méfiance, au moins 1 : l'habitant confie alors son souvenir le plus ancien, et un de plus par succès en trop. Pas assez de succès : il ne dit rien, et sa méfiance ne bouge pas.",
            "Chaque cloche donne aussi un jeton cloche, même si l'habitant ne dit rien.",
            "Vague : l'eau monte d'un cran dans son lieu. Si le lieu était déjà mouillé, la marée monte aussi d'un cran.",
            "Écume : rien."]),
        new("La mer et les lieux", [
            "Du plus bas au plus haut : le Port, la Grande Écluse, le Quai des Pêcheurs, les Tanneurs, le Marché, la Cathédrale et le Palais.",
            "Chaque lieu a de 0 à 3 crans d'eau. À 3, il est englouti : ses habitants et les Sonneurs présents fuient vers le lieu le plus proche au-dessus, et plus personne n'y entre."]),
        new("Le Glas et les chants", [
            "Après le dévoilement, le glas sonne : tous les souffles restants forment la réserve. Touchez les notes une à une.",
            "La note de naissance d'un Sonneur est offerte une fois par glas. Toute autre note coûte un jeton cloche, ou à défaut un souffle gardé. Les jetons cloche se gardent d'une marée à l'autre ; les souffles gardés, non.",
            "Une suite qui ne mène à aucun chant est une fausse note : la marée monte d'un cran et le chant repart de zéro. La Chanteuse en rattrape une par nuit.",
            "Reflux (Ré Fa La) : la marée baisse d'un cran. Une fois par nuit.",
            "Appel (Sol Sol Ré) : là où se trouvent les Sonneurs, les habitants n'ont plus de méfiance. À partir de la nuit 2, il rappelle aussi les Revenants.",
            "Éveil (La Si Do Ré) : un souvenir pris par la mer revient, ancré. Celui qui garde une note revient d'abord."]),
        new("Le fragment", [
            "Cinq habitants gardent chacun une note du fragment, sans le savoir (sept à la finale). Quand tous les souvenirs à note sont confiés, le fragment peut être sonné.",
            "Son ordre n'est écrit nulle part : relisez le carnet. Quatre souvenirs disent où va leur note ; la place de la cinquième se déduit. À partir de la nuit 8, ils disent aussi quelles notes se frappent ensemble.",
            "Sonner le fragment en entier gagne la nuit."]),
        new("Le Ressac et ses trois paquets", [
            "Quand vous laissez monter la marée, on tire une carte dans le paquet de la marée en cours : Calme aux marées 1 à 3, Houle de 4 à 6, Tempête à partir de 7. Chaque paquet a 10 cartes.",
            "Mer d'huile : rien de plus. Houle : l'eau monte dans les deux lieux les plus bas. Grande marée : la marée monte de deux crans, sans jamais dépasser 7 (le Dernier Glas reste possible), et chaque lieu déjà mouillé prend un cran d'eau. Brume : pas de murmures à la prochaine marée. Contre-courant : l'eau baisse dans le lieu le plus inondé. Cloches sous l'eau : un souffle de plus pour chacun à la prochaine marée.",
            "La Tempête a aussi des cartes qui retournent tout : Accalmie, la marée ne monte pas ; Reflux de tempête, la marée recule d'un cran mais l'eau noie un peu plus le lieu le plus bas.",
            "Ensuite, la mer prend à chaque habitant son plus vieux souvenir qui n'est ni ancré ni déjà confié. Avec une carte du paquet Calme, seuls les habitants dont le lieu a de l'eau oublient ; avec la Houle et la Tempête, tous."]),
        new("Le dernier mot", [
            "Au ressac, avant l'oubli, la tablette désigne un des habitants que la mer menace. Il dit une dernière fois le début du souvenir qu'il va perdre.",
            "La table a 10 secondes pour poser une perle : le souvenir est ancré, et la mer prendra le suivant à sa place. Sinon, il part avec les autres, et la perle reste pour plus tard.",
            "S'il ne reste plus de perle, la mer passe sans dernier mot."]),
        new("La Bascule", [
            "À partir de la troisième nuit de la campagne. Au début de la nuit, l'appli tire en secret un retournement. Il arrive au troisième Ressac, ou plus tôt si la marée atteint 5 : chaque nuit qui dure en a un.",
            "Un habitant a menti : depuis le début de la nuit, son souvenir dit une fausse place pour sa note. La Bascule révèle le démenti dans le carnet. Avant elle, une fausse note ou un signe peuvent vous mettre sur la piste.",
            "Ahès est passée : deux souvenirs ancrés perdent leur perle, et chaque habitant se méfie un peu plus.",
            "La mer se retire : la marée recule de deux crans d'un coup, et l'eau baisse dans le lieu le plus inondé.",
            "Un signe lu sur une carte peut souffler lequel viendra."]),
        new("Le Dernier Glas", [
            "À partir de la troisième nuit de la campagne et de la marée 7, pendant le glas, la table peut tenter le Dernier Glas : composer toutes les notes du fragment, même s'il en manque, en devinant. Les accords n'y comptent pas.",
            "Il ne coûte rien. Juste, la nuit est gagnée. Faux, la mer gagne tout de suite. C'est quitte ou double."]),
        new("Les duos, de 6 à 10 joueurs", [
            "À 6 joueurs et plus, deux joueurs font vivre chaque Sonneur ; s'il y a un nombre impair de joueurs, le dernier joue seul. Il y a donc de 3 à 5 Sonneurs.",
            "Le Pas tient la tablette : il choisit où aller, ce qu'on fouille et ce qu'on ancre. L'Oreille parle aux habitants : c'est elle qui décide à qui l'on parle, qui l'on écoute et qui l'on convainc.",
            "Avec un nombre impair de joueurs, le Sonneur qui joue seul n'a pas d'Oreille, donc pas d'écoute gratuite ; en échange, il décide de tout sans discuter.",
            "Une fois par marée, l'Oreille peut écouter gratuitement un habitant du lieu où se tient le Sonneur en début de marée : sa méfiance baisse d'un cran, sans dépenser de souffle. Cela se joue au tout début du dévoilement.",
            "Les deux joueurs échangent leurs rôles à chaque nouvelle marée, même quand l'eau ne monte pas."]),
        new("Les vœux secrets", [
            "À partir de la deuxième nuit de la campagne, chaque joueur reçoit un vœu, un petit but personnel : faire parler Gwen de son fils, faire sonner l'Appel, gagner sans qu'aucun lieu ne soit englouti…",
            "Quand un vœu est accompli, le conteur l'annonce sans dire lequel. À la fin de la nuit, l'appli dévoile tous les vœux. Un vœu accompli vaut un autocollant d'héritage, à coller au nom du joueur dans la boîte."]),
        new("Les cartes noyées et de braise", [
            "Une carte noyée se révèle à l'eau : passez l'éponge humide, le signe apparaît. Une carte de braise se révèle à la chaleur de la main : posez la paume dessus, l'encre s'efface au-dessus de 31 °C.",
            "Il y a douze signes : la Cloche, la Clé, le Poisson, la Coiffe, le Battoir, l'Ancre, la Mouette, la Lanterne, le Chêne, l'Épi, la Coquille et la Couronne.",
            "Chaque grève fouillée donne une lecture. Touchez « Signes », puis le signe apparu (sans la boîte, celui de votre choix) : l'appli dit, à vous seul, ce qu'il cache cette nuit. La même carte ne dit jamais deux fois la même chose, et ce qu'elle dit est toujours vrai. Ensuite, dites-le à la table ou gardez-le pour vous.",
            "Plus vite : touchez « Lire la carte avec l'appareil photo » et montrez la carte révélée. Un petit code imprimé dans la même encre que le signe apparaît avec lui ; l'appareil le lit lui-même, rien n'est envoyé ni gardé. Si l'appareil photo ne répond pas, touchez le signe à la main."]),
        new("Fin de la nuit", [
            "Vous gagnez en sonnant le fragment, ou par un Dernier Glas juste. Vous perdez si la marée atteint 8.",
            "Une nuit perdue se rejoue (les souvenirs restent les mêmes, la mer, la Bascule et les vœux changent), ou bien la table continue la campagne et laisse le faubourg de la nuit à la mer (voir « La campagne »).",
            "Avec la boîte : une nuit gagnée vaut un autocollant d'héritage sur la carte du faubourg ; une nuit perdue que l'on laisse derrière soi fait passer ce faubourg sur sa face noyée jusqu'à la fin de la campagne. L'appli s'en souvient aussi."]),
        new("Le conteur et l'IA", [
            "Par défaut, un conteur écrit raconte la nuit, sans réseau ni compte. La voix de l'appareil peut le lire à voix haute.",
            "Dans « Conteur IA », vous pouvez brancher le modèle gratuit de votre choix : un ordinateur de la maison avec Ollama ou LM Studio, ou une offre gratuite en ligne compatible OpenAI.",
            "L'IA ne fait que raconter. Les règles, les dés et les souvenirs viennent toujours du jeu, et si l'IA se tait, le conteur écrit reprend."]),
        new("Les téléphones des joueurs", [
            "Les téléphones sont facultatifs : sans eux, la tablette passe de main en main. Avec eux, la tablette reste au centre, pour tous, et chacun garde ses secrets dans sa main.",
            "Sur l'accueil, touchez « Ouvrir la salle des téléphones ». Chaque joueur scanne le code avec l'appareil photo de son téléphone, ou ouvre le jeu, touche « Rejoindre une table » et tape le code de six signes. Il choisit sa place et peut donner son prénom. Rien à installer : le navigateur suffit.",
            "Pendant la nuit, le téléphone affiche à son seul joueur son vœu, ses murmures et le secret des signes qu'il lit (chaque grève fouillée donne une lecture, pour toute la table). Pendant les pas, tous les téléphones choisissent en même temps, avec un sablier commun de 90 secondes ; la tablette fait choisir à tour de rôle ceux qui n'ont pas de téléphone. En duo, les deux téléphones du Sonneur composent le même plan.",
            "Le bouton « Téléphones » de la tablette montre chaque appareil relié : sa place, ce qu'il fait, la qualité du lien. La tablette peut déplacer une place, et reprendre à son compte un vœu, un murmure ou des pas si un téléphone se tait. Un téléphone qui revient retrouve sa place.",
            "Les appareils se parlent directement, sans compte ni serveur payant. Il leur faut internet pour se trouver, et le même Wi-Fi est conseillé."]),
        new("Les coffrets scellés", [
            "La boîte contient cinq coffrets scellés. L'appli dit quand ouvrir chacun : les Noyés à la nuit 2, Ahès à la nuit 3, les Clés à la nuit 5, les Accords à la nuit 8 et le dernier coffret à la nuit 12.",
            "Chaque coffret ajoute ses règles, lues au moment où on l'ouvre : Plonger, l'Air et les Revenants ; la Bascule, le Dernier Glas et les pactes d'Ahès ; les trois clés ; les accords et la Tour d'Ahès ; puis la finale."]),
    ];
}
