namespace KerIs.Domain;

/// <summary>
/// Les nuits 2 à 12 de la campagne. Chaque nuit, Kêr-Is remonte un peu autrement : les mêmes habitants se souviennent d'autres choses,
/// et cinq d'entre eux (sept à la finale) gardent une note du fragment. Quatre souvenirs à note disent leur place ; le cinquième ne la dit pas,
/// elle se déduit. Un habitant qui ment échange sa place avec celui qui ne dit rien : la Bascule révèle le démenti.
/// </summary>
internal static partial class Nuits
{
    // ------------------------------------------------------------------ Outils d'écriture

    private static Souvenir S(int i, string texte) => new(i, texte);
    private static Souvenir N(int i, string texte, Note note, int rang) => new(i, texte, note, rang);
    private static Souvenir L(int i, string texte, string lien) => new(i, texte, lien: lien);

    /// <summary>Les sept lieux de toujours, avec l'eau de départ de la nuit. Dès la nuit 8, la Tour d'Ahès s'y ajoute, tout en haut.</summary>
    private static IReadOnlyList<Lieu> Ville(int port = 1, int ecluse = 1, int quai = 0, int tanneurs = 0, int marche = 0, int cathedrale = 0, bool tour = false)
    {
        var lieux = new List<Lieu>
        {
            new("port", "Le Port", 0, port),
            new("ecluse", "La Grande Écluse", 1, ecluse),
            new("quai", "Le Quai des Pêcheurs", 2, quai),
            new("tanneurs", "Les Tanneurs", 3, tanneurs),
            new("marche", "Le Marché", 4, marche),
            new("cathedrale", "La Cathédrale", 5, cathedrale),
            new("palais", "Le Palais", 6),
        };
        if (tour) lieux.Add(new("tour", "La Tour d'Ahès", 7));
        return lieux;
    }

    private static Habitant Gwen(string lieu, int mefiance, params Souvenir[] s) => new("gwen", "Gwen", "lavandière", lieu, mefiance, s);
    private static Habitant Mael(string lieu, int mefiance, params Souvenir[] s) => new("mael", "Maël", "pêcheur", lieu, mefiance, s);
    private static Habitant Guenole(string lieu, int mefiance, params Souvenir[] s) => new("guenole", "Frère Guénolé", "sonneur de la cathédrale", lieu, mefiance, s);
    private static Habitant Azilis(string lieu, int mefiance, params Souvenir[] s) => new("azilis", "Azilis", "marchande d'épices", lieu, mefiance, s);
    private static Habitant Tanguy(string lieu, int mefiance, params Souvenir[] s) => new("tanguy", "Tanguy", "tanneur", lieu, mefiance, s);
    private static Habitant Gradlon(string lieu, int mefiance, params Souvenir[] s) => new("gradlon", "Le roi Gradlon", "roi de Kêr-Is", lieu, mefiance, s);
    private static Habitant Morgane(string lieu, int mefiance, params Souvenir[] s) => new("morgane", "Morgane", "gardienne de l'écluse", lieu, mefiance, s);
    private static Habitant Ahes(string lieu, int mefiance, params Souvenir[] s) => new("ahes", "Ahès", "fille du roi", lieu, mefiance, s);

    // ------------------------------------------------------------------ Nuit 2

