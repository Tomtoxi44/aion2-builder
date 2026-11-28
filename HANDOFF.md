# Passation : reprendre Aion 2 Builder sur un autre PC

Écrit le 28/11/2026 pour continuer le projet depuis un autre PC, sans la conversation d'origine. Ce dépôt est
**public** : ce fichier ne contient ni secret, ni nom de personnage, ni adresse e-mail. Le détail de chaque écran et
de chaque calcul est dans le [README](README.md). Ce fichier donne le contexte qui n'est écrit nulle part ailleurs.

## 1. Le projet et où il en est

**But** : un conseiller de personnage pour AION 2 (serveurs européens, en français). Il importe le perso depuis le
site officiel et dit quoi changer et pourquoi : stats, équipement, compétences, Daevanion, familiers, combats, craft
et prix de l'hôtel des ventes. Il marche avec deux projets voisins :

| Projet | Dépôt | Rôle | Version au 28/11 |
|---|---|---|---|
| Aion 2 Builder | `Tomtoxi44/aion2-builder` (public) | l'appli Windows (ce dépôt) | v1.1.164 |
| AION2 Pet Meter | `Tomtoxi44/aion2-pet-meter` (public) | lit le trafic du jeu en lecture seule : combats, inventaire, récolte, relevé HdV (F9) | v0.27.1 |
| Aion 2 Todo | `aion2-todo` (privé) | site ASP.NET sur Azure : compte, synchro des réglages, prix HdV communs, recettes, téléchargement des mises à jour | en ligne |

**Code** :
- `src/Aion2Builder.Core` : import du site officiel, moteur d'analyse, lecture des fichiers du Pet Meter.
- `src/Aion2Builder.Cli` : la ligne de commande.
- `src/Aion2Builder.App` : l'interface Avalonia 12, écrite en C# sans `.axaml`, environ 30 fichiers.
- Données du jeu éditables : `src/Aion2Builder.Core/GameData/Defaults/*.json`, embarquées dans l'exe et
  surchargeables dans `%APPDATA%\Aion2Builder\data`.

**Derniers travaux (14 au 26/11)** :
- Craft, page « Chaîne d'un équipement » : elle part de la pièce que tu portes et compte les essais et les
  ressources jusqu'à ton but.
  - v1.1.157 : première version.
  - v1.1.158 : pièce portée prise dans la fiche du perso ET dans le Pet Meter, le relevé le plus récent d'abord ;
    maîtrise saisie en rang + niveau (Débutant 1–50 puis Spécialiste 1–50, « Spécialiste 50 » = 100 = maximum).
  - v1.1.159 : la pièce qu'un transfert demande en plus (une épée éclatante de maître pour le Roi dragon blanc et
    le sage) est écrite sous son palier et en tête de la grille, achetée à l'hôtel ou refaite, au moins cher.
- Présentation « Confort », en option (bouton « thème ») :
  - v1.1.152 : première version.
  - v1.1.153–154 : couleurs adoucies, l'essentiel en tête de chaque écran, détail dans un tiroir.
- Notes de patch du 18 et du 25/11 reportées dans les données. Joueurs de comparaison relevés chaque jeudi par la CI.

## 2. Décisions importantes et pourquoi

### Règles fixées par le propriétaire

- **Lecture seule, discret, léger.** Aucune triche qui touche le jeu. Le Pet Meter lit le trafic, il n'écrit rien.
  Il ne journalise pas tout et ne doit jamais faire ramer le PC.
- **« Si c'est chiffré, on n'y touche pas. »**
  - Les fichiers du jeu (conteneurs UE5 IoStore marqués chiffrés + NCGuard) : on n'y touche pas.
  - Les combats de NotMeter sont chiffrés : on ne les déchiffre pas et on ne décompile pas l'exe.
- **Données de tiers seulement avec permission.**
  - MetaBot.GG : reprise permise, avec un lien dofollow vers chaque page, sans déformer, à un rythme raisonnable.
    On y prend les chances de craft, les courbes, les combos et la base des familiers.
  - AION 2 Hub, gamewith : pas de reprise sans accord, des liens seulement.
