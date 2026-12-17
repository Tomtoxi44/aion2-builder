<img src="src/Aion2Builder.App/Assets/logo.png" width="96" alt="Logo Aion 2 Builder">

# Aion 2 Builder

[Télécharger](https://aion2-todo-7275.azurewebsites.net/api/downloads/builder/file) · [Versions](https://github.com/Tomtoxi44/aion2-builder/releases) · [Confidentialité](#confidentialité-privacy-policy) · [Signature du code](#code-signing-policy) · [Licence MIT](LICENSE) · outil non officiel, non affilié à NCSOFT

Application locale (.NET 10) qui importe ton personnage AION 2 depuis le site officiel et te dit, **pour ta classe et
en vue JcE (PvE) ou JcJ (PvP)** :

- ce qui est optimisé ou non dans ta répartition de stats (ex. « trop de Défense, pas assez de PV »),
- quelle pièce aller chercher **au palier suivant** (on ne saute pas directement au dernier stuff), pièce la plus faible d'abord,
- quoi enchanter et quoi ne plus enchanter (pièces de transition),
- quelles **gravures d'âme** et pierres revoir pièce par pièce (lien d'âme, options inutiles, pierres à changer), et dans quel ordre,
- quelle espèce de **familiers** farmer en premier (collection lue par le Pet Meter, via Aion 2 Todo),
- quelles compétences monter, équiper, ou arrêter de monter,
- **deux builds par classe, côte à côte** : celui des joueurs (guides et joueurs observés) et un build **conçu** à partir
  des seules données des sorts, chacun avec sa rotation et sa façon de jouer ; tu choisis lequel guide les conseils,
- quelles cases **Daevanion** ouvrir et dans quel ordre (chemins compris), par réserve de points (plateaux communs, Ariel en JcE, Azphel en JcJ),
- un plan d'action classé par **rentabilité** (gain attendu / ressources dépensées).

Deux interfaces partagent le même moteur :