    public static ContenuNuit Nuit2 => new(2, "Nuit 2 · Le bateau de Maël",
        "Le Quai des Pêcheurs. La Marie-Morgane est là, coulée contre le quai, sa voile rouge ondulant sous l'eau comme une algue. " +
        "Maël la regarde sans comprendre. Cette nuit, le coffret des Noyés s'ouvre : on peut descendre dans la ville engloutie, là où la mer garde ce qu'elle prend. " +
        "Mais l'air manque vite, en bas. Très vite…",
        "cathedrale",
        () => Ville(port: 1, ecluse: 0, quai: 1),
        () =>
        [
            Mael("quai", 1,
                S(0, "La Marie-Morgane avait des yeux peints à la proue, pour voir les rochers la nuit."),
                N(1, "Mon père sifflait le Chant de Kêr-Is en recousant les voiles. Il le commençait toujours par un Sol, long comme un horizon.", Note.Sol, 1),
                L(2, "Gwen lavait ma vareuse au port. Elle disait que l'eau de mer ne lave rien, qu'elle garde tout.", "gwen"),
                S(3, "La dernière nuit, mes filets sont remontés pleins de cloches. De toutes petites cloches, vertes de mousse."),
                S(4, "Je cherche mon bateau. Vous ne l'auriez pas vu ?")),
            Gwen("port", 1,
                S(0, "Le lavoir du port avait sept pierres à battre. La mienne était la troisième, celle qui sonne creux."),
                N(1, "Au lavoir, la deuxième note du Chant, on la criait à pleine voix : un Mi, pour couvrir le bruit des battoirs.", Note.Mi, 2),
                S(2, "Yann s'était caché dans la Marie-Morgane le jour où elle a sombré. On l'a retrouvé sur le quai, trempé, qui riait."),
                L(3, "Tanguy me faisait porter ses peaux par son apprenti, un garçon qui ne parlait jamais.", "tanguy"),
                S(4, "J'ai encore du savon sous les ongles. Il ne mousse plus.")),
            Azilis("marche", 2,
                S(0, "Mes bocaux de safran avaient des bouchons de cire rouge. Les enfants les croyaient magiques."),
                L(1, "Maël me rapportait du sel gris de la baie. Il n'a jamais voulu être payé.", "mael"),
                N(2, "Ma mère chantait le Chant en pesant les épices. Au milieu, pile au milieu, il y avait un Ré.", Note.Re, 3),
                S(3, "Le marché a fermé plus tôt, le dernier soir. Le vent sentait le fer."),
                S(4, "Il me reste une pincée de cannelle dans la poche. Sentez.")),
            Tanguy("tanneurs", 2,
                S(0, "Mes cuves étaient alignées comme des cloches renversées. Quand il pleuvait, elles chantaient."),
                N(1, "En tannant, je fredonnais un La du Chant. Je n'ai jamais su à quelle place il tombait.", Note.La, 4),
                L(2, "Morgane m'a appris à lire la marée sur les pierres de l'écluse.", "morgane"),
                S(3, "L'eau est entrée par les égouts avant de passer la digue. Je l'avais dit."),
                S(4, "Mes mains sont brunes de tan jusqu'aux coudes. Pour toujours.")),
            Morgane("ecluse", 1,
                S(0, "Les portes de l'écluse grinçaient en mi bémol. Je les huilais pour qu'elles chantent juste."),
                S(1, "J'ai vu couler la Marie-Morgane du haut de l'écluse. La voile rouge est restée longtemps à la surface."),
                N(2, "Le Chant finit sur un Sol, comme il a commencé. La mer revient toujours d'où elle est partie.", Note.Sol, 5),
                L(3, "Frère Guénolé sonnait les heures pour moi. Sans ses cloches, je ne savais jamais quand ouvrir.", "guenole"),
                S(4, "Quelqu'un a mis une algue dans la serrure, cette nuit-là. Une algue violette.")),
            Guenole("cathedrale", 2,
                S(0, "Les cloches de la cathédrale ont chacune un prénom. Je les baptisais avec de l'eau de mer."),
                L(1, "Maël venait faire bénir son bateau à chaque printemps. Il donnait toujours un poisson pour les pauvres.", "mael"),
                S(2, "Sous la cathédrale, il y a une crypte. Elle a été la première à se remplir."),
                S(3, "J'ai prié pour les noyés toute la nuit. Je ne savais pas encore que j'en serais."),
                S(4, "Ma corde de sonneur est restée dans mes mains. Je la tiens encore.")),
            Gradlon("palais", 3,
                S(0, "Mon palais avait cent fenêtres. Toutes regardaient la mer."),
                L(1, "Azilis vendait les épices de la cour. Elle connaissait chaque secret de cuisine du palais.", "azilis"),
                S(2, "J'ai offert la Marie-Morgane au père de Maël, pour avoir sauvé ma fille d'une vague."),
                S(3, "Les noyés ne pourrissent pas, à Kêr-Is. Ils attendent."),
                S(4, "Ma fille plongeait plus loin que tous les pêcheurs du port. Elle revenait avec des perles.")),
        ],
        [
            new("gwen", "tanguy", "Gwen a menti pour garder la voix du lavoir : son Mi n'est pas la deuxième note, c'est la quatrième. Le La de Tanguy vient juste après le premier Sol."),
            new("azilis", "tanguy", "Azilis a menti : le Ré de sa mère n'est pas au milieu, il vient juste avant le dernier Sol. Le La de Tanguy prend le milieu."),
        ],
        [
            "La voile rouge de la Marie-Morgane flotte encore sous le quai, entre deux eaux.",
            "Les noyés de Kêr-Is n'oublient rien : ce que la mer prend, elle le garde au fond.",
            "En bas, dans la ville engloutie, les lampes brûlent encore. Elles brûlent l'air.",
            "Les filets de Maël sont remontés pleins de petites cloches vertes.",
        ],
        [
            new("confie:gwen:2", "Faire raconter à Gwen comment Yann s'est caché dans la Marie-Morgane."),
            new("confie:mael:3", "Faire dire à Maël ce qu'il a remonté dans ses filets la dernière nuit."),
        ],
        Faubourg: "quai");

    // ------------------------------------------------------------------ Nuit 3