- **Rien de personnel dans les dépôts publics** : ni nom de perso, ni combat, ni capture, ni e-mail.
  - Commits avec l'adresse noreply GitHub (voir `git log`), jamais l'e-mail perso.
  - Le dépôt a déjà été recréé une fois pour purger un e-mail.
- **Pas de tests dans l'appli.** Pas de projet de tests ni de tests unitaires.

### Choix de présentation

- **Look « IDE » par défaut** : rail, onglets, inspecteur, chiffres en police mono, bordures fines, cartes à titre en
  majuscules (`Page(...)`, `Card`, `TableCard` dans `Screens.cs`).
  - Ne pas le remplacer : « Confort » est une option à côté.
  - L'utilisateur trouve vite l'interface « bordélique » : une ligne par élément, le détail en infobulle ou dans
    l'inspecteur, les listes longues repliées.
- **Couleurs du jeu, pas inventées** : rareté blanc, vert, bleu, jaune, orange (puis rouge, turquoise). Les codes
  internes trompent : Legend = bleu, Unique = jaune.
- **Mots précis** : on dit toujours à qui on compare, et on donne un verdict en mots plutôt qu'une fraction nue.

### Choix techniques

- **Interface sans `.axaml` et cible vide `AvaloniaStats`** (`Directory.Build.targets`) : Smart App Control bloque
  les tâches MSBuild non signées d'Avalonia.
- **Versions `1.1.<numéro du run>`.** Chaque push sur `main` publie une version (voir section 5).
- **Signature de code écartée** : SignPath abandonné, Certum jugé trop cher. Le propriétaire la fera un jour en
  gratuit : ne pas la reproposer.
- **Sources des règles du jeu** : site officiel (API de recherche et fiches), MetaBot.GG, guides KR/TW/EN recoupés.
  - Ce qui n'est pas vérifié est marqué « à valider ».
  - Rien n'est affirmé sur une mécanique sans source.

### Règles du jeu vérifiées (utiles au Craft)

- **Recettes officielles** : une version par faction. Le 2e chiffre du numéro vaut 1 pour Élyséens ou commune,
  2 pour Asmodiens.
- **Taxe du Marché** : 10 % sur le serveur, 20 % entre serveurs, plus 2 % de frais de mise en vente (confirmé sur
  une capture).
- **Craft d'équipement** :
  - Une fabrication ratée perd tous ses ingrédients.
  - Combo à 25 % : il donne la version « éclatante » du rang au-dessus.
  - Les paliers Roi dragon se font par transfert, qui ne rate pas.
  - Calcul dans `CraftChain.cs`, données servies par le site (`/api/content/recipes`).
- **La maîtrise des métiers n'est lue nulle part** (ni site officiel, ni Pet Meter) : le joueur la tape.

## 3. En cours, à moitié fait, prochaines étapes (par priorité)

1. **Retour du propriétaire sur la page « Chaîne d'un équipement »** sur le PC où il joue :
   - elle doit dire « palier 5 sur 6 » avec la pièce portée ;
   - Forge à régler sur Spécialiste 50 ;
   - l'épée demandée en plus doit être visible.

   Si la page dit encore « pas commencé », demander la ligne « stock de …, relevé … » en haut de la grille.
2. **Choix « acheter / fabriquer » de la pièce en plus** : il n'est pas gardé à la fermeture (`UiState.CraftChainBuy`).
   L'ajouter à `UiPrefs` comme `CraftMake` si le propriétaire le demande.
3. **Proposition #74 (plan de farm 30 min / 1 h)** : elle attend sa validation sur la page Besoins. Ne pas la
   commencer sans son « oui ».
4. **Présentation Confort** : attendre son avis après essai. Restent possibles : l'essentiel en tête des sous-pages
   et les petits libellés en majuscules écrits en dur.
5. **Od transmuté 1 pour 1** : il s'applique à toutes les ressources de récolte de rang 1 à 4. Le propriétaire n'a
   pas confirmé ce périmètre.
6. **Bloqué, en attente d'un enregistrement en jeu** :
   - perception d'espèce des familiers (format non décodé) ;
   - validation des seuils boss / pack sur de vrais combats de donjon ;
   - vue des alliés en combat de groupe.

## 4. Pièges connus, bugs ouverts, essais ratés

### Données et fichiers du Pet Meter