| Projet | Rôle |
|---|---|
| `src/Aion2Builder.Core` | Import du site officiel, données de jeu, moteur de conseils |
| `src/Aion2Builder.Cli` | Ligne de commande |
| `src/Aion2Builder.App` | Interface graphique Avalonia (écrite en C#, sans XAML) |

## Lancer l'application (Windows)

1. Double-clique sur **`publier.cmd`** : il crée `publish\Aion2Builder.exe` (un seul fichier, environ 30 Mo).
2. Double-clique sur **`publish\Aion2Builder.exe`** (ou sur un raccourci vers lui sur le bureau).

Après une mise à jour du code, ferme l'application et relance `publier.cmd`. L'exe utilise le runtime .NET 10
(installé avec le SDK). Si Windows refuse de le lancer (« Une stratégie de contrôle d'application a bloqué ce
fichier »), c'est Smart App Control : voir la dernière section.

### Sur un PC sans le projet (mise à jour automatique)

À chaque push sur `main`, GitHub compile un exe autonome (pas de .NET à installer), numéroté `v1.1.<n>`, le publie
dans les [versions GitHub](https://github.com/Tomtoxi44/aion2-builder/releases) et le dépose sur Aion 2 Todo.

1. Télécharge-le une fois (dernière version GitHub, ou <https://aion2-todo-7275.azurewebsites.net/api/downloads/builder/file>)
   et range-le dans un dossier à toi (pas dans `Program Files` : l'application doit pouvoir remplacer son exe).
2. Au lancement puis toutes les 6 h, l'application regarde s'il existe une version plus récente. Par défaut, une
   version trouvée au lancement s'installe toute seule (téléchargée, empreinte vérifiée, exe remplacé, application
   relancée) ; décoche **Aide → Installer toute seule au lancement** pour garder le bouton « ⬆ v1.1.n disponible » en
   haut à droite et choisir le moment. « Aide → Vérifier les mises à jour » le fait à la demande. La version en cours
   est affichée en bas à droite.

**Installeur Builder + Pet Meter** : <https://github.com/Tomtoxi44/aion2-builder/releases/latest/download/Aion2-Setup.exe>
installe les deux applis d'un coup pour toi seul (sans droits administrateur, dans `%LOCALAPPDATA%\Programs\Aion2`),
avec leurs raccourcis du menu Démarrer, et prévient si Npcap manque (le Pet Meter en a besoin). Il est reconstruit après
chaque version ; les deux applis se mettent ensuite à jour seules. La désinstallation (Paramètres Windows → Applications)
retire les programmes et les raccourcis, jamais tes données.

**Signaler un bug** : **Aide → Signaler un bug…**. Ta description part avec la version, Windows, tes réglages
d'affichage et la fin du journal d'erreurs du Builder (`%APPDATA%\Aion2Builder\journal.log`, les erreurs seulement),
sans les noms des persos ni ton nom Windows ; avec une clé Aion 2 Todo, vers le site (gardé 90 jours, lu seulement par
le mainteneur), sinon une copie est gardée dans `%APPDATA%\Aion2Builder\rapports`.

Une compilation locale (`publier.cmd`) porte la version « build locale » et ne propose pas de mise à jour. Les exe
publiés ne sont pas signés : Windows peut afficher « éditeur inconnu » au premier lancement (clic droit → Propriétés →
« Débloquer », ou « Exécuter quand même »), et Smart App Control les bloque. Les mises à jour faites depuis l'application
n'affichent pas cet avertissement.

## Utilisation en ligne de commande

```bash
dotnet run --project src/Aion2Builder.Cli -- advise Lyra --server Azphel --region eu --mode both
```

Commandes du CLI :

| Commande | Effet |
|---|---|
| `servers [texte] [--region eu] [--refresh]` | Liste des serveurs de la région par race, filtrable (« servers az ») |
| `search <nom> [--server S] [--region eu]` | Cherche un personnage |
| `import <nom> --server S [--raw <dossier>]` | Importe et enregistre (et garde les réponses brutes si `--raw`) |
| `import-raw <dossier>` | Réimporte des réponses brutes sauvegardées (diagnostic) |
| `advise <nom ou fichier.json> [--mode pve\|pvp\|both] [--refresh] [--json]` | Analyse et conseils, avec la rotation du build suivi |
| `advise <nom> --build joueurs\|concu` | Choisit le build qui guide les conseils (gardé par personnage) |
| `advise <nom> --md <fichier.md>` | Écrit le rapport en Markdown (à garder ou partager) |
| `simulate <nom> [--daevanion next\|respec\|route] [--n 20] [--skills] [--build joueurs\|concu] [--gear] [--arcanes epique\|unique] [--carte miroir]` | Et si… : notes, familles et stats avant → après |
| `progress <nom>` | Imports successifs du personnage et ce qui a changé |
| `rotation <classe\|nom> [--targets 4] [--duration 120] [--mode pvp]` | Rotations simulées : celle des joueurs contre la conçue, sort par sort |
| `combat <nom> [mots.tsv…]` | Combat NotMeter lu sur des captures : lancers face aux recharges, buffs, sorts jamais lancés |
| `list` | Personnages enregistrés |
| `data [export] [--force]` | Montre / copie les fichiers de données modifiables |
| `pets [--key <clé>] [--refresh] [--forget]` | Relie / relit la collection de familiers (Aion 2 Todo) ; « advise » la compte ensuite |
| `bench --out <benchmark.json> [--count 48] [--class C]` | Refait les joueurs de comparaison (niveau 45, site officiel ; lancé chaque semaine par GitHub) |

Interface graphique :

```bash
dotnet run --project src/Aion2Builder.App
```

L'interface est organisée comme un éditeur :

- **Onglets de personnages** en haut, comme les fichiers d'un éditeur : un onglet par personnage ouvert (initiale, nom,
  classe, niveau), **Ctrl+Tab** pour passer de l'un à l'autre, **Ctrl+W** ou × pour fermer, **+** pour en ouvrir un autre.
  Les onglets sont rouverts au lancement suivant. Clic droit sur un onglet : actualiser ce personnage depuis le site
  officiel, l'ajouter à « Mes personnages », fermer l'onglet ou les autres.
- **Import** (**+**, avatar du rail ou **Ctrl+K**) : tape le nom, les résultats du site officiel s'affichent au fil de la
  saisie ; Entrée importe le meilleur résultat. L'étiquette « eu · tous serveurs » choisit la région et le serveur (liste
  filtrable, noms français). « Mes personnages » liste ceux déjà importés avec leur score (calculé en arrière-plan) ;
  ils se rouvrent sans connexion.
- **Accueil** : les quatre notes et les actions les plus rentables, à cocher « fait » (gardé jusqu'au prochain import,
  qui vérifie) ; l'inspecteur montre le personnage, un « Et si… » (score global si tu remplaces les pièces en retard,
  suis la répartition des compétences ou ouvres les 20 prochaines cases Daevanion, avec le même calcul que les notes ;
  aussi par pièce dans l'écran Équipement), sa progression d'un import à l'autre (niveau d'objet, puissance) et sa
  position parmi des joueurs niveau 45 de sa classe (« devant 30 % d'entre eux »).
- **Rail à gauche** : Accueil, Stats, Équipement, Compétences, Daevanion, Familiers (chacun avec sa note), puis Build, Combat, Et si, Progression, Détails avec une icône (Progression : la courbe de ta note globale). Maintiens et glisse une entrée pour changer l'ordre (gardé, Ctrl+1…9 le suit).
- **Et si** : simulation sur une copie du personnage ; tu coches les changements (prochaines cases Daevanion, réorganisation
  ou route conçue, répartition des compétences conseillée, build joueurs ou conçu, pièces en retard au niveau du palier) et
  l'analyse est refaite : le tableau avant / après des notes (visible dès l'ouverture), familles de stats et stats qui changent (calculées à partir des effets réels
  des cases), et ce que ça demande en jeu. Une pièce « au niveau du palier » ne change que la note (ses stats sont inconnues).
  Arcanes : ta carte la plus basse au grade suivant, ou toutes au grade Unique ; une carte prend le niveau d'objet et les
  points de stat divine de son grade (`progression.json` → `arcana`, relevés sur des joueurs : 20/40/60/80 de niveau,
  8/12/16/20 points du blanc au jaune), sur la même divinité. Ses compétences bonus en plus, tirées au hasard, ne sont pas
  comptées. La page Équipement → Arcanes montre le gain de ces deux choix, un clic ouvre la simulation.
- **Progression** : courbes du niveau d'objet, de la puissance et du score, et pour chaque import ce qui a changé (pièces,
  niveaux de compétences, cases Daevanion ouvertes).