    public static ContenuNuit Nuit3 => new(3, "Nuit 3 · La robe violette",
        "Cette nuit, quelque chose a changé. Une odeur de violette flotte dans les rues. Gwen dit l'avoir vue, une femme en robe violette, qui marchait sur l'eau. " +
        "Le coffret d'Ahès s'ouvre : la nuit aura son retournement, la marée 7 son Dernier Glas… et Ahès se souviendra de ceux qui gardent leurs murmures pour eux.",
        "cathedrale",
        () => Ville(port: 1, ecluse: 1),
        () =>
        [
            Azilis("marche", 1,
                S(0, "Elle venait acheter de la violette confite, toujours la même, toujours à minuit."),
                N(1, "Ma grand-mère disait : le Chant s'ouvre sur un La, comme on ouvre une porte qui grince.", Note.La, 1),
                L(2, "Guénolé m'a interdit de lui vendre quoi que ce soit. Il n'a jamais dit pourquoi.", "guenole"),
                S(3, "Elle payait avec des perles. De vraies perles, encore mouillées."),
                S(4, "J'ai gardé une de ses perles. Je ne sais plus où.")),
            Guenole("cathedrale", 2,
                S(0, "Elle venait à la messe, au fond, sans jamais s'agenouiller."),
                L(1, "Le roi m'a demandé de la surveiller. Je l'ai fait. Mal.", "gradlon"),
                N(2, "La deuxième note du Chant est un Fa. Je la donnais à la cloche de bronze, la plus triste.", Note.Fa, 2),
                S(3, "Sa robe ne mouillait jamais. Même sous la pluie."),
                S(4, "Elle m'a demandé un jour si les cloches pouvaient se noyer.")),
            Gradlon("palais", 3,
                S(0, "Ma fille avait une robe violette, cousue de fils d'argent. Sa mère l'avait portée avant elle."),
                N(1, "Le soir, elle me chantait le Chant de Kêr-Is. Elle s'arrêtait toujours sur un Do, au même endroit.", Note.Do, 3),
                L(2, "Morgane l'a vue rôder près des portes. Elle me l'a dit trop tard.", "morgane"),
                S(3, "Je lui ai tout donné, sauf la clé. Elle ne voulait que la clé."),
                S(4, "Elle n'est pas morte, vous savez. Elle nage.")),
            Gwen("port", 1,
                S(0, "Ce soir-là, l'eau du lavoir était tiède. Tiède comme un bain."),
                S(1, "Une femme en violet m'a demandé si je connaissais le Chant. J'ai dit oui. J'aurais dû me taire."),
                N(2, "La quatrième note, c'est un Ré. Ma mère la tapait du battoir, deux fois, pour qu'on ne l'oublie pas.", Note.Re, 4),
                L(3, "Azilis lui vendait des violettes. Tout le monde le savait au marché.", "azilis"),
                S(4, "Elle marchait sur l'eau. Je le jure.")),
            Morgane("ecluse", 1,
                S(0, "La serrure de la grande porte était en bronze. Elle avait la forme d'une fleur."),
                L(1, "Maël m'a vue pleurer, ce soir-là. Il ne l'a dit à personne.", "mael"),
                N(2, "Le Chant se ferme sur un Mi. Un Mi tout clair, comme l'eau quand elle se calme.", Note.Mi, 5),
                S(3, "Elle m'a offert une bague contre une heure de garde. J'ai refusé. Une fois."),
                S(4, "Les portes se sont ouvertes de l'intérieur. De l'intérieur…")),
            Mael("quai", 0,
                S(0, "J'ai vu une barque sans rameur traverser la baie, cette nuit-là."),
                L(1, "Tanguy avait tanné une ceinture violette. Il ne voulait pas dire pour qui.", "tanguy"),
                S(2, "Les poissons tournaient en rond autour de l'écluse, comme s'ils attendaient."),
                S(3, "Elle m'a souri depuis l'eau. Je n'ai rien dit à personne."),
                S(4, "Ça sent la violette, ici. Vous sentez ?")),
            Tanguy("tanneurs", 2,
                S(0, "On m'a commandé une ceinture de cuir violet, avec une poche secrète."),
                L(1, "Gwen a lavé la robe violette une fois. Elle dit que l'eau est devenue froide d'un coup.", "gwen"),
                S(2, "La commande était signée d'un seul mot : Ahès."),
                S(3, "J'ai cousu la poche à la taille d'une clé. Je n'ai pas posé de question."),
                S(4, "Je n'aurais pas dû la coudre. Je le sais, maintenant.")),
        ],
        [
            new("guenole", "gradlon", "Frère Guénolé a menti pour couvrir le roi : son Fa n'est pas la deuxième note, c'est la troisième. Le Do du roi vient juste après le La."),
            new("gwen", "gradlon", "Gwen a menti, par peur de la femme en violet : son Ré n'est pas la quatrième note, c'est la troisième. Le Do du roi est la quatrième."),
        ],
        [
            "Une femme en robe violette achète des violettes confites, toujours à minuit.",
            "Ahès n'est pas morte. Elle nage, dit le roi.",
            "Les portes de l'écluse se sont ouvertes de l'intérieur.",
            "Tanguy a cousu une poche secrète à la taille d'une clé.",
        ],
        [
            new("confie:tanguy:2", "Faire avouer à Tanguy qui avait signé la commande de la ceinture."),
            new("confie:morgane:4", "Faire dire à Morgane comment les portes se sont ouvertes."),
        ],
        Faubourg: "ecluse");