- **Le relevé d'inventaire du Pet Meter peut dater de plusieurs jours.** Le Pet Meter ne note le sac qu'à partir de
  la liste complète envoyée à l'entrée en jeu : lancé après, il n'écrit rien. La grille du Craft affiche l'âge du
  relevé (en orange au-delà d'un jour).
- **Les fichiers de jeu sont sur le PC de jeu** (fiche du perso, `inventory.json`, combats). Le PC de développement
  n'a pas les mêmes : une vérification faite sur l'un ne prouve rien sur l'autre.

### Essais locaux

- **Python du Microsoft Store redirige les écritures ET les lectures de `%APPDATA%`** vers une copie privée. Pour
  lire ou remettre les vrais fichiers de l'appli, utiliser `cat`, `grep`, `cp` ou PowerShell, jamais Python.
- **Synchro des réglages** : `ui.json` est envoyé au compte Aion 2 Todo au lancement si son empreinte change. Un essai
  local peut donc pousser des réglages de test vers l'autre PC.
  - Avant un essai, sauvegarder `ui.json` et `settings-sync.json` (dans `%APPDATA%\Aion2Builder`).
  - Après l'essai, remettre les deux fichiers ensemble.
  - Ne jamais lancer une 2e instance si le Builder est ouvert (`Get-Process Aion2Builder`).
- **Piloter l'appli pour des captures** :
  - utiliser de vrais clics, gardés, la fenêtre au premier plan, avec capture par PrintWindow ;
  - jamais `SendKeys` ni de clics par `PostMessage`, car des touches sont parties dans une autre fenêtre et le
    rail a été réordonné ;
  - l'UIA d'Avalonia n'a pas d'InvokePattern ;
  - les scripts PowerShell 5.1 doivent être en UTF-8 avec BOM, sinon les accents sont cassés.
- **Smart App Control** (Windows 11 Home) bloque les DLL/EXE compilés localement et non signés, et parfois les exe
  publiés. `dotnet build` passe toujours.
  - Si l'exécution est bloquée, vérifier sur une branche jetable avec un workflow `windows-latest`.
  - Ne jamais y pousser de données personnelles : le dépôt est public.
  - Ne jamais modifier ce réglage soi-même.

### Code et interface

- **Avalonia, `AutoCompleteBox`** : poser `ItemFilter` AVANT `FilterMode=Custom` et `Text`, sinon plantage au
  redessin.
- **Une icône dans une colonne étroite** fait disparaître la colonne `*` voisine : vérifier les tableaux à la largeur
  réelle, inspecteur et barre ouverts.
- **Mise à jour automatique** : une panne d'octobre a laissé le dossier sans `Aion2Builder.exe`. C'est corrigé en
  v1.1.128 (nouvel essai, copie, remise en place). Réparation à la main : renommer `Aion2Builder.nouveau.exe` en
  `Aion2Builder.exe`.

### Site et CI

- **Site** : deux routes à la même adresse donnent une erreur 500 sur les deux. Vérifier
  `grep "api/content"` avant d'ajouter une route. Après un déploiement, attendre environ 1 min.
- **CI** : le quota d'artefacts du dépôt a été plein une fois. L'exe n'est plus déposé en artefact, seulement dans la
  version GitHub et sur le site.

## 5. Builder, lancer, publier

**Prérequis** : SDK .NET 10 (`global.json` : 10.0.100, roll-forward sur la dernière version), Windows 10/11 (OCR de
Windows, cible `net10.0-windows10.0.19041.0`), `git` et la CLI `gh` connectée au compte GitHub du dépôt.

```bash
dotnet build src/Aion2Builder.App -c Release
```

- Exe compilé en local : `src/Aion2Builder.App/bin/Release/net10.0-windows10.0.19041.0/Aion2Builder.exe`. Le dossier
  `net10.0` est une vieille build.
- `publier.cmd` crée `publish\Aion2Builder.exe` en un seul fichier ; il a besoin du runtime .NET 10. C'est une
  « build locale », version 0.0.0, qui ne propose pas de mise à jour.
- La CLI : `dotnet run --project src/Aion2Builder.Cli -- <commande>`. Les commandes sont dans le README.

**Publier** :
- Un push sur `main` lance `.github/workflows/build.yml` :
  - compilation sur Ubuntu ;
  - exe autonome, élagué et précompilé, sur Windows ;
  - test de démarrage de 15 s ;
  - version GitHub `v1.1.<run>` ;
  - dépôt de l'exe sur Aion 2 Todo.
- Puis `installer.yml` refait `Aion2-Setup.exe` (Inno Setup, Builder + Pet Meter) et l'ajoute à la version.
- Les applis installées se mettent à jour seules.
- Vérifier ensuite :
  - `gh run watch <id> --exit-status` ;
  - le run « Installeur » ;
  - `gh release list` ;
  - la version servie par `https://aion2-todo-7275.azurewebsites.net/api/downloads/builder`.
- Toujours `git pull --rebase origin main` avant de pousser : la CI pousse aussi (relevé du jeudi).
- Un commit avec `[skip ci]` dans son message ne publie rien. Ne jamais écrire ce texte autrement.

**Secrets** (aucun dans le dépôt) :
- `BUILDER_UPLOAD_KEY` : secret GitHub du dépôt (Settings → Secrets and variables → Actions). Il est égal au réglage
  Azure `Downloads__BuilderUploadKey` de l'App Service du site. On le régénère dans les deux en même temps si besoin,
  sans l'afficher.
- Pas de certificat de signature.

**Autres workflows** :
- `benchmark.yml` (« Joueurs de comparaison ») : chaque jeudi, relève les joueurs niv. 45 de chaque classe, enregistre
  `benchmark.json` et `gear-options.json`, puis relance Build.
- En manuel, `items_only=true` ne relève que les pièces (`data/gear-items.json`, lu par le site).

## 6. Ce qui dépend de l'ancien PC (à recréer ou copier)

- **Dossiers voisins attendus** : `../aion2-pet-meter` et `../aion2-todo`, clonés à côté de ce dépôt. Le site lit
  `data/gear-items.json` de ce dépôt-ci par GitHub, pas par le disque.
- **Mémoire de Claude Code** (règles de travail et faits vérifiés, environ 20 notes) :
  `%USERPROFILE%\.claude\projects\<dossier de travail encodé>\memory\`, sur l'ancien PC, pour le dossier
  `D:\Projet_Perso`. La copier au même endroit sur le nouveau PC (le nom du dossier encodé dépend du chemin de
  travail).
- **Routines planifiées de Claude** (dans l'appli Claude de l'ancien PC, elles ne suivent pas) :
  - `aion2-maj-hebdo` : mercredi 9 h 30, récap du patch et mise à jour des trois projets ;
  - `aion2-soir` : chaque soir à 22 h, relecture de la page Besoins.

  Leurs consignes sont dans `%USERPROFILE%\.claude\scheduled-tasks\<nom>\SKILL.md`.
- **Page « Besoins Aion 2 »** : artifact claude.ai du compte du propriétaire (à retrouver par son titre dans la
  galerie).
  - Onglets État des lieux, Bilan, Propositions, Besoins.
  - Après chaque session qui publie, mettre à jour `bilan`, `etat/meta`, `propositions` et `needs`.
  - Les avis du propriétaire sur les propositions (`avis` : go / later / no) décident de l'ordre.
- **Scripts d'essai et de capture** : ils étaient dans le scratchpad des sessions, hors dépôt. Ils sont à réécrire au
  besoin, en suivant les pièges de la section 4.
- **Sur le PC de jeu seulement** :
  - fichiers du Pet Meter dans `%LOCALAPPDATA%\AION2-pet-meter` (combats, `inventory.json`, récolte) ;
  - réglages et cache du Builder dans `%APPDATA%\Aion2Builder`.

## 7. Façon de travailler attendue

- Répondre en français, en tutoyant, avec des mots simples, sans jargon technique.
- Travailler soi-même, une chose après l'autre. Pas de sous-agents sauf demande explicite.
- Tester peu : compiler et relire le diff. Une seule vérification ciblée quand une erreur casserait tout ou ne se
  verrait pas. Dire clairement ce qui n'a pas été vérifié.
- Une correction se publie tout de suite, sans demander. Une nouveauté ou un changement de comportement non validé
  attend son accord et part dans une seule version en fin de session.
- Commits en français ; le message dit ce qui change pour le joueur.
