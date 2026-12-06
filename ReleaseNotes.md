# Campus Tycoon — Notes de Version (`ReleaseNotes`)

> **Mini-projet technique Unity · E4FI 2026-2027**  
> **Moteur & outils :** Unity `6000.3.10f1` · C# · URP (*Universal Render Pipeline*) · Nouveau système d'entrée (*Input System*) · UGUI

| Membre | Périmètre principal |
| :--- | :--- |
| **Franck Matimba** | Logique métier, données (`ScriptableObject`), création des niveaux et décor procédural |
| **Mohamed Farah** | Vue 3D procédurale, caméra, animations, interface UGUI, scènes et audio procédural |
| **Malick Djiré** | Intelligence artificielle (*Utility AI*, simulateur de tests et panneau *Cerveau de l'IA*) |

---

## Sommaire

1. [Instructions du jeu](#1-instructions-du-jeu)
2. [Remarques particulières](#2-remarques-particulières)
3. [Analyse technique](#3-analyse-technique)
   - [3.1 Partie de Franck : logique métier, données et création des niveaux](#31-partie-de-franck--logique-métier-données-et-création-des-niveaux)
   - [3.2 Partie de Mohamed : vue 3D, interface, scènes et audio](#32-partie-de-mohamed--vue-3d-interface-scènes-et-audio)
   - [3.3 Partie de Malick : intelligence artificielle](#33-partie-de-malick--intelligence-artificielle)
4. [Origine des assets](#4-origine-des-assets)
5. [Captures d'écran](#5-captures-décran)

---

## 1. Instructions du jeu

### 1.1 Présentation

**Campus Tycoon** est un jeu de plateau en trois dimensions inspiré du Monopoly, transposé dans l'univers d'un campus universitaire. Le joueur affronte deux rivaux pilotés par l'intelligence artificielle : tous trois se disputent la bourse d'excellence en achetant les bâtiments du campus, en encaissant des loyers et en investissant pour les faire grimper. Une partie a été pensée pour durer **moins de quinze minutes**.

### 1.2 Lancement

Il suffit d'ouvrir **`Campus Tycoon.exe`**. Le menu principal apparaît par-dessus le plateau en 3D animé en orbite lente : on choisit un niveau parmi les trois proposés (avec aperçu 3D instantané du plateau et de son ambiance lumineuse) et l'un des trois personnages. Un clic sur **« Lancer la partie »** démarre aussitôt.

### 1.3 Les commandes et l'interface

| Action | Clavier | Souris / Interface |
| :--- | :--- | :--- |
| Lancer les dés | `Espace` | Bouton vert **Lancer les dés** |
| Passer l'animation des dés | — | `Clic gauche` sur le plateau ou bouton **Passer animation** |
| Décision (achat, étage, pouvoir, Roulette, Billet) | `O` (Oui) / `N` (Non) | Boutons cliquables **Oui / Non** |
| Choisir un bien (*vente forcée* ou *Amélioration offerte*) | `1` à `9` | Boutons numérotés **`[1]..[9]`** |
| Sortir de la Colle | `P` (50 €) · `B` (Billet) · `T` (Attendre) | Boutons dédiés |
| Inspecter une case (grille loyers, coût, propriétaire) | — | `Clic gauche` sur n'importe quelle case 3D |
| **Loyers & Patrimoine (Vous, IA 1 et IA 2)** | `L` | Bouton **Loyers & Patrimoine** ou clic sur une carte joueur |
| Orienter / zoomer / recentrer la caméra | `A` / `Q` / `D` ou `←` / `→` · `R` (recentrer) | `Clic droit + glisser` (azimut & inclinaison) · `Molette` (zoom) |
| Barre d'outils (IA rapide, Turbo ×3,5, Son, Règles, Pause) | `V` · `M` · `R` · `H` · `Échap` | Barre d'outils haut-droite (+ **Musique calme** dans Pause) |
| **Cerveau de l'IA** (scores et justifications en direct) | `I` | Panneau d'observation (n'influence jamais la partie) |

- **Chronomètre de décision (10 s) :** chaque décision humaine est matérialisée par une barre de progression ; passé ce délai, le jeu refuse ou applique l'option par défaut (sans gaspiller le pouvoir).
- **Panneau Loyers & Patrimoine (`L`) :** trois onglets comparatifs en direct (`VOUS`, `IA 1`, `IA 2`), loyers réels (monopoles, niveaux et événements du semestre inclus), prochain palier d'amélioration et clic sur une ligne pour surligner et inspecter la case sur le plateau 3D.
- **Lecture visuelle du plateau 3D :** les cases libres n'affichent que leur dalle et leur bande de groupe. Dès qu'une case est achetée, un **cadre périmétrique bi-contraste** apparaît autour de la case (liseré **doré** pour `VOUS`, **blanc** pour les IA, doublé de la couleur du propriétaire) ainsi qu'un **badge 3D flottant face caméra** (`VOUS`, `IA 1` ou `IA 2`, suivi de `N1`, `N2` ou `N3`). Chaque niveau possède une silhouette distincte (parcelle avec drapeau au Niv. 0, pavillon à corniche et toit colorés au Niv. 1, bâtiment double-aile avec cheminée au Niv. 2, grand complexe à mansarde et flèche au Niv. 3).

### 1.4 Les trois niveaux

| Niveau | Nom | Cases | Budget initial | Tours | Événements du semestre | Difficulté IA | Ambiance 3D |
| :---: | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **1** | Première semaine | 16 | 1 200 € | 12 | Aucun | Facile | Plein jour |
| **2** | Mi-semestre | 20 | 1 000 € | 15 | 2 événements | Normale | Crépuscule |
| **3** | Semestre en folie | 24 | 1 000 € | 15 | 3 événements (+ groupe Or & Roulette BDE) | Difficile | Nuit étoilée |

### 1.5 Les personnages et leurs pouvoirs

Chaque personnage détient un **pouvoir unique, utilisable une seule fois par partie** (joueur humain comme IA). Pour le joueur humain, le pouvoir n'est pas déclenché à vide : le jeu le propose automatiquement (`O` / `N`, 10 s) au moment exact où il est utile ; en cas de refus, il reste disponible.

| Personnage | Profil | Pouvoir unique (1× / partie) | Moment de déclenchement & effet |
| :--- | :--- | :--- | :--- |
| **Le Major de promo** | Ambitieux et agressif | *Dossier béton* | Proposé quand un rival tombe sur l'une de ses cases : **double le loyer** dû par ce rival |
| **Le Fêtard du BDE** | Chaotique et imprévisible | *Soirée mémorable* | Proposé lorsqu'il doit payer un loyer ou une taxe : **annule intégralement le paiement** |
| **Le Techos** | Calculateur et prudent | *Relance* | Proposé après le lancer de dés et avant déplacement : **relance les 2 dés** et garde le 2e résultat |

### 1.6 Le déroulement d'un tour

1. **Lancer des dés (2d6) :** le pion avance du total obtenu. Passer par **La Rentrée** (case 0) ou s'y arrêter **en avançant** rapporte **+150 €** *(un recul ou un envoi en Colle ne déclenche pas ce bonus)*.
2. **Résolution de la case d'arrivée :** achat d'un terrain libre, paiement d'un loyer, pioche d'une carte Événement, taxe, Foyer étudiant (+50 €) ou case spéciale.
3. **Double aux dés :** permet de rejouer **une seule fois** (sauf envoi en Colle ou faillite) ; un second double n'octroie pas de nouveau rejeu.
4. **Phase d'actions (améliorations) :** le joueur peut améliorer n'importe lequel de ses terrains en monopole (sans avoir besoin que son pion soit dessus), à raison d'un niveau maximum par terrain et par tour. La main passe ensuite au joueur suivant.

### 1.7 L'économie du campus

- **Achat :** un terrain libre doit être acheté immédiatement ou laissé libre pour les tours suivants.
- **Monopoles et étages :** posséder les 2 terrains d'un même groupe de couleur forme un monopole (loyer doublé et déblocage des améliorations). Pour un loyer de base $R$ :
  - Terrain nu : **$R$** · Monopole : **$2R$** · Niveau 1 : **$5R$** · Niveau 2 : **$12R$** · Niveau 3 : **$22R$**.
- **Gares & Compagnie :** les gares rapportent **25 €** (1 gare) ou **60 €** (2 gares). La *Machine à café* rapporte **$5 \times \text{somme des dés}$** du visiteur (~35 € en moyenne).
- **Ventes forcées :** il n'y a ni enchères, ni échanges, ni hypothèques. En cas de dette, le joueur revend ses biens à **50 % de leur prix d'achat** (les étages d'un terrain se vendent avant le terrain lui-même).

### 1.8 La Colle et les cartes Événement

- **La Colle (prison) :** on y est envoyé par la case *Rattrapage* ou par une carte ; le pion y est immédiatement transféré, le tour s'arrête et le bonus de La Rentrée n'est pas versé. Au tour suivant, le joueur choisit entre **payer 50 € (`P`)**, utiliser un **Billet d'absence (`B`)**, ou **passer un tour (`T`)**. La Colle dure au plus un tour et un propriétaire continue d'encaisser ses loyers.
- **Cartes Événement :** pioche aléatoire **sans remise** dans un paquet unique de 12 cartes (reconstitué une fois épuisé). Le *Billet d'absence* reste en main jusqu'à son utilisation (sortie gratuite de Colle ou annulation d'un loyer).

### 1.9 Les événements du semestre

À certains tours, un événement global (sans répétition dans la même partie) reste actif pendant **un tour de table** (annoncé par bannière + variation lumineuse) :

- **Journée portes ouvertes :** double tous les loyers de terrains ($\times 2$).
- **Grève du RER :** supprime le loyer des gares (`0 €`).
- **Soldes de la rentrée :** divise par deux le prix des améliorations (`-50 %`).
- **Forum entreprises :** verse `+20 €` par terrain possédé à la fin du tour de table.

### 1.10 La Roulette du BDE

Réservée au **niveau 3** : mise facultative de **50 €** sur un seul dé (la roue 3D de la case s'anime en parallèle).
- **1 ou 2 :** `0 €` · **3 ou 4 :** `100 €` · **5 ou 6 :** `200 €` → gain net moyen de **+50 €** par pari.

### 1.11 Victoire, défaite et score

- **Fin de partie :** à l'issue du dernier tour, celui qui possède la plus grande **fortune totale** l'emporte :
  $$\text{Fortune} = \text{Argent comptant} + \text{Prix d'achat des terrains} + \text{Coût des améliorations construites}$$
  En cas d'égalité, on départage par le nombre de biens, puis par l'argent comptant. La partie s'arrête plus tôt s'il ne reste qu'un joueur actif ou si le joueur humain fait faillite.
- **Faillite :** impossibilité de payer même après avoir tout revendu ; les biens retournent à la banque, libres et sans étage.
- **Score & Podium :** le score vaut la fortune du gagnant (**+50 pts par tour restant** en cas de victoire par élimination). L'écran de fin affiche le podium (`#1 Or`, `#2 Argent`, `#3 Bronze`), la barre empilée Cash / Terrains / Étages et les statistiques du semestre. Le meilleur score de chaque niveau est conservé localement.

---

## 2. Remarques particulières

### 2.1 Limites et bugs connus

- **Caméra et lisibilité :** l'angle d'inclinaison par défaut (`46°`) privilégie la lecture stratégique du plateau ; le ciel et l'horizon ne deviennent pleinement visibles qu'en inclinant la caméra au clic droit + glisser vertical (`18°` à `84°`). Les textes posés à plat sur les cases sont moins lisibles sous un angle très rasant, et au niveau 1 le panneau « Lancer les dés » peut ponctuellement chevaucher les cases du bord inférieur selon le cadrage.
- **Cohabitation des panneaux à droite :** ouvrir simultanément le panneau *Cerveau de l'IA* (`I`, IMGUI) et la fiche d'inspection d'une case 3D (clic gauche, UGUI) superpose les deux panneaux jusqu'à fermeture de l'un d'eux (`I`, `X` ou `Échap`).
- **Aspect visuel et audio :** tout étant généré 100 % procéduralement en C#, le rendu reste volontairement géométrique/stylisé (sans textures PBR haute définition) et la musique est une boucle générée par script (16 s) sans curseurs fins de volume séparés en jeu (uniquement Son global ON/OFF et Musique calme ON/OFF). Les textes utilisent la police intégrée `LegacyRuntime.ttf` plutôt que TextMeshPro SDF.
- **Périmètre fonctionnel :** pas de sauvegarde de partie en cours (seul le meilleur score par niveau est mémorisé dans `PlayerPrefs`), pas de multijoueur humain et pas de menu d'options graphiques (résolution / plein écran). Les valeurs économiques restent un premier équilibrage perfectible par simulations plus longues.
- **Intelligence artificielle — pas de planification à plusieurs coups :** l'IA (*Utility AI*) choisit la meilleure action au moment de la décision, à partir d'espérances calculées sur les tours restants. Elle ne simule ni ses propres coups futurs ni les décisions des rivaux : elle suppose que la répartition actuelle des terrains ne change pas (seul le terme de « blocage » estime ce qu'un rival gagnerait avec le terrain).
- **Intelligence artificielle — probabilités de passage approchées :** la propagation des probabilités tient compte de la somme de 2d6 et du renvoi de *Rattrapage* vers la Colle, mais ignore les cartes Événement qui déplacent le pion, et le rejeu sur double est compté comme un bonus moyen de 1/6 de passage par tour.
- **Intelligence artificielle — événements du semestre :** l'événement actif n'est pris en compte que pour le tour suivant (loyers doublés par la *Journée portes ouvertes*, gares à 0 pendant la *Grève du RER*, améliorations à moitié prix pendant les *Soldes*). L'IA n'anticipe pas les événements à venir, et le *Forum entreprises* (+20 € par terrain) n'entre pas dans ses calculs.
- **Intelligence artificielle — personnalités inégales :** en simulation (500 parties, plateau du niveau 2, trois IA de même difficulté Normale), le Major gagne 44 % des parties, le Techos 35 % et le Fêtard du BDE 21 %. Le Fêtard est volontairement chaotique (55 % de chances d'acheter, 30 % de construire), mais il est nettement plus faible que les deux autres.
- **Intelligence artificielle — équilibrage mesuré sur un seul plateau :** le simulateur (`Tools/AISimulation`) ne reproduit que le plateau de 20 cases du niveau 2. Les plateaux de 16 et 24 cases (groupe Or, Roulette du BDE) n'ont été vérifiés qu'en jeu et par des scénarios ciblés, pas par des campagnes de parties.
- **Intelligence artificielle — pouvoir du Techos « en colle » :** l'IA interprète la règle comme « relancer si le lancer mène à *Rattrapage* » (ou à un loyer d'au moins 60 €). C'est une interprétation de l'équipe.
- **Intelligence artificielle — rythme :** la pause de réflexion de l'IA (`aiPause`, 1,55 s par décision dans `Scene_Main`) est un champ privé du `TurnManager`, que la Vue modifie par réflexion. Elle n'est pas réglable par profil, et un renommage du champ casserait ce réglage sans erreur visible.

### 2.2 Pistes d'amélioration

- **Caméra et confort visuel :** contrôle au clavier de l'inclinaison verticale (*pitch*) et angle par défaut un peu plus rasant ; effets de particules URP (confettis de victoire, étincelles de construction, pièces sur loyers) ; verrouillage mutuel automatique entre le panneau *Cerveau de l'IA* (`I`) et l'inspecteur de case.
- **Interface et options :** menu d'options complet (curseurs Musique / SFX, résolution, plein écran, vitesse IA), migration des textes vers TextMeshPro (rendu SDF) et sauvegarde/reprise de partie.
- **Direction artistique et audio :** fenêtres éclairées et textures procédurales sur les façades des bâtiments, plusieurs thèmes musicaux calmes adaptés à l'ambiance du niveau (matin / crépuscule / nuit).
- **Jeu et IA :** campagnes de simulation élargies pour affiner l'équilibrage et mode multijoueur local (*hotseat*) ou réseau.
- **Probabilités de l'IA :** intégrer les 12 cartes Événement (recul de 3 cases, envoi en Colle, avance vers La Rentrée) et la vraie règle du double dans la matrice de transition, pour passer d'une approximation à une chaîne de Markov complète du plateau.
- **Simulateur :** générer les plateaux depuis les `LevelData` des trois niveaux plutôt que d'un plateau recopié à la main, afin d'équilibrer aussi les niveaux 1 et 3 (Roulette et groupe Or compris).
- **Équilibrage des personnalités :** renforcer le Fêtard du BDE (poids de blocage et de monopole, chance de construire) pour rapprocher son taux de victoire de ceux du Major et du Techos sans lui ôter son côté imprévisible, et régler les poids automatiquement (recherche par grille sur le simulateur).
- **Anticipation :** recherche à faible profondeur (*Expectiminimax* ou Monte-Carlo sur quelques lancers) pour les décisions lourdes, comme l'achat qui bloque un monopole adverse ou la dernière amélioration avant la fin, et prise en compte du *Forum entreprises*.
- **Expérience joueur :** pause de réflexion réglable par profil via une API publique du `TurnManager`, et difficulté adaptative selon l'écart de fortune avec le joueur humain.

---

## 3. Analyse technique

### 3.1 Partie de Franck : logique métier, données et création des niveaux

#### 3.1.1 Points techniques critiques
- **Architecture découplée pour le travail à trois :** `Model/` et `Core/` ignorent totalement la Vue et l'IA, et ne communiquent avec eux que via des données partagées et le bus d'événements.
- **Boucle de tour asynchrone :** un tour enchaîne des attentes (animation des dés, déplacement du pion, décision humaine bornée à 10 s, pause IA) sans jamais bloquer le thread principal.
- **Calcul multi-facteurs des loyers :** monopole, niveau d'amélioration, nombre de gares, somme des dés (Machine à café) et événement du semestre actif.
- **Faillite et ventes forcées :** gestion ordonnée de l'insolvabilité (étages avant terrains, à 50 %), puis remise à zéro du plateau avant l'émission de l'événement de faillite.
- **Équilibrage modifiable sans code et hasard loyal :** cartes tirées sans remise, événements de semestre uniques par partie.

#### 3.1.2 Outils mathématiques et algorithmiques retenus
- **Probabilités & espérance :** moyenne de `2d6 = 7` (~35 € pour la Machine à café), espérance nette de `+50 €` à la Roulette du BDE, croissance rapide des loyers (`R`, `2R`, `5R`, `12R`, `22R`).
- **Algorithmique :** tirage uniforme sans remise, automate à états (`TurnPhase`), coroutines Unity pour le séquencement, patron Observateur (`CampusEvents`), tri multicritère du vainqueur (fortune, nombre de biens, argent).

**Sources consultées :**
- [Introduction aux événements en C#](https://learn.microsoft.com/en-us/dotnet/csharp/events-overview) (patron Observateur, bus d'événements `CampusEvents`)
- [Attribut `RuntimeInitializeOnLoadMethod`](https://docs.unity3d.com/ScriptReference/RuntimeInitializeOnLoadMethodAttribute.html) (création automatique du décor au démarrage)
- [Événement `SceneManager.sceneLoaded`](https://docs.unity3d.com/ScriptReference/SceneManagement.SceneManager-sceneLoaded.html) (recréation du décor après chaque rechargement de scène)

J'ai également échangé avec Claude, l'assistant d'intelligence artificielle d'Anthropic, pour tout ce qui concerne la création des arbres et des autres éléments du décor.

#### 3.1.3 Recherche de plugins, bibliothèques et SDK
Unity fournit nativement `ScriptableObject`, les coroutines, l'Input System et URP. Les moteurs génériques de jeu de plateau et frameworks de machines à états / messagerie existants sur le marché dépassaient largement les besoins ciblés du projet.

**Sources consultées :**
- [Manuel Unity, `ScriptableObject`](https://docs.unity3d.com/6000.3/Documentation/Manual/class-ScriptableObject.html) (données des niveaux, des cartes et des personnages)

Aucun catalogue d'extensions n'a été parcouru, les outils intégrés à Unity suffisant. Pour le décor, j'ai échangé avec Claude (Anthropic), assistant d'intelligence artificielle.

#### 3.1.4 Choix d'implémentation
Développement maison (~1 500 lignes) pour `GameState`, `Player`, `BoardSquare`, `RentCalculator`, `TurnManager` et `CampusEvents`. Les règles spécifiques (Colle, Roulette, pouvoirs uniques, événements du semestre) auraient coûté plus d'adaptation sur un moteur générique qu'une écriture directe lisible par toute l'équipe et sans dépendance externe.

#### 3.1.5 Création des niveaux
Les trois plateaux (16, 20 et 24 cases) sont décrits par des `LevelData` et `SquareData` (`ScriptableObject`) générés automatiquement via le menu **Campus Tycoon > Données** (`CampusDataGenerator`) sans créer de doublon. Créer ou ajuster un niveau ne demande aucune ligne de code ; la vue 3D de Mohamed s'en sert directement comme source unique de vérité.

#### 3.1.6 Décor procédural
`CampusEnvironment.cs` génère procéduralement le sol, les arbres, les immeubles, les lampadaires, les étoiles, le ciel, le brouillard et l'éclairage selon le niveau (sans collider afin de ne gêner ni la caméra ni les clics sur les cases).

---

### 3.2 Partie de Mohamed : vue 3D, interface, scènes et audio

#### 3.2.1 Points techniques critiques
1. **Caméra orbitale fluide, anti-Gimbal-Lock et anti-collision (`OrbitalCamera.cs`) :** orbite libre autour de plateaux de taille variable (16 / 20 / 24 cases), zoom normalisé Windows/macOS/trackpad, sans blocage aux pôles ni sauts brusques au passage devant les grands bâtiments du plateau.
2. **Animation des pions sur trajectoires courbes (`PawnSplineMover.cs`) :** bonds case par case (avant/arrière) et parabole haute d'expulsion vers la Colle, synchronisés avec les coroutines du `TurnManager` et un multiplicateur de vitesse dynamique (Normal, IA rapide, Turbo).
3. **Lancer de dés 3D 100 % déterministe et interruptible (`ProceduralDiceRoller.cs`) :** garantir que les faces supérieures en 3D correspondent exactement aux tirages logiques `d1, d2` (ou 1 dé pour la Roulette), en $\le 2\text{ s}$ et ignorable instantanément au clic.
4. **Génération procédurale des plateaux et lisibilité spatiale (`ProceduralBoardGenerator.cs`, `ProceduralTileView.cs`, `ProceduralBuildingGenerator.cs`) :** construire 16/20/24 cases et 4 niveaux architecturaux (Niv. 0 à 3) depuis `LevelData` sans multiplier les matériaux, tout en rendant immédiatement lisible l'appartenance de chaque bien sur toute la carte (de jour comme de nuit et même quand une couleur joueur est proche d'une couleur de groupe).
5. **Interface UGUI complète, panneau des loyers et découplage MVC strict (`CampusHUDController.cs`, `CampusTileInspector.cs`, `CampusGameLauncher.cs`) :** interface responsive 16:9 / 16:10 (Menu Principal, HUD cliquable, décisions `O`/`N`, `P`/`B`/`T`, `[1..9]`, inspecteur 3D, panneau Loyers `[L]`, règles `[H]`, pause, podium + stats) sans toucher à `Core/` ni `Model/`, tout en sécurisant l'inclusion des assets dans le build Standalone `.exe`.
6. **Ambiance sonore et effets sonores 100 % autonomes (`CampusAudioManager.cs`) :** musique calme bouclée sans coupure + 13 effets sonores abonnés aux événements du jeu, sans aucun fichier audio externe.

#### 3.2.2 Outils mathématiques et algorithmiques retenus

- **Quaternions et coordonnées sphériques (`OrbitalCamera`, `ProceduralDiceRoller`) :** l'orientation orbitale est construite par composition de quaternions $Q = Q_{\text{yaw}} \cdot Q_{\text{pitch}}$ (inclinaison bornée entre $18^\circ$ et $84^\circ$ pour éviter le *Gimbal Lock*). Pour les dés, une table de 6 quaternions cibles amène exactement la face souhaitée vers $+Y$, interpolée via `Quaternion.Slerp` pendant la rotation.
- **Lissage indépendant du framerate :** plutôt qu'un simple `Lerp(a, b, k * dt)` qui dépend du nombre d'images par seconde, tous les lissages (caméra, zoom, transitions) utilisent un amortissement exponentiel :
  $$f = 1 - e^{-\lambda \Delta t}$$
  ce qui garantit un comportement identique à 30, 60 ou 144 FPS.
- **Courbes de Bézier quadratiques (`PawnSplineMover`) :** chaque saut de pion case par case (et la grande parabole d'expulsion vers la Colle) suit une courbe de Bézier quadratique avec son vecteur tangent pour orienter le pion dans le sens du mouvement :
  $$B(t) = (1 - t)^2 P_0 + 2(1 - t)t P_1 + t^2 P_2 \qquad \text{et} \qquad B'(t) = 2(1 - t)(P_1 - P_0) + 2t(P_2 - P_1)$$
- **Courbes de rebond et d'animation :** le rebond des dés combine deux arches sinusoïdales $h(u) = \sin(\pi u)$ (rebond principal puis second rebond amorti à 25 %), et l'apparition/amélioration d'un bâtiment utilise une courbe cubique `EaseOutBack` pour un léger effet ressort.
- **Maillages procéduraux et optimisation :** génération des cases et des bâtiments par script (`Mesh` à plusieurs sous-maillages) en partageant un seul matériau URP coloré via `MaterialPropertyBlock`, ce qui évite de dupliquer les matériaux en mémoire.
- **Raycast, SphereCast, Billboard et couleurs HSV :** détection du clic sur une case 3D par `Physics.Raycast` (en ignorant les clics sur l'UI), anti-collision caméra via `Physics.SphereCastAll`, redimensionnement automatique du texte sur les cases, badges propriétaires orientés face caméra (`Unlit` pour rester lisibles de nuit) et léger éclaircissement des couleurs des joueurs en HSV pour mieux les distinguer du plateau.
- **Audio généré par script (`CampusAudioManager`) :** effets sonores courts et boucle musicale calme créés directement en code via `AudioClip.Create` (notes simples avec fondu progressif), sans embarquer de fichiers audio externes.
- **Découplage événementiel et UI :** abonnement à `CampusEvents` (patron Observateur) pour mettre à jour le HUD, les sons et le plateau en direct, et panneau des loyers `[L]` alimenté directement par `RentCalculator.Rent`.

**URLs consultées (mathématiques & algorithmique) :**
- Courbes de Bézier : https://en.wikipedia.org/wiki/B%C3%A9zier_curve
- Lissage indépendant du framerate (*Rory Driscoll*) : http://www.rorydriscoll.com/2016/03/07/frame-rate-independent-damping-using-lerp
- Fonctions d'easing (`EaseOutBack`) : https://easings.net/
- Unity Scripting API — `Quaternion.Slerp` : https://docs.unity3d.com/ScriptReference/Quaternion.Slerp.html
- Unity Scripting API — `Mesh` : https://docs.unity3d.com/ScriptReference/Mesh.html
- Unity Scripting API — `MaterialPropertyBlock` : https://docs.unity3d.com/ScriptReference/MaterialPropertyBlock.html
- Unity Scripting API — `Physics.SphereCastAll` : https://docs.unity3d.com/ScriptReference/Physics.SphereCastAll.html
- Unity Scripting API — `AudioClip.Create` : https://docs.unity3d.com/ScriptReference/AudioClip.Create.html
- Unity Scripting API — `Color.RGBToHSV` : https://docs.unity3d.com/ScriptReference/Color.RGBToHSV.html

#### 3.2.3 Recherche de plugins, bibliothèques et SDK existants

| Outil / Plugin | Domaine | Modèle | URL officielle |
| :--- | :--- | :--- | :--- |
| **Unity Cinemachine** | Caméra orbitale, amortissement, collisions | Gratuit (officiel) | https://docs.unity3d.com/Manual/com.unity.cinemachine.html |
| **Unity Splines** | Trajectoires Bézier / Catmull-Rom | Gratuit (officiel) | https://docs.unity3d.com/Manual/com.unity.splines.html |
| **DOTween** (*Demigiant*) | Tweening d'animations et d'UI | Gratuit / Pro payant | https://dotween.demigiant.com/ |
| **PrimeTween** | Tweening léger open-source | Gratuit (open-source) | https://github.com/KyryloKuzyk/PrimeTween |
| **Unity ProBuilder** | Modélisation géométrique in-editor | Gratuit (officiel) | https://docs.unity3d.com/Manual/com.unity.probuilder.html |
| **Kenney Assets** | Packs 3D low-poly et UI | Gratuit (CC0) | https://kenney.nl/ |
| **Unity UI Toolkit** | UI déclarative UXML / USS | Gratuit (natif Unity) | https://docs.unity3d.com/Manual/UIE-Transitioning-From-UGUI.html |
| **FMOD for Unity** | Middleware audio interactif | Gratuit (indés/étudiants) | https://www.fmod.com/ |
| **Wwise** (*Audiokinetic*) | Moteur audio avancé | Gratuit (non commercial) | https://www.audiokinetic.com/ |
| **Bfxr** | Générateur d'effets sonores WAV | Gratuit | https://www.bfxr.net/ |

#### 3.2.4 Choix d'implémentation (code maison vs plugins)

J'ai choisi de coder moi-même la couche Vue en C# (12 scripts dans `Assets/Scripts/View/`) en m'appuyant uniquement sur les outils natifs de Unity 6 (URP, UGUI, Input System, Physics et AudioSource), sans importer de plugin externe.

- **Mieux adapté aux besoins du jeu :** pour garantir un lancer de dés toujours fidèle au résultat logique (en moins de 2 s et ignorable au clic) et un plateau généré directement depuis `LevelData` (16, 20 ou 24 cases), des scripts sur mesure étaient plus simples et plus fiables que l'adaptation d'outils génériques.
- **Projet léger et sans dépendance :** se passer de plugins tiers (Cinemachine, DOTween, FMOD, packs 3D) garde une archive propre, sans problème de licence ni risque de casse au moment du build.
- **Moins de conflits Git en équipe :** construire l'interface UGUI par script évite de modifier sans cesse `Scene_Main.unity` et facilite le travail en parallèle avec Franck et Malick.
- **Intérêt pédagogique :** implémenter directement la caméra orbitale, les courbes de Bézier et les maillages procéduraux permet de comprendre réellement leur fonctionnement plutôt que d'utiliser un plugin clé en main.

---

### 3.3 Partie de Malick : intelligence artificielle

#### 3.3.1 Points techniques critiques
1. **Un seul cerveau, trois personnalités, trois difficultés (`AIBrain`, `AIParameters`, `AIProfile`) :** les trois rivaux partagent le même code. Leur personnalité tient dans un jeu de paramètres : chance d'achat, réserve de trésorerie, chance de construire, seuil et probabilité de déclenchement du pouvoir, ainsi que quatre poids de la fonction d'utilité (revenu, blocage, monopole, risque). Ces paramètres se règlent dans l'Inspector via les `ScriptableObject` `AI_Major`, `AI_Partygoer` et `AI_Techie` (`Assets/Data/AI`, créés par le menu **Campus Tycoon > IA > Créer les profils par défaut**). `AIDifficultyModifier` les module ensuite selon le niveau. En Facile : −30 points de chance d'achat, réserve nulle, pouvoir une fois sur deux, aucun blocage. En Difficile : +10 points, réserve +50 %, pouvoir au meilleur moment et vente forcée « intelligente » ; le Techos y remplace sa règle « terrain rentable » par le score complet tout en gardant sa réserve de 300 €.
2. **Découplage strict avec la logique (`AISnapshotBuilder`, `AIGameSnapshot`) :** l'IA ne lit ni la scène ni le modèle. Le `TurnManager` lui passe une photo en lecture seule, `AISnapshotBuilder.Build(GameState)`, puis appelle la méthode de `AIController` qui correspond à l'étape du tour : `DecideBuy`, `DecideUpgrades`, `DecideDetention`, `ShouldUseTicketOnRent`, `DecidePower`, `ChooseFreeUpgrade`, `DecideRoulette` ou `ChooseAssetsToSell`. L'IA ne modifie jamais l'état : la logique applique la décision et la revérifie.
3. **Cœur en C# pur, testable hors Unity :** `AIBrain`, `UtilityScorer`, `RentEstimator` et `BoardProbabilities` ne dépendent pas de `UnityEngine`. Le banc d'essai `Tools/AISimulation` (projet .NET 8) les compile avec de petits remplaçants de `UnityEngine` et vérifie **96 scénarios automatisés** : 44 sur les décisions, 14 sur le pont avec le modèle, 19 sur les répliques et 19 sur le panneau *Cerveau*. Il simule ensuite des parties complètes entre IA (500 parties par configuration en une douzaine de secondes, graines fixes pour des résultats reproductibles).
4. **Difficulté vérifiée par la mesure :** sur le plateau du niveau 2, un personnage joué en Facile, Normal puis Difficile contre deux rivaux en Normal voit son taux de victoire monter à chaque cran : Major 30 → 46 → 51 %, Techos 26 → 38 → 44 %, Fêtard 9 → 16 → 25 % (500 parties par case). C'est aussi par simulation qu'a été tranché le passage du Techos au score complet en Difficile.
5. **Décisions explicables (`AIDecision`, `AIDecisionLog`, `AIBrainPanel`) :** chaque décision est renvoyée avec son action, son score et une justification lisible (par exemple « Amphi B : revenu espéré +77, blocage rival 25, complète le monopole, risque -0 »). Le panneau **Cerveau de l'IA** (`I`, IMGUI) s'ajoute tout seul au lancement, sans modifier de scène. Il affiche les réglages de chaque rival et ses dernières décisions, et il n'a qu'un accès en lecture : il n'influence jamais la partie.
6. **Cohérence des règles entre logique et IA :** les tables que l'IA réutilise, comme le barème de la Roulette (`UtilityScorer.RoulettePayouts` = `TurnManager.roulettePayouts`) et les multiplicateurs de loyers, sont couvertes par des scénarios. L'IA calcule donc sur les mêmes règles que le jeu.
7. **Personnalité à l'écran (`AIBarks`, `AIBarkController`) :** répliques propres à chaque personnage (achat, monopole, amélioration, loyer encaissé ou payé, Colle, pouvoir, faillite), déclenchées par abonnement à `CampusEvents`. Un délai d'au moins 3 s sépare deux répliques ordinaires ; les moments forts passent toujours.

#### 3.3.2 Outils mathématiques et algorithmiques retenus

- **Utility AI (théorie de l'utilité) :** à chaque décision, l'IA élimine les actions illégales, applique sa contrainte de réserve, donne un score à chaque action restante et garde la meilleure. La personnalité s'applique en dernier, par un tirage aléatoire comparé à la chance d'achat, de construction ou de pouvoir du profil. Le tirage ne peut que faire renoncer à une bonne action, jamais en faire prendre une mauvaise.
- **Score d'achat :**
  $$U_{\text{achat}} = w_{\text{rev}}\,\Delta\text{Revenu} + w_{\text{bloc}}\,\max_{\text{rivaux}}\Delta\text{Revenu}_{\text{rival}} + w_{\text{mono}}\,\text{Potentiel}_{\text{N1}} - \Delta\text{Risque}$$
  $\Delta\text{Revenu}$ est le revenu locatif espéré gagné grâce au terrain, synergies de monopole et de gares comprises. Le terme de blocage mesure ce que le meilleur rival aurait gagné avec ce terrain. Le potentiel compte le revenu supplémentaire si l'achat complète un groupe et que ses terrains passent au niveau 1. Le prix n'est volontairement **pas soustrait** : la fortune finale compte le prix des terrains, donc acheter ne fait pas baisser la fortune. Le vrai coût est le risque de devoir revendre à 50 %, mesuré par la pénalité de liquidité.
- **Revenu locatif espéré :** $\text{Revenu} = \sum_{\text{rivaux}} \sum_{k=1}^{T_{\text{rival}}} \sum_{s} P_k(s) \times \text{Loyer}(s)$. Ici $P_k(s)$ est le nombre moyen d'arrêts du rival sur la case $s$ à son $k$-ième tour restant, calculé depuis sa position réelle. Le loyer suit les règles ($R$, $2R$ en monopole, $5R$ / $12R$ / $22R$ selon le niveau, 25 ou 60 € pour les gares, $5 \times 7 = 35$ € en moyenne pour la Machine à café), et l'événement actif ne compte que pour le prochain tour.
- **Probabilités de déplacement (chaîne de Markov approchée, `BoardProbabilities`) :** la distribution de la somme de 2d6 n'est pas uniforme ($P(7) = 6/36$, $P(2) = P(12) = 1/36$). La position de chaque rival est propagée tour par tour comme une distribution de probabilité sur les cases : $\pi_{k+1}(j) = \sum_i \pi_k(i)\,P(\text{2d6} = j - i \bmod N)$. La masse qui tombe sur *Rattrapage* est renvoyée sur la Colle, et le rejeu sur double ajoute un bonus moyen de $1/6$ de passage par tour. Ce calcul remplace l'approximation uniforme $1/N$ du premier document de conception.
- **Pénalité de liquidité :** $\text{Pénalité}(m) = w_{\text{risque}} \times 0{,}5 \times \max\big(0,\ E[\text{dépenses sur 2 tours}] + 0{,}5 \times \text{Loyer adverse max} - m\big)$, où $m$ est l'argent restant après l'action. Le facteur 0,5 représente la perte subie en revendant à la banque. Une action est pénalisée de $\Delta\text{Risque} = \text{Pénalité}(m - \text{coût}) - \text{Pénalité}(m)$.
- **Gain marginal pour les améliorations :** $U_{\text{étage}} = w_{\text{rev}} \times (\text{Revenu}_{\text{après}} - \text{Revenu}_{\text{avant}}) - \Delta\text{Risque}$, avec le coût divisé par deux pendant les *Soldes*. Le choix est glouton : l'IA améliore le meilleur terrain, recalcule les scores avec l'argent restant, puis recommence, à raison d'un niveau par terrain et par tour.
- **Espérance mathématique pour les autres décisions :**
  - Roulette du BDE : $E = \frac{0+0+100+100+200+200}{6} - 50 = +50$ €, moins la hausse du risque.
  - Sortie de Colle : valeur espérée d'un lancer depuis la Colle (passage par La Rentrée, cartes valant +25 € en moyenne sur le paquet de 12, envoi en Colle compté −40 €), comparée à l'amende de 50 €, à la valeur du billet gardé et au coût d'un déplacement perdu.
  - *Relance* du Techos : en Difficile, il relance si un nouveau lancer vaut au moins 20 € de plus que la case d'arrivée.
- **Vente forcée :** tri glouton qui vend d'abord ce qui vaut le moins, étages avant terrains, à 50 %. En Difficile, l'IA vend d'abord ce qui fait perdre le moins de revenu futur par euro récupéré.
- **Aléa contrôlé et reproductible :** générateur `System.Random` initialisé par une graine, fixe dans le simulateur et différente pour chaque rival.

**URLs consultées (mathématiques & algorithmique) :**
- *Game AI Pro*, chap. 9 — *An Introduction to Utility Theory* (D. Graham) : http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter09_An_Introduction_to_Utility_Theory.pdf
- *Game AI Pro 2*, chap. 3 — *Dual-Utility Reasoning* (K. Dill) : https://www.oreilly.com/library/view/game-ai-pro/9781482254792/K23980_C003.xhtml
- I. Stewart, *How Fair is Monopoly?* (chaînes de Markov) : https://legacy-www.math.harvard.edu/archive/21b_fall_05/Articles/howfairismonopoly.pdf
- I. Stewart, *Monopoly Revisited* : https://abel.math.harvard.edu/archive/21b_fall_05/Articles/monopolyrevisited.pdf
- *Using Board Games and Mathematica to Teach the Fundamentals of Finite Stationary Markov Chains* (arXiv) : https://arxiv.org/pdf/1410.1107
- Chaîne de Markov (Wikipédia) : https://fr.wikipedia.org/wiki/Cha%C3%AEne_de_Markov
- Unity Manual — `ScriptableObject` : https://docs.unity3d.com/Manual/class-ScriptableObject.html

#### 3.3.3 Recherche de plugins, bibliothèques et SDK existants

| Outil / Plugin | Approche | Modèle | URL officielle |
| :--- | :--- | :--- | :--- |
| **Unity ML-Agents** | Apprentissage par renforcement | Gratuit (open-source, officiel) | https://github.com/Unity-Technologies/ml-agents |
| **Unity Behavior** | Arbres de comportement graphiques | Gratuit (officiel) | https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html |
| **Behavior Designer** (*Opsive*) | Arbres de comportement | Payant | https://opsive.com/assets/behavior-designer/ |
| **NodeCanvas** (*ParadoxNotion*) | Arbres de comportement / FSM | Payant | https://nodecanvas.paradoxnotion.com/ |
| **Apex Utility AI** | Utility AI avec éditeur visuel | Abonnement — plus maintenu (incompatible au-delà d'Unity 2019) | https://assetstore.unity.com/packages/tools/visual-scripting/apex-utility-ai-personal-edition-56306 |
| **Utility Intelligence** | Framework Utility AI pour Unity 6 | Payant | https://assetstore.unity.com/packages/tools/behavior-ai/utility-intelligence-a-robust-and-powerful-utility-ai-framework-276632 |
| **Utility AI Framework** | Framework Utility AI léger | Payant | https://assetstore.unity.com/packages/tools/behavior-ai/utility-ai-framework-242696 |

#### 3.3.4 Choix d'implémentation (code maison vs plugins)

J'ai écrit l'IA moi-même en C#, sans plugin : environ 2 200 lignes réparties en 14 scripts dans `Assets/Scripts/IA/`, plus le banc d'essai `Tools/AISimulation`. L'architecture est une *Utility AI* maison.

- **Adaptée à un jeu de plateau au tour par tour :** les arbres de comportement (Unity Behavior, Behavior Designer, NodeCanvas) sont pensés pour des PNJ temps réel (déplacement, perception, combat). Ici, chaque décision est un choix discret entre quelques actions légales (acheter ou non, quel terrain améliorer, quel bien vendre). Une fonction de score par action est plus simple, plus lisible et directement comparable.
- **Pas d'apprentissage nécessaire :** ML-Agents aurait demandé un environnement Python, de longues sessions d'entraînement et un modèle difficile à expliquer, pour un jeu de moins de 15 minutes dont les règles ont changé jusqu'à la fin du projet (barème de la Roulette, pouvoirs). Une IA à règles se réajuste en modifiant un `AIProfile` dans l'Inspector, sans réentraîner.
- **Explicabilité :** chaque décision produit un score et une justification affichables dans le panneau *Cerveau de l'IA*, ce qu'un réseau de neurones ou un graphe tiers ne fournit pas aussi directement.
- **Frameworks Utility AI existants écartés :** Apex Utility AI n'est plus maintenu, et les frameworks récents sont payants et surdimensionnés (éditeurs visuels, ECS) pour une dizaine de types de décisions. Les intégrer aurait ajouté une dépendance de licence et un risque au moment du build `.exe`.
- **Testable et mesurable :** comme le cœur de l'IA est en C# pur et ne lit qu'une photo de l'état du jeu, il tourne hors d'Unity. C'est ce qui permet les 96 scénarios de test et les campagnes de 500 parties en quelques secondes qui ont servi à régler les profils.

---

## 4. Origine des assets

| Partie | Catégorie d'assets | Origine / Site | Gratuit / Payant |
| :--- | :--- | :--- | :--- |
| **Franck** | Données (`LevelData`, `SquareData`, etc.) et décor (`CampusEnvironment`) | Créés par l'équipe (`ScriptableObject` + primitives Unity colorées par script) — aucun asset externe | Gratuit (natif Unity 6) |
| **Mohamed** | Modèles 3D (plateau, cases, bâtiments Niv. 0–3, cour, gares, café, roulette, pions, accessoires, dés, cadres & badges) | 100 % générés procéduralement en C# via `Mesh` et primitives natives Unity `6000.3.10f1` | Gratuit (natif Unity 6) |
| **Mohamed** | Matériaux & shaders (`Mat_Campus_URP.mat`, `Mat_Building.mat`) | Créés par l'équipe avec les shaders officiels `Universal Render Pipeline/Lit` et `Unlit` (`com.unity.render-pipelines.universal`) | Gratuit (officiel Unity) |
| **Mohamed** | Portraits & polices UI | Portraits vectoriels générés en mémoire dans des `Texture2D` ; police intégrée Unity `LegacyRuntime.ttf` (repli polices système) | Gratuit (natif Unity / OS) |
| **Mohamed** | Musique & effets sonores | 100 % générés par script en C# dans `CampusAudioManager.cs` (boucle musicale calme 16 s + 13 effets sonores) — zéro fichier audio externe | Gratuit (code maison) |
| **Malick** | Profils d'IA (`AIProfile`), répliques des rivaux et panneau *Cerveau de l'IA* | Créés par l'équipe : `ScriptableObject` générés par script éditeur, textes des répliques écrits à la main, panneau dessiné en IMGUI natif Unity — aucun asset externe (ni icône, ni sprite, ni modèle entraîné) | Gratuit (code maison / natif Unity 6) |

---

## 5. Captures d'écran

| Fichier | Type | Description |
| :--- | :---: | :--- |
| [`Screenshot_MatimbaFarahDjire_1.png`](Screenshots/Screenshot_MatimbaFarahDjire_1.png) | In-game | Menu principal par-dessus le plateau et son décor : choix du niveau et du personnage, bouton « Lancer la partie » |
| [`Screenshot_MatimbaFarahDjire_2.png`](Screenshots/Screenshot_MatimbaFarahDjire_2.png) | In-game | Niveau 2 « Mi-semestre » au tour 5 : badges flottants « VOUS », « IA 1 » et « IA 2 » au-dessus des terrains achetés, cadres bi-contraste par propriétaire et dés au centre du campus |
| [`Screenshot_MatimbaFarahDjire_3.png`](Screenshots/Screenshot_MatimbaFarahDjire_3.png) | In-game | Panneau « Loyers & Patrimoine » (`[L]`) sur l'onglet du joueur : biens possédés, loyers actuels, prochain palier et synthèse financière |
| [`Screenshot_MatimbaFarahDjire_4.png`](Screenshots/Screenshot_MatimbaFarahDjire_4.png) | In-game | Panneau « Loyers & Patrimoine » (`[L]`) sur l'onglet d'un rival IA (*IA 2 · Le Techos* possédant les 2 gares), pour comparer son patrimoine avec le sien |
| [`Screenshot_MatimbaFarahDjire_5.png`](Screenshots/Screenshot_MatimbaFarahDjire_5.png) | In-game | Niveau 2 en partie avancée (tour 8) : terrains possédés par chacun, badges de propriété et premier bâtiment de niveau 1 construit (`VOUS · N1`) |
| [`Screenshot_MatimbaFarahDjire_6.png`](Screenshots/Screenshot_MatimbaFarahDjire_6.png) | In-game | Niveau 3 « Semestre en folie » de nuit, avec l'annonce de l'événement du semestre « Grève du RER », les lampadaires allumés et les badges de propriété |
| [`Screenshot_MatimbaFarahDjire_7.png`](Screenshots/Screenshot_MatimbaFarahDjire_7.png) | In-game | Panneau « Loyers & Patrimoine » au niveau 3, avec l'alerte d'événement actif (*Grève du RER : loyers des gares temporairement à 0 €*) |
| [`Screenshot_MatimbaFarahDjire_8.png`](Screenshots/Screenshot_MatimbaFarahDjire_8.png) | In-game | Niveau 2 « Mi-semestre » en vue orbitale diagonale : rotation de la caméra autour du plateau, pions sur La Rentrée et immeubles éclairés en arrière-plan |
| [`Screenshot_MatimbaFarahDjire_9.png`](Screenshots/Screenshot_MatimbaFarahDjire_9.png) | In-game | Niveau 2 « Mi-semestre » en vue rasante inclinée : mise en valeur du ciel crépusculaire, des arbres, des lampadaires et des immeubles du décor procédural |
| [`Screenshot_MatimbaFarahDjire_10.jpg`](Screenshots/Screenshot_MatimbaFarahDjire_10.jpg) | Technique (Éditeur) | Capture technique dans l'éditeur Unity (`Scene_Main` : vue Scène avec Gizmos et axes, Hiérarchie, fenêtre Projet sur `Assets/Scripts/Model` et Inspecteur de `ProceduralBoardGenerator`) |