    // ------------------------------------------------------------------ Nuit 4

    public static ContenuNuit Nuit4 => new(4, "Nuit 4 · Le marché des épices",
        "Jour de foire, à Kêr-Is, il y a mille ans. Cette nuit, le marché remonte avec ses étals, ses lanternes de papier, son odeur de poivre et de pain chaud. " +
        "Azilis crie les prix comme si de rien n'était. Mais la mer a déjà mouillé les pavés du marché… et elle a faim.",
        "cathedrale",
        () => Ville(port: 1, ecluse: 0, marche: 1),
        () =>
        [
            Azilis("marche", 1,
                S(0, "Le safran se vendait au grain. Un grain contre une poule."),
                N(1, "Les crieurs du marché lançaient le Chant à l'ouverture. Il partait d'un Do, bas, qui faisait trembler les étals.", Note.Do, 1),
                L(2, "Tanguy me vendait des sacs de cuir pour le poivre. Il les fermait avec un nœud que personne ne savait défaire.", "tanguy"),
                S(3, "Un marchand d'Orient m'a dit que la mer, chez lui, avait mangé une ville aussi."),
                S(4, "La balance penche toute seule, ce soir. Vers la mer.")),
            Tanguy("tanneurs", 2,
                S(0, "Les jours de foire, je vendais des bourses à double fond. Les voleurs les achetaient pour eux-mêmes."),
                L(1, "Gwen comptait mieux que les changeurs. Elle me faisait mes comptes contre un savon.", "gwen"),
                N(2, "La deuxième note, c'était un Mi. On la tapait sur les cuves, tous ensemble, pour lancer la foire.", Note.Mi, 2),
                S(3, "Un jongleur a fait tomber trois oranges dans ma cuve. Elles y sont peut-être encore."),
                S(4, "J'ai oublié de fermer ma boutique. Vous croyez que quelqu'un l'a fait ?")),
            Mael("quai", 1,
                S(0, "Je vendais mes harengs à la criée, avant l'aube. Ils brillaient comme des pièces."),
                N(1, "Au marché, on chantait le Chant pour faire monter les prix. Moi je ne gardais qu'un Sol, et je ne savais jamais où le mettre.", Note.Sol, 3),
                L(2, "Azilis me payait en clous de girofle. Ma femme les plantait dans les oranges.", "azilis"),
                S(3, "Une mouette m'a volé un hareng, et l'a lâché sur le roi. Tout le marché a ri."),
                S(4, "Mes paniers sont vides. Pourquoi sont-ils vides ?")),
            Gwen("port", 1,
                S(0, "Le jour de la foire, je lavais les nappes du palais. Elles sentaient le vin."),
                L(1, "Morgane ouvrait l'écluse pour les bateaux de la foire. Elle les comptait tous.", "morgane"),
                S(2, "Yann m'a perdu au marché. On l'a retrouvé chez Azilis, la bouche pleine de miel."),
                N(3, "Quand la foire finissait, on chantait la quatrième note plus fort que les autres : un Mi, comme un rire.", Note.Mi, 4),
                S(4, "J'avais acheté un ruban bleu. Je ne l'ai jamais porté.")),
            Guenole("cathedrale", 2,
                S(0, "La cloche du marché s'appelait Jeanne. Elle sonnait l'ouverture et la fermeture."),
                S(1, "Je bénissais les balances, pour qu'elles ne mentent pas. Elles mentaient quand même."),
                N(2, "La foire se fermait sur la dernière note du Chant : un Do, que Jeanne donnait toute seule.", Note.Do, 5),
                L(3, "Le roi venait au marché déguisé. Tout le monde le reconnaissait, et faisait semblant de rien.", "gradlon"),
                S(4, "Jeanne s'est tue la deuxième. Après Marie.")),
            Gradlon("palais", 2,
                S(0, "J'aimais le pain du marché plus que celui du palais. Il avait le goût du sel."),
                L(1, "Maël m'a reconnu sous mon déguisement. Il m'a vendu un hareng au prix du roi.", "mael"),
                S(2, "J'ai acheté un miroir à un marchand d'Orient. Ma fille s'y regardait des heures."),
                S(3, "Le jour de la foire, la digue a craqué. Une petite fissure. J'ai ordonné qu'on n'en parle pas."),
                S(4, "La fissure… je n'aurais pas dû la cacher.")),
            Morgane("ecluse", 1,
                S(0, "Les jours de foire, quarante bateaux passaient l'écluse. Je connaissais chaque capitaine."),
                S(1, "Un capitaine m'a offert un perroquet. Il disait trois mots : marée, marée, marée."),
                L(2, "Guénolé faisait sonner Jeanne pour me dire de fermer. Je fermais toujours un peu après.", "guenole"),
                S(3, "La fissure de la digue, je l'ai vue. Le roi m'a dit de me taire."),
                S(4, "Le perroquet s'est envolé vers le large. Il savait.")),
        ],
        [
            new("tanguy", "mael", "Tanguy a menti pour l'honneur des tanneurs : son Mi n'est pas la deuxième note, c'est la troisième. Le Sol de Maël vient juste après le premier Do."),
            new("gwen", "mael", "Gwen a menti : son Mi n'est pas la quatrième note, c'est la troisième. Le Sol de Maël vient juste avant le dernier Do."),
        ],
        [
            "Il y a une fissure dans la digue. Le roi a ordonné qu'on n'en parle pas.",
            "Un perroquet de la foire répétait : marée, marée, marée.",
            "La cloche du marché s'appelait Jeanne. Elle s'est tue après Marie.",
            "La balance d'Azilis penche toute seule, vers la mer.",
        ],
        [
            new("confie:gradlon:3", "Faire avouer au roi Gradlon ce qu'il a caché le jour de la foire."),
            new("confie:gwen:2", "Faire raconter à Gwen où Yann s'était perdu au marché."),
        ],
        Faubourg: "marche");