- **Build et rotation** : le build des joueurs et le build conçu côte à côte (priorités, niveaux visés, ≠ là où ils
  diffèrent, rotation par phases et conseils de jeu) ; « Joueurs | Conçue » choisit celui que suivent les conseils.
- **Bascule JcE | JcJ** toujours visible en haut ; **thème** : 8 couleurs secondaires au choix, la présentation et la
  taille de l'affichage (90 à 140 %). Présentation **IDE** (par défaut) : rail d'icônes et barre secondaire. Présentation
  **Confort** : un seul menu à gauche, avec le nom entier de chaque écran, rangé par usage (mon personnage, combat et
  progrès, récolte et commerce), et les sous-pages de l'écran ouvert juste dessous ; des couleurs adoucies, des coins
  arrondis et des titres en minuscules ; l'essentiel en tête de la première page d'un écran (une phrase qui résume, au
  plus trois choses à faire, le détail replié dessous et ouvert d'un clic) sur tous les écrans : la note et les conseils
  qui rapportent le plus pour les écrans notés, ce que rapporte ton stock pour le Craft, ce qui a bougé à l'hôtel des
  ventes, ce que vaut ton inventaire, tes récoltes du jour, le DPS et les points à corriger d'un combat, l'évolution de ta
  note. Les panneaux que tu ouvres ou replies le restent d'une session à l'autre. Le détail de ce que tu cliques qui glisse par la droite (✕, Échap ou
  Ctrl+I pour le fermer) et les conseils ouverts depuis la barre d'état, au lieu de panneaux toujours visibles.
- **Inspecteur à droite** : clique une pièce, une stat, une compétence ou un plateau pour son détail. Sa largeur se règle
  en glissant sa bordure, **Ctrl+I** le masque. Les compteurs « − N + » (points non dépensés) recalculent tout de suite.
- **Menus** : Fichier → Exporter le rapport en Markdown (**Ctrl+E**) / Paramètres (**Ctrl+,** : mises à jour,
  actualisation à l'ouverture si l'import date de plus de 2, 6 ou 24 h, inspecteur, données) ; Personnage → Actualiser
  depuis le site officiel (**Ctrl+R**, F5) ; Données → Recharger les données / Ouvrir le dossier des données.
- **Raccourcis** (F1) : Ctrl+1 à Ctrl+8 pour les écrans du rail, Ctrl+M pour JcE / JcJ.

La liste des serveurs est gardée en cache une semaine dans `%APPDATA%\Aion2Builder\servers`, les personnages dans
`%APPDATA%\Aion2Builder\characters`.

## Comment l'algorithme raisonne

1. **Budget de stats.** Les stats sont ramenées à une unité commune calée sur les cases Daevanion communes du jeu
   (ATQ +3 = DÉF +30 = PV +100 = PM +50 = CRIT +5). Un « % d'ATQ » s'applique à ton ATQ plate. La répartition porte
   sur ce que tu peux changer (stats secondaires, Daevanion, titres équipés, stats divines) : les stats fixes d'une
   pièce (la DÉF d'une armure) viennent avec elle et restent hors répartition. Les stats « JcJ » ne comptent qu'en
   vue JcJ, et inversement.
2. **Profil de classe.** Chaque classe hérite d'un rôle (DPS, tank, soigneur, soutien) avec, par mode, un poids par stat et
   une répartition visée Attaque / Défense / Survie / Utilité. On compare ta répartition à la cible, on repère les stats
   qui prennent de la place sans servir la classe, et celles qui manquent.
3. **Paliers d'équipement.** Ton palier dépend de ton niveau et de ton niveau d'objet. À chaque palier correspond une
   rareté visée : en dessous, la pièce est de transition (à remplacer, enchantement plafonné à +3) ; au-dessus, elle est à
   garder (à enchanter jusqu'au niveau sûr). Les pièces en retard sur la médiane passent en premier, l'arme pèse plus lourd.
   Certains emplacements ont leur propre règle (`slotRules`) : la **ceinture noble** ne se remplace pas (pas de ceinture de
   donjon sur les serveurs occidentaux), on la monte à +10 puis on la transmute au grade supérieur.
4. **Compétences.** 1 point = +1 niveau jusqu'au niveau 10, réinitialisation gratuite ; au-delà, seuls le Daevanion, les
   arcanes et l'équipement donnent des niveaux (spécialisations à 8, 12, 16, 20). L'application recalcule les points investis
   (niveau − bonus Daevanion − bonus d'équipement), y ajoute tes points non dépensés, puis redistribue ce budget selon le
   **rôle** de chaque compétence pour ta classe et le mode (dégâts principaux, burst, débuff, contrôle, défensif…) : elle dit
   quelles compétences monter, lesquelles **réduire**, et pourquoi. Les stigmas (4 emplacements, fragments) sont classés de
   la même façon, avec le coût en fragments pour atteindre le niveau visé.
   Tout point non dépensé trouve une place, et les points posés au-dessus du niveau visé d'une compétence peu utile vont aux
   compétences utiles pas encore au maximum : une fois les conseils suivis, la répartition ne bouge plus (« ✓ points bien
   placés »). À importance égale, le sort qui fait le plus de dégâts passe d'abord. Chaque décision est écrite en clair
   (« Monte à 10 : indispensable en JcE, 24 % des dégâts simulés (n° 1). Points pris à … : ils rapportent moins là-bas. »).
   Compétences → **Macro** : la macro en jeu conseillée (K → Macro). Elle appuie sur des lignes de raccourcis tant que sa
   touche est tenue ; une ligne empile jusqu'à 4 compétences sur une touche, la plus prioritaire qui est prête part
   (priorité 0 d'abord), une compétence en recharge est sautée (d'après les guides de joueurs). Les lignes viennent de la
   rotation du build suivi : dans chacune, ce qui ne part qu'après un autre sort d'abord, puis les recharges par
   importance, une seule compétence sans recharge en dernier ; les compétences de situation, buffs, mantras, sorts à charger
   ou à longue recharge (60 s et plus) et l'ouverture restent à la main, chacun avec sa raison. Seuls tes sorts appris et
   tes stigmas équipés y entrent ; la mise en place (touche, délai de 10 ms, clic gauche tenu) est écrite sur la page.
   L'écran Compétences montre :
   - **Focus dégâts** : la part de chaque sort dans la rotation simulée du build suivi (2 min, une cible), son niveau total
     et d'où il vient (points, cases Daevanion, arcanes, équipement), le prochain moyen de le monter (points jusqu'à 10,
     puis cases Daevanion encore fermées, puis arcanes et équipement) et la prochaine spécialisation ;
   - ce qu'il faut faire maintenant (qui donne des points à qui), avec la raison de chaque ajout et de chaque retrait ;
   - l'ordre des prochains points jusqu'au bout, numérotés point par point (« 6–9 ») pour suivre la liste jusqu'à épuisement
     (le site ne montre pas les points non dépensés) ;
   - les **niveaux bonus de l'équipement et des arcanes** : utiles ou perdus (compétence hors barre ou peu utile), et les
     sorts à chercher sur les prochaines arcanes et pièces ;
   - toutes les compétences groupées (à monter, à baisser, inchangées) avec importance, part des dégâts et niveau visé
     (↑ à monter, ↓ au-dessus du visé, = atteint), puis les stigmas et les prochains fragments par paliers de 5.
5. **Daevanion.** Une case coûte 1, 2, 3 ou 4 points selon sa couleur (vérifié : 134 points pour Nezekan, Zikel et Vaizel,
   168 pour Triniel, 232 pour Azphel) et ne s'ouvre qu'à côté d'une case ouverte. Deux plans par réserve de points :
   - **réorganisation** : en partant de ton placement actuel, les cases peu utiles en bout de chemin (importance < 0,4)
     sont retirées si leurs points rapportent plus ailleurs → cases rouges à retirer, cases vertes à prendre ;
   - **prochaines cases** : où mettre tes prochains points sans rien retirer, avec le cumul des points ; la liste couvre
     au moins tous les points non dépensés que tu indiques (marqués « faisable »).
   - **route conçue** (bascule « Ton plateau | Route conçue ») : sans tenir compte de ton placement, le meilleur chemin
     depuis le centre pour tous tes points (dépensés + non dépensés), affiné comme une réorganisation, numéroté dans
     l'ordre d'ouverture (utile après une réinitialisation), avec sa valeur comparée à ton placement, les cases à ouvrir,
     celles hors route, et la suite pour tes prochains points.
   Sous le plateau, l'écran Daevanion liste ces cases dans l'ordre (mêmes numéros que la grille), avec la raison de chacune.
   Les niveaux de compétence valent selon l'importance de la compétence et sa part des dégâts simulés (un sort à 30 % des
   dégâts : × 1,6, `skillDamageWeight`), les stats selon leur poids et l'équilibre des familles (une famille déjà
   au-dessus de sa cible vaut moins).
6. **Gravures d'âme et pierres.** Chaque option de pièce et chaque pierre est jugée selon l'importance de sa stat pour
   ta classe et le mode : ✓ utile (≥ 0,5), ~ moyenne, ✕ à remplacer (< 0,25) ; une stat principale (Force…) vaut un peu
   moins que la stat qu'elle augmente (ATQ). Le **lien d'âme** (0 à 100 %) fait monter les options vers leur maximum et
   les verrouille à 100 %. D'où l'ordre économe : sur les pièces que tu gardes, d'abord **synchroniser** la ligne ✕
   (une seule mauvaise ligne) ou **réinitialiser** (au moins deux mauvaises lignes et lien d'âme sous 50 %, il repart de
   0), ensuite seulement monter le lien d'âme ; rien sur les pièces à remplacer. Les options et pierres à viser sont
   celles possibles sur ce type de pièce (`progression.json` → `engraving`, complété par celles vues sur tes pièces),
   classées par importance et relevées si leur famille de stats est en manque. Les pierres comptent dans ta répartition
   de stats. Écran Équipement : code **G** sur une pièce à revoir, tableau des gravures sous la silhouette.
   **Optimisation des stats** (bouton « ⚡ Optimiser mes stats » d'Équipement, page Optimisation) : le perso est relu sur
   le site officiel, puis toutes les pièces sont réglées ensemble. Chaque stat vaut son poids pour ta classe jusqu'à sa
   cible (prochaine valeur des guides de la classe, au moins la moyenne des joueurs de ton niveau d'objet), à 35 % au-delà,
   et plus rien au-delà de son plafond ; chaque échange possible (option d'âme d'une pièce gardée sous 100 % de lien,
   pierre, emplacement libre) est essayé, le plus rentable retenu, les totaux refaits, et ainsi de suite : une stat qui
   atteint sa cible n'est plus visée ailleurs (pas de CRIT partout), ce qui dépasse un plafond est rendu. Pièce par pièce :
   chaque ligne à garder ou à changer, la stat visée et sa valeur attendue, d'autres choix acceptables (une
   synchronisation tombe au hasard), pourquoi ; les compétences à un niveau d'une spécialisation (une option « +1 » les
   débloquerait) ; un tuto du lien d'âme et des pierres d'après les guides.
7. **Familiers.** Chaque familier obtenu donne des stats selon son espèce et son niveau 1 à 3 (« effets de possession »,
   `progression.json` → `pets`, valeurs communautaires) : Cogni = PV, CRIT ; Fera = Précision ; Natura = RÉS aux CRIT ;
   Varian = Esquive (+ une stat principale au niveau 3, déjà dans les totaux du site officiel, donc pas recomptée). La
   collection vient du [Pet Meter](https://github.com/Tomtoxi44/aion2-pet-meter), qui l'envoie à Aion 2 Todo :
   l'application la relit avec la même clé de synchro (écran **Familiers**, ou `pets --key`). Les stats sont ajoutées à
   ta répartition ; l'espèce conseillée est celle dont un familier au niveau 3 sert le plus ta classe (relevée si sa
   famille de stats est en manque), avec les familiers les plus proches du niveau suivant.
   « Où farmer » en fait une route : pour chaque familier, le monstre du monde ouvert de ta faction qui donne son âme
   (niveau, chance, points d'apparition), zone par zone, avec le kibélisque le plus proche et le nombre de monstres à tuer
   (base des familiers de [MetaBot.GG](https://metabot.gg/fr_FR/aion-2/mounts)).
8. **Build conçu.** Pour chaque classe, un second build est construit sans guide ni profil de joueur, à partir des
   données des sorts au niveau 1 ([metabot.gg](https://metabot.gg/fr_FR/aion-2/skills), avec les spécialisations de
   chaque sort) : dégâts par seconde = % d'ATQ ÷ temps de recharge (× nombre de cibles),
   pondérés par leurs conditions (cible renversée, ralentie, déséquilibrée, sous dégâts sur la durée…), buffs et
   affaiblissements comptés par leur temps actif (durée ÷ recharge). Il ne remplace que les compétences où le calcul
   diverge des joueurs (`classes.json` → `designed` : priorités, niveaux visés, raison chiffrée), avec sa propre
   rotation et la liste des différences. C'est un calcul, pas de l'expérience en jeu : à tester.
   L'écran Build simule aussi les deux rotations (2 min, 1 cible ou un pack de 4) : les sorts à recharge partent dans
   l'ordre de la rotation dès qu'ils sont prêts et que leur condition est remplie, le meilleur sort sans recharge entre
   deux, les sorts déclenchés suivent leur déclencheur ; dégâts en % d'ATQ par seconde et part de chaque sort
   (CLI : `rotation <classe>`). Sans buffs, PM ni critiques : ça compare des ordres de priorité.
9. **Combat (Pet Meter, NotMeter).** Le plus simple : le [Pet Meter](https://github.com/Tomtoxi44/aion2-pet-meter)
   (v0.7.0 ou plus) enregistre tes combats en lisant le trafic du jeu, et l'écran Combat les reprend tout seuls à
   l'ouverture du perso (même nom) : en plus de ce qui suit, tes **lancers chronométrés** (combos ratés d'après les
   conditions de `spells.json`, temps morts de plus de 2,5 s) et les **dégâts subis face aux soins**. Le jeu ne donne
   qu'un code de créature : un boss s'affiche « Boss (code 2300371) ». En tête de l'historique, **par boss** : tes essais sur une même cible, ton meilleur DPS, le dernier face à lui et la
   suite de tes DPS (le plus ancien à gauche), pour voir si tu progresses. Avec le Pet Meter v0.19.0 ou plus, le
   détail d'un combat de groupe a **un onglet par joueur** : Groupe (tout le monde côte à côte : DPS, part des dégâts,
   points à corriger), Toi, puis chaque allié avec la même page que la tienne : son DPS, ce qu'il a bien fait, ce qu'il
   a mal fait, où vont ses dégâts, ses sorts à recharge (lancés / possibles) et sa frise face à la tienne (Pet Meter
   v0.21.1 ou plus pour ses lancers). Sa fiche (stats, équipement) s'ouvre depuis l'inspecteur, en import depuis le
   site officiel. Un joueur qui n'est pas apparu près de toi garde « Templier 2 » au lieu de son nom. Les combats
   enregistrés par NotMeter, eux, sont chiffrés : ils ne se lisent pas. À la place, l'écran lit les captures de sa
   fenêtre « Détails du combat » ([NotMeter](https://notmeter.com), en français) : une capture par écran de la liste
   des compétences, importées ensemble. Le texte est lu sur le PC par la reconnaissance de texte de Windows (rien n'est envoyé). Pour chaque sort :
   dégâts, part des dégâts, lancers face à ce que sa recharge permet (durée ÷ recharge + 1), critique, coups de dos ;
   sorts de la rotation jamais lancés ; buffs relancés moins souvent que leur recharge le permet ou peu actifs
   (déclencheur connu, ex. Position d'attaque surprise de l'Assassin) ; parchemins. Le dernier combat importé remplace
   la simulation dans le **focus dégâts** de l'écran Compétences (parts réelles, enchaînements compris) et ajoute ses
   conseils à l'accueil. Les dégâts subis et les soins ne sont pas sur cette fenêtre de NotMeter (seulement via le Pet Meter).
   CLI : `combat <nom> [mots.tsv…]` (mots reconnus, écrits par `Aion2Builder.exe --ocr capture.png mots.tsv`).
10. **Récolte (Pet Meter).** Le [Pet Meter](https://github.com/Tomtoxi44/aion2-pet-meter) (v0.17.0 ou plus) garde sur
   ton PC le résumé de ta récolte de chaque jour (`%LOCALAPPDATA%\AION2-pet-meter\gathering`, 60 jours) ; l'écran
   Récolte le montre jour par jour, ou sur les 7 / 30 derniers jours : récoltes du compteur du jeu (sur 1 000 par jour et
   par serveur), ratées, récoltes au rang supérieur, **éclatantes** (rang 4, rareté Unique, en jaune dans le jeu), la
   quantité par rang et par ressource (noms colorés comme en jeu : vert « grande pureté » / « fraîche », bleu « pur », jaune
   « éclatant »), la part au rang supérieur et en éclatantes de chaque ressource (« Par ressource, toutes qualités »), et les
   Kinah de monstres de chaque perso. Le serveur du perso ouvert vient d'abord. L'Accueil montre aussi la récolte du jour et
   ton dernier combat (DPS, ta part en groupe, ton record sur ce boss).
   Un graphique « Jour par jour » (14 ou 30 jours) montre les récoltes de chaque jour sur 1 000 et les éclatantes ; un clic
   ouvre le jour.
   Avec ta clé Aion 2 Todo (la même que celle du Pet Meter), c'est la récolte de tout ton compte : le Pet Meter v0.18.0
   envoie le détail du jour avec sa synchro, le site additionne tes PC, et l'écran le lit, quel que soit le PC.
   **HdV** (rail, avec ta clé) : les prix de l'hôtel des ventes notés à la main par les joueurs d'Aion 2 Todo (aucune
   source publique n'existe), les mêmes que l'onglet « Prix HdV » du site. Barre de gauche : Derniers prix (un objet par
   ligne, l'objet choisi dans l'inspecteur avec sa courbe et chaque relevé), Courbes, Noter des prix (Pet Meter F9, capture
   ou à la main), Vendre ou garder ?, Retirés récemment. Un prix faux se retire pour tout le monde, rétablissable 30 jours.
   Les derniers prix sont rangés comme l'hôtel du jeu : récolte, équipement, puis la catégorie du jeu de chaque objet que
   la base officielle connaît (Nourritures, Potions, Matériaux de fabrication…).
   **Inventaire** : ton sac et ton coffre lus par le Pet Meter, par famille (barre de gauche), à la valeur des derniers
   prix ; l'inspecteur dit où est rangé l'objet choisi et les recettes qui l'utilisent. Avec plusieurs persos lus par le
   Pet Meter, « tous » réunit leurs sacs et coffres et dit sur quel perso est chaque objet (dans le Craft aussi, pour le
   stock compté). **Craft** : les recettes notées par
   les joueurs ; la vue d'ensemble dit quoi fabriquer avec ton stock, et chaque recette (barre de gauche) a sa page : coût,
   vente, gain, et le tableau de ses ingrédients (décoche ce que tu as déjà : il sort du coût). Une ressource de récolte
   est comptée au prix de l'Od du même rang quand il est moins cher (l'Od se transmute en ressource, 1 pour 1), et un
   ingrédient qui se fabrique montre ce que coûte sa recette, avec « fabriquer plutôt » pour le compter ainsi. « Épingler »
   (page d'une recette) met le craft en haut de la vue d'ensemble : sa vente, son coût en achetant tout et leurs courbes sur
   3 jours, avec une case par ingrédient pour ajouter sa courbe. Seules les recettes de la faction du
   personnage sont montrées (le jeu en a une version élyséenne et une asmodienne), et « Simuler une série » chiffre N
   fabrications : coût, reste à acheter une fois ton stock déduit, vente, gain et prix plancher (taxe comprise).
   « Garder dans les courses » ajoute la série à la page **Courses** : les ingrédients de toutes tes séries additionnés,
   ton stock retiré une seule fois, l'hôtel et le PNJ séparés, le total à payer, et la liste en texte à copier. Une carte
   épinglée a deux **alertes** au choix (le gain par fabrication atteint ton seuil ; la vente passe sous le prix
   plancher) : elles s'affichent sur la carte, dans la barre de gauche et sur l'entrée Craft du rail, et les prix sont
   alors relus toutes les 15 minutes. **Maîtrise** : indique ton niveau dans chaque métier, une fois par personnage (rien
   ne le donne au Builder), comme le jeu l'affiche : le rang (Débutant, puis Spécialiste) et le niveau de 1 à 50,
   « Spécialiste 50 » étant le maximum ; les recettes qui en demandent plus sont rangées à part, et une carte montre ce que débloque
   ton prochain palier. **Que fabriquer avec…** : tape le nom d'une ressource, la page liste les recettes qui l'utilisent,
   ce qu'il en faut par fabrication, combien tu peux en faire avec ton stock et ce que chacune rapporte, puis les recettes
   un cran plus loin (celles qui utilisent ce que ces recettes fabriquent) ; sans rien taper, tes ressources qui servent à
   une recette. On y arrive aussi depuis un objet de l'inventaire ou de l'hôtel des ventes (« Sert à fabriquer »).
   **Chaîne d'un équipement** : une pièce (arme, armure, bijou), du premier palier blanc au dernier palier du jeu. La page
   repère la pièce que tu portes (relevé du Pet Meter ou fiche du perso, le plus récent des deux) ou que tu as en stock :
   ton palier est entouré (« tu es ici ») et le compte repart de lui,
   sans refaire les paliers passés. Pour chaque palier restant, sa chance de réussite à ta maîtrise, sa chance de combo
   (25 % : la version « éclatante » que demande le palier suivant) et les fabrications par transfert des paliers Roi
   dragon, avec le nombre d'essais en moyenne, au mieux ou en comptant large (9 fois sur 10). Dessous, la grille des
   ressources : ce qu'il faut, ton stock, ce qui manque, ce que coûte le manque, puis le total à acheter et le prix
   complet de la pièce. Quand un transfert demande en plus une autre pièce éclatante d'un palier d'avant (Roi dragon
   blanc, sage…), elle est écrite sous ce palier et en tête de la grille : achetée à l'hôtel des ventes ou refaite, au
   moins cher des deux, un clic pour changer. Chances relevées sur MetaBot.GG.

Le site officiel ne montre pas les points non dépensés (compétences, Daevanion, cristaux Ariel/Azphel) : indique-les
dans les onglets Compétences et Daevanion, ou avec `--sp`, `--dp`, `--ariel`, `--azphel`, `--marchutan` dans le CLI. Ils sont gardés par
personnage. Survole une stat, une famille de stats, une note ou une case Daevanion pour son explication.

**Stats en jeu** (Stats → « Stats en jeu », replié, facultatif). Le site officiel ne donne ni les stats de base de la classe,
ni les compétences passives, ni les stats des ailes : les totaux du Builder sont plus bas que ceux du jeu (relevé du 04/11 sur
un Templier : PV +22 400, DÉF +5 100, CRIT +370, Précision +230, ATQ +170 ; les stats en % tombent juste). La comparaison
aux joueurs reste juste (leurs totaux sont calculés pareil), mais les valeurs conseillées par les guides sont des valeurs en
jeu. « lire mes captures… » lit sur le PC tes captures de la fenêtre Stats (touche P, onglets Stats principales et Stats
détaillées, sans buff temporaire), relit ton perso, et garde pour chaque stat la part que le site ne montre pas
(valeur en jeu = (total + part) × (1 + %)) ; une valeur se corrige ou se tape à la main. Les guides sont alors jugés sur ta
valeur en jeu. Avec le Pet Meter v0.20.9 ou plus, « reprendre du Pet Meter » prend tes PV, PM, VIT de combat et de
déplacement et ta Perforation dans la fiche que le jeu envoie à ta connexion (`ingame-stats.json`), sans capture ; ATQ, DÉF,
Précision, CRIT… n'y sont pas (le jeu les calcule). CLI : `stats-jeu <nom> mots.tsv… [--save]` (mots écrits par `Aion2Builder.exe --ocr capture.png mots.tsv 2000`).

## Ajuster les données

Poids, cibles, paliers, sources d'équipement, coûts Daevanion et libellés de stats sont dans des fichiers JSON
embarqués (`src/Aion2Builder.Core/GameData/Defaults`). Pour les modifier sans recompiler :

```bash
dotnet run --project src/Aion2Builder.Cli -- data export
```

puis édite les fichiers copiés dans `%APPDATA%\Aion2Builder\data` (un fichier présent remplace la version intégrée) et
clique « Recharger les données » dans l'application.

Les paliers d'équipement sont calés sur des personnages réels des serveurs EU (octobre 2026 : bleu, puis jaune, puis
jaune enchanté +8/+10 ; aucun orange ni rouge observé). Les autres valeurs sont **indicatives** (guides communautaires,
observations) et à affiner selon la saison. Les **8 classes** ont une fiche de compétences
détaillée (12 actives, 10 passifs, 13 stigmas). Elles croisent des guides et les compétences réellement montées par
24 joueurs niveau 45 des serveurs EU par classe (`classes.json` → `skills` : rôle, priorité et niveau visé par mode, et
la raison affichée ; les entrées « à valider » ne sont pas documentées par les guides). 48 joueurs niveau 45 de chaque
classe servent aussi de repère (`benchmark.json`, sans nom ni serveur : niveau d'objet, puissance, cases Daevanion
ouvertes, et leurs totaux par stat calculés par le Builder, comme les tiens, en JcE et en JcJ). Ils sont relevés à nouveau chaque
jeudi par le workflow « Joueurs de comparaison » (commande `bench` : recherche du site officiel, un import à la fois),
qui publie ensuite la version du Builder qui les embarque. Chaque joueur relevé reçoit aussi la note globale du Builder en
JcE et en JcJ (la qualité de son build, même calcul que la tienne), et chaque classe a son **top** : les 8 plus fortes
puissances de combat parmi les ~300 joueurs niveau 45 trouvés dans la semaine. Écran Stats → « Joueurs comparés » (replié) :
**comparé à** ton niveau (par défaut, rien à régler), aux mieux bâtis de ton niveau (les 8 meilleures notes parmi les 16
plus proches), au top de la classe, ou à **ta liste** (joueurs ajoutés par nom et serveur, gardés sur ton PC dans
`comparison.json`, jamais publiés) ; la liste des joueurs comparés (niveau d'objet, puissance, note), sans nom sauf ta liste. Ils servent à situer un personnage dans sa classe : colonne « vs joueurs » de l'écran
Stats (part des joueurs que tu dépasses), médiane et quartiles dans l'inspecteur, conseil quand une stat importante est
sous 75 % des joueurs. Le Rôdeur n'a pas de guide JcJ : ses priorités JcJ sont déduites des effets
des sorts. Deux compétences de l'Aède s'appellent « Coup fracassant » (attaque de base et stigma) : le type les départage.
Les rotations des joueurs (`classes.json` → `play`) viennent des mêmes guides ; celles du build conçu, du calcul.

## Limites

- Les adresses du site officiel ne sont pas documentées et peuvent changer sans préavis. En cas de souci,
  `import --raw <dossier>` garde les réponses pour diagnostic.
- Le site n'expose pas les stats de base de la classe, les passifs ni les ailes : l'analyse porte sur ce qui est visible et
  contrôlable, sauf si tu donnes tes stats en jeu (voir plus haut).
- Familiers : seuls les effets de possession sont comptés. Les stats tirées par l'analyse de perception d'espèce ne sont
  lisibles ni sur le site officiel ni par le Pet Meter. Le site Aion 2 Todo (offre gratuite) peut mettre une minute à répondre.
- Les options possibles par type de pièce sont relevées sur des pièces réelles : la liste peut être incomplète.

## Confidentialité (privacy policy)

Aion 2 Builder n'envoie rien sans que tu le demandes, sauf la vérification des mises à jour, que tu peux couper.

- **Site officiel AION 2** (`aion2.plaync.com`, `api-search.plaync.com`) : seulement quand tu cherches, importes ou
  actualises un personnage (nom cherché, région, serveur).
- **Aion 2 Todo** (`aion2-todo-7275.azurewebsites.net`) :
  - vérification des mises à jour au lancement puis toutes les 6 h : une simple demande du numéro de la dernière
    version. Il se coupe dans **Aide → Vérifier automatiquement**. Le téléchargement
    n'a lieu que si tu cliques sur le bouton de mise à jour ;
  - familiers : seulement si tu relies ta clé de synchro, envoyée à Aion 2 Todo pour lire ta collection ;
  - réglages d'affichage (couleur, JcE/JcJ, panneaux, pages ouvertes par défaut, persos marqués « à moi », mises à
    jour) : avec une clé Aion 2 Todo, envoyés à ton compte quand tu les changes et relus à l'ouverture, pour retrouver
    les mêmes sur tes autres PC (pas les chemins de fichiers ni l'écran ouvert) ;
  - signalement de bug : seulement quand tu cliques « envoyer » dans **Aide → Signaler un bug…** (voir plus haut) ;
  - prix de l'hôtel des ventes : lus quand tu ouvres l'écran Récolte ; un prix que tu notes est partagé avec les joueurs
    d'Aion 2 Todo, avec ton pseudo du site.
- Les requêtes portent le numéro de version de l'application (en-tête `User-Agent`). Aucune télémétrie, aucune
  statistique d'usage, rien n'est envoyé ailleurs.
- Ce que l'application garde (personnages importés, préférences, clé des familiers) reste sur ton PC, dans
  `%APPDATA%\Aion2Builder` ; supprimer ce dossier efface tout. Elle lit aussi, sans y écrire, les combats et la récolte
  écrits par le Pet Meter (`%LOCALAPPDATA%\AION2-pet-meter`), et la clé Aion 2 Todo collée dans le Pet Meter (son fichier
  d'état, retrouvé grâce à `data_dir.txt` quand il est à côté de son exe) : pas besoin de la recoller ici.

## Code signing policy

Windows releases of Aion 2 Builder are signed through the free open source program of the
[SignPath Foundation](https://signpath.org/) (application pending: until it is accepted, releases are not signed).
Once accepted: free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by
[SignPath Foundation](https://signpath.org/).

- Committers and reviewers: [Tomtoxi44](https://github.com/Tomtoxi44) (sole maintainer)
- Approvers: [Tomtoxi44](https://github.com/Tomtoxi44)

Every release is built by GitHub Actions from this repository (workflow `Build`) and signed only after manual approval.
Only binaries built from this repository's source are signed. Privacy policy: see
[Confidentialité](#confidentialité-privacy-policy) (the app sends nothing without the user's action, except the update
check, which can be turned off).

En français : chaque version est compilée par GitHub Actions depuis ce dépôt, puis signée par SignPath Foundation après
approbation manuelle du mainteneur. Une version signée passe Smart App Control de Windows.

## Licence

[MIT](LICENSE). Outil non officiel, non affilié à NCSOFT : AION 2, ses noms et ses données appartiennent à NCSOFT.

## Compiler sous Windows avec Smart App Control

Smart App Control bloque les DLL non signées, dont les tâches de compilation d'Avalonia (compilateur XAML,
télémétrie). D'où une interface écrite en C# sans `.axaml` et la cible vide `AvaloniaStats` dans
`Directory.Build.targets`. Smart App Control bloque aussi l'exécution des binaires compilés localement : quand il est actif, l'application ne
peut pas être lancée sur ce poste (désactive-le dans Sécurité Windows → Contrôle des applications et du navigateur, ou
utilise une autre machine).