    // ------------------------------------------------------------------ Nuit 5

    public static ContenuNuit Nuit5 => new(5, "Nuit 5 · La clé d'or",
        "On l'appelait la clé d'or, mais elle était trois. Une pour l'écluse, une pour les portes, une pour voir à travers le temps. " +
        "Cette nuit, le coffret des Clés s'ouvre : trois clés de laiton, posées sur le velours. Chacune ne tournera qu'une fois. Choisissez bien où…",
        "cathedrale",
        () => Ville(port: 1, ecluse: 1, quai: 1),
        () =>
        [
            Gradlon("palais", 2,
                S(0, "Mon père m'a passé la clé au cou le jour de mes douze ans. Elle pesait plus lourd que la couronne."),
                N(1, "Le forgeron de la clé chantait en battant l'or. Il commençait le Chant par un Ré, à chaque coup de marteau.", Note.Re, 1),
                L(2, "Morgane connaît le chant des portes. Sans elle, la clé n'est qu'un bijou.", "morgane"),
                S(3, "Je dormais avec la clé. Une nuit, elle était tiède, comme si quelqu'un l'avait tenue."),
                S(4, "Ce n'est pas elle qui l'a prise. C'est moi qui l'ai donnée. Je crois.")),
            Morgane("ecluse", 2,
                S(0, "La serrure de l'écluse a trois dents. La clé d'or en a quatre. La quatrième ne sert à rien. Ou à autre chose."),
                N(1, "Le chant des portes, c'est le début du Chant : après le Ré, un Fa, et les portes s'entrouvrent.", Note.Fa, 2),
                S(2, "Il y a une petite porte, sous l'écluse, que personne n'a jamais ouverte."),
                L(3, "Tanguy a fait un étui pour la clé. Il en a fait deux, je crois.", "tanguy"),
                S(4, "J'ai entendu tourner la clé. Trois tours. Je n'ai pas bougé.")),
            Tanguy("tanneurs", 2,
                S(0, "L'étui de la clé était en peau de phoque, doublé de soie."),
                L(1, "Gwen a trouvé un étui vide dans le lavoir, après la tempête.", "gwen"),
                N(2, "Pile au milieu du Chant, il y a un La. Mon père le sifflait en cousant les étuis.", Note.La, 3),
                S(3, "J'ai fait deux étuis. Le roi en a commandé un. L'autre… on me l'a commandé en violet."),
                S(4, "Je ne me souviens plus de la couleur du premier. C'est bête.")),
            Guenole("cathedrale", 2,
                S(0, "La clé d'or a été bénie dans ma cathédrale. J'avais peur de la toucher."),
                N(1, "Pendant la bénédiction, j'ai fait sonner un Do du Chant, sans savoir quelle place il avait. Le roi a pleuré.", Note.Do, 4),
                L(2, "Azilis a vendu de l'encens pour la bénédiction. Elle en a gardé un peu, je crois.", "azilis"),
                S(3, "La crypte a une serrure en forme de clé. Personne ne sait ce qu'elle garde."),
                S(4, "Une clé n'ouvre jamais qu'une porte. Mais elle en ferme toujours une autre.")),
            Mael("quai", 1,
                S(0, "J'ai vu un éclat d'or au fond du port, la nuit de la tempête."),
                L(1, "Le roi m'a fait plonger trois fois pour chercher quelque chose. Il n'a jamais dit quoi.", "gradlon"),
                S(2, "Je suis descendu jusqu'aux pierres de la digue. Elles portent des noms gravés."),
                N(3, "En plongeant, j'entendais le Chant sous l'eau. Il finissait sur un Ré, grave, comme une porte qui se ferme.", Note.Re, 5),
                S(4, "La clé est au fond. Je l'ai vue. Je ne l'ai pas prise.")),
            Gwen("port", 1,
                S(0, "Après la tempête, j'ai trouvé un étui de cuir vide dans le lavoir."),
                L(1, "Maël plongeait pour le roi, la nuit. Il revenait les lèvres bleues.", "mael"),
                S(2, "Yann voulait une clé pour jouer. Je lui ai donné celle du lavoir. Il ne l'a jamais rendue."),
                S(3, "L'étui sentait la violette."),
                S(4, "Les clés ne rouillent pas, sous l'eau. C'est la mer qui le dit.")),
            Azilis("marche", 1,
                S(0, "J'ai vendu l'encens de la bénédiction. Il venait de très loin, d'un pays sans mer."),
                L(1, "Frère Guénolé m'a confié un petit coffret, la veille. Je ne l'ai pas ouvert.", "guenole"),
                S(2, "Le coffret de Guénolé est sous mon étal. Il fait tic, tic, comme une horloge."),
                S(3, "Le dernier soir, quelqu'un a payé de l'encens avec une clé de bronze."),
                S(4, "J'ai une clé de bronze dans la poche. Je ne sais plus d'où elle vient.")),
        ],
        [
            new("morgane", "guenole", "Morgane a menti pour garder le chant des portes : son Fa n'est pas la deuxième note, c'est la quatrième. Le Do de Guénolé vient juste après le premier Ré."),
            new("tanguy", "guenole", "Tanguy a menti pour couvrir sa commande violette : son La n'est pas au milieu, il vient juste avant le dernier Ré. Le Do de Guénolé prend le milieu."),
        ],
        [
            "La clé d'or a quatre dents, et la serrure de l'écluse trois. La quatrième ouvre autre chose.",
            "Tanguy a fait deux étuis pour la clé. Le second était violet.",
            "Maël a vu la clé au fond du port. Il ne l'a pas prise.",
            "Sous l'écluse, il y a une petite porte que personne n'a jamais ouverte.",
        ],
        [
            new("confie:gradlon:4", "Faire dire au roi Gradlon ce qu'il croit vraiment de la nuit de la clé."),
            new("confie:mael:4", "Faire dire à Maël où se trouve la clé d'or."),
        ],
        Faubourg: "ecluse");

    // ------------------------------------------------------------------ Nuit 6

    public static ContenuNuit Nuit6 => new(6, "Nuit 6 · Les cuves de Tanguy",
        "Rue des Tanneurs. L'eau monte par les égouts, noire, brillante, et les grandes cuves de tan débordent. Tanguy l'avait dit, mille ans plus tôt : la mer viendrait par en dessous. " +
        "Personne ne l'a cru. Cette nuit, il recommence à le dire… et il faudra l'écouter.",
        "cathedrale",
        () => Ville(port: 1, ecluse: 0, tanneurs: 1),
        () =>
        [
            Tanguy("tanneurs", 1,
                S(0, "Mes cuves avaient des noms de saints. Saint Corentin était la plus profonde."),
                N(1, "Les tanneurs lançaient le Chant en tournant les peaux. Il partait d'un Mi, aigre comme le tan.", Note.Mi, 1),
                L(2, "Azilis me vendait l'écorce de chêne pour le tan. Elle trichait sur le poids, et je le savais.", "azilis"),
                S(3, "J'ai vu l'eau remonter dans Saint Corentin, trois jours avant. Salée. Elle était salée."),
                S(4, "J'ai écrit une lettre au roi. Je ne sais pas s'il l'a lue.")),
            Gwen("port", 2,
                S(0, "Les peaux de Tanguy puaient tellement que je les lavais en aval, loin des draps du palais."),
                N(1, "Au lavoir, la deuxième note du Chant était un La. On la chantait pour se donner du courage dans l'eau froide.", Note.La, 2),
                L(2, "Morgane m'a dit que la mer cherchait toujours le chemin le plus bas.", "morgane"),
                S(3, "L'eau du lavoir est devenue salée, une semaine avant. J'ai cru que c'étaient mes larmes."),
                S(4, "Yann jouait dans les égouts avec les rats. Je lui ai interdit. Il y allait quand même.")),
            Azilis("marche", 2,
                S(0, "L'écorce de chêne, je l'achetais aux charbonniers de la forêt. Ils ne voyaient jamais la mer."),
                L(1, "Tanguy m'a montré l'eau salée dans sa cuve. Je lui ai ri au nez.", "tanguy"),
                N(2, "Le Si du Chant, ma grand-mère le gardait pour elle. Elle ne m'a jamais dit où il allait.", Note.Si, 3),
                S(3, "Après, j'ai senti le sel dans le poivre. J'ai jeté tout le sac."),
                S(4, "J'aurais dû le croire. Tanguy n'a jamais menti de sa vie.")),
            Gradlon("palais", 3,
                S(0, "On m'écrivait cent lettres par jour. Je n'en lisais que dix."),
                S(1, "La lettre du tanneur sentait si fort que mon secrétaire l'a jetée au feu."),
                N(2, "Ma mère me chantait le Chant pour m'endormir. Avant la dernière note, elle posait un La, tout bas.", Note.La, 4),
                L(3, "Guénolé m'a dit que les égouts étaient l'affaire des tanneurs, pas des rois.", "guenole"),
                S(4, "Si j'avais lu cette lettre… Non. N'y pensons pas.")),
            Morgane("ecluse", 1,
                S(0, "Les égouts de la ville se vident par une grille, sous mon écluse."),
                S(1, "Quelqu'un a scié la grille. J'ai trouvé les barreaux par terre, propres comme des os."),
                N(2, "Le Chant finit sur un Mi, un Mi tout mince, comme un filet d'eau qui passe sous une porte.", Note.Mi, 5),
                L(3, "Maël a vu une barque passer sous la grille, une nuit. Il ne l'a dit qu'à moi.", "mael"),
                S(4, "La grille sciée… c'était une porte ouverte pour la mer.")),
            Guenole("cathedrale", 2,
                S(0, "La rue des Tanneurs était la seule où les cloches ne s'entendaient pas. Trop de vapeur."),
                L(1, "Gwen venait se confesser chaque samedi. Elle avouait toujours la même chose : ses mots contre Tanguy.", "gwen"),
                S(2, "J'ai dit au roi que les égouts n'étaient pas son affaire. Que Dieu me pardonne."),
                S(3, "La crypte a pris l'eau par le sol, pas par la porte."),
                S(4, "J'entends goutter, sous l'autel. Encore.")),
            Mael("quai", 0,
                S(0, "Je réparais mes filets avec du fil de tanneur. Il ne pourrissait jamais."),
                L(1, "Tanguy me donnait les chutes de cuir pour mes bottes. Elles sentaient, mais elles tenaient.", "tanguy"),
                S(2, "J'ai vu une barque passer sous la grille de l'écluse, sans lumière, à marée basse."),
                S(3, "Dans la barque, il y avait quelqu'un qui chantait. Une voix de femme."),
                S(4, "Les égouts chantent, maintenant. Écoutez.")),
        ],
        [
            new("gwen", "azilis", "Gwen a menti pour ne pas donner raison à Tanguy : son La n'est pas la deuxième note, c'est la troisième. Le Si d'Azilis vient juste après le premier Mi."),
            new("gradlon", "azilis", "Le roi a menti, par orgueil : son La ne vient pas avant la dernière note, il est au milieu. Le Si d'Azilis vient juste avant le dernier Mi."),
        ],
        [
            "Trois jours avant la tempête, l'eau des cuves de Tanguy était salée.",
            "Quelqu'un a scié la grille des égouts, sous l'écluse.",
            "La lettre du tanneur au roi a fini au feu.",
            "Une barque sans lumière est passée sous la grille, à marée basse. Une femme y chantait.",
        ],
        [
            new("confie:gradlon:1", "Faire avouer au roi Gradlon ce qu'est devenue la lettre de Tanguy."),
            new("confie:morgane:1", "Faire raconter à Morgane ce qu'elle a trouvé sous son écluse."),
        ],
        Faubourg: "tanneurs");

    // ------------------------------------------------------------------ Nuit 7

    public static ContenuNuit Nuit7 => new(7, "Nuit 7 · Les vêpres de Guénolé",
        "La cathédrale. Frère Guénolé sonne les vêpres, comme chaque soir depuis mille ans… mais cette fois, une cloche ne répond pas. Marie, la grande cloche, s'est tue. " +
        "Et dans le silence qu'elle laisse, la mer monte vers la colline. Jamais elle n'était venue si haut si tôt.",
        "palais",
        () => Ville(port: 1, ecluse: 1, cathedrale: 1),
        () =>
        [
            Guenole("cathedrale", 1,
                S(0, "Je suis arrivé à Kêr-Is pieds nus, avec une cloche sur le dos. Une toute petite cloche."),
                N(1, "Les vêpres s'ouvraient sur le Chant. Première note : un Sol, que Marie donnait seule, pour réveiller la ville.", Note.Sol, 1),
                L(2, "Morgane montait au clocher, parfois, pour voir la mer d'en haut. Elle disait qu'elle respirait mieux.", "morgane"),
                S(3, "Marie avait une fêlure. Je l'avais cachée à tout le monde. Une cloche fêlée, c'est un mauvais présage."),
                S(4, "J'ai prévenu le roi. Trois fois. La troisième, il m'a chassé.")),
            Mael("quai", 1,
                S(0, "J'étais enfant de chœur. On m'a renvoyé : je sentais trop le poisson."),
                N(1, "La deuxième note des vêpres, c'était un Do. Je la chantais faux, exprès, pour faire rire Gwen.", Note.Do, 2),
                L(2, "Frère Guénolé m'a appris à nager. Il disait qu'un moine doit savoir marcher sur l'eau, ou au moins nager dessous.", "guenole"),
                S(3, "Du large, la nuit, on voyait la cathédrale briller comme un phare."),
                S(4, "Les cloches me suivent sous l'eau. Je les entends quand je dors.")),
            Morgane("ecluse", 2,
                S(0, "Du haut du clocher, on voit les sept tours d'un seul coup d'œil. Et la mer derrière."),
                N(1, "Au milieu des vêpres, Guénolé faisait sonner un Ré. Juste au milieu. Je fermais l'écluse à ce moment-là.", Note.Re, 3),
                S(2, "Une nuit, au clocher, j'ai vu une femme sur la digue. Elle parlait à la mer."),
                L(3, "Azilis vendait les cierges des vêpres. Elle mettait de la cannelle dedans, pour l'odeur.", "azilis"),
                S(4, "Les cloches ne sonnaient plus, la dernière nuit. Je n'ai pas su quand fermer.")),
            Azilis("marche", 2,
                S(0, "Mes cierges à la cannelle, Guénolé les détestait. Il les allumait quand même."),
                L(1, "Le roi achetait un cierge chaque soir, pour sa fille. Le même, au même prix.", "gradlon"),
                N(2, "Il y a un Fa, dans le Chant des vêpres. Je ne sais pas où il tombe. Je m'endormais toujours avant.", Note.Fa, 4),
                S(3, "Le dernier soir, les cierges ne voulaient pas brûler. Trop d'humidité. Ou autre chose."),
                S(4, "J'ai encore de la cire sur les doigts.")),
            Gwen("port", 1,
                S(0, "Je lavais les aubes des enfants de chœur. Celle de Maël, je la lavais deux fois."),
                L(1, "Tanguy avait fait la corde de Marie, en cuir tressé. Il disait qu'elle durerait mille ans.", "tanguy"),
                S(2, "Yann voulait être enfant de chœur. Pour sonner les cloches, pas pour prier."),
                N(3, "Les vêpres finissaient sur un Sol, le même que le premier. On disait : la journée se referme sur elle-même.", Note.Sol, 5),
                S(4, "La corde de Marie a cassé. Mille ans… elle a tenu mille ans.")),
            Tanguy("tanneurs", 2,
                S(0, "La corde de Marie, je l'ai tressée en trois jours et trois nuits, sans dormir."),
                L(1, "Guénolé m'a payé en prières. J'aurais préféré en pièces.", "guenole"),
                S(2, "Quelqu'un est venu me demander de couper la corde. Une femme. J'ai refusé."),
                S(3, "Le lendemain, ma meilleure lame avait disparu."),
                S(4, "La corde n'a pas cassé. On l'a coupée. Je connais mon cuir.")),
            Gradlon("palais", 3,
                S(0, "Guénolé m'a sauvé la vie, enfant. Il m'a sorti d'une vague, sur la grève."),
                L(1, "Maël a vu Guénolé marcher sur l'eau. Il le jure encore.", "mael"),
                S(2, "Guénolé m'a dit : la mer prendra la ville si ta fille garde la clé. Je l'ai chassé."),
                S(3, "Après, je l'ai fait chercher partout. Il était au clocher, il sonnait déjà."),
                S(4, "Mon vieil ami… il avait raison sur tout.")),
        ],
        [
            new("mael", "azilis", "Maël a menti pour la blague : son Do n'est pas la deuxième note, c'est la quatrième. Le Fa d'Azilis vient juste après le premier Sol."),
            new("morgane", "azilis", "Morgane a menti pour ne pas avouer qu'elle ne fermait jamais à l'heure : son Ré n'est pas au milieu, il vient juste avant le dernier Sol. Le Fa d'Azilis prend le milieu."),
        ],
        [
            "Marie, la grande cloche, avait une fêlure que Guénolé cachait.",
            "La corde de Marie n'a pas cassé : on l'a coupée.",
            "Une femme est venue chez Tanguy demander qu'on coupe la corde.",
            "Guénolé avait prévenu le roi, trois fois.",
        ],
        [
            new("confie:tanguy:4", "Faire dire à Tanguy ce qui est vraiment arrivé à la corde de Marie."),
            new("confie:gradlon:2", "Faire avouer au roi ce que Guénolé lui avait prédit."),
        ],
        Faubourg: "cathedrale");
}
