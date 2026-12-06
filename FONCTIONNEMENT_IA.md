# Campus Tycoon — Fonctionnement des IA

Les deux rivaux de Campus Tycoon sont pilotés par une **Utility AI** : à chaque décision, l'IA calcule un score chiffré pour chaque action légale, puis sa personnalité décide si elle passe à l'acte. Le calcul est déterministe ; seule la personnalité (chances d'achat, de construction, de pouvoir) ajoute de l'aléatoire.

Ce document décrit le code fusionné sur `main` au commit `168ed6a` (1er décembre 2026), dossier `Assets/Scripts/IA/` (15 fichiers, environ 2 300 lignes) et profils `Assets/Data/AI/`. Toutes les valeurs citées viennent de ce code.

Trois principes structurent l'IA :

- **L'IA ne touche jamais la partie.** Elle reçoit une photo en lecture seule (`AIGameSnapshot`), renvoie une décision (`AIDecision` : action, case, score, justification), et le `TurnManager` l'applique.
- **Le cœur est en C# pur.** `AIBrain`, `UtilityScorer`, `RentEstimator` et `BoardProbabilities` ne dépendent pas d'Unity : on les teste et on les simule hors de l'éditeur.
- **Chaque décision s'explique.** Le texte de justification alimente la console, le panneau « cerveau de l'IA » (touche `I`) et sert pour la soutenance.

## Architecture

![Architecture de l'IA : de la photo de la partie à la décision](FONCTIONNEMENT_IA_architecture.png)

Le `TurnManager` construit la photo avec `AISnapshotBuilder.Build(State)`, appelle la méthode `Decide…` de l'`AIController` du rival concerné, puis applique lui-même le résultat. Seul le cadre du bas fait les calculs, et il ne dépend pas d'Unity.

| Fichier (`Assets/Scripts/IA/`) | Rôle |
| --- | --- |
| `AISnapshotBuilder.cs` | Convertit l'état réel (`GameState`, cases, joueurs) en `AIGameSnapshot`, avec les tours restants de chaque joueur. |
| `AIGameSnapshot.cs` | Photo en lecture seule : cases (`SquareInfo`), joueurs (`PlayerInfo`), propriétaires, niveaux, événement actif. Se clone pour simuler. |
| `AIController.cs` | Composant Unity, un par rival. Construit le cerveau à partir du profil et de la difficulté, journalise, émet `DecisionMade`. |
| `AIProfile.cs` | ScriptableObject réglable dans l'Inspector (assets `Assets/Data/AI/`). |
| `AIParameters.cs` | Paramètres effectifs, valeurs par défaut des 3 personnages et `AIDifficultyModifier`. |
| `AIDecision.cs` | Types de décision (13 actions), contexte d'un pouvoir (`PowerContext`). |
| `AIBrain.cs` | Une méthode par décision ; applique réserve et personnalité. |
| `UtilityScorer.cs` | Scores d'achat, d'amélioration, de colle, de Roulette ; pénalité de liquidité ; plan de vente forcée. |
| `RentEstimator.cs` | Loyers, revenus et dépenses espérés, plus gros loyers. |
| `BoardProbabilities.cs` | Loi de 2d6 et probabilités d'arrivée tour par tour. |
| `AIBarks.cs`, `AIBarkController.cs` | Répliques des personnages. |
| `AIDecisionLog.cs`, `AIBrainPanel.cs` | Panneau « cerveau de l'IA ». |
| `Editor/AIProfileMenu.cs` | Menu de l'éditeur qui crée les profils par défaut. |

## Les trois personnalités

Les trois IA partagent le même moteur de calcul ; seuls leurs paramètres changent. Les valeurs ci-dessous sont celles du niveau 2 (difficulté Normale), définies dans `AIParameters.Defaults` et recopiées dans les assets `AI_Major`, `AI_Partygoer` et `AI_Techie`.

| Paramètre | Major (ambitieux) | Fêtard (chaotique) | Techos (prudent) |
| --- | --- | --- | --- |
| Pouvoir | Dossier béton : double un loyer encaissé | Soirée mémorable : annule un loyer ou une taxe | Relance : relance les dés |
| Chance d'acheter | 90 % | 55 % | 100 %, seulement si « rentable » |
| Réserve à conserver | 50 | 0 | 300 |
| Chance de construire | 100 % | 30 % | 100 % |
| Seuil du pouvoir | 40 | 30 | 60 |
| Chance d'utiliser le pouvoir | 100 % | 25 % | 100 % |
| Chance de jouer à la Roulette | 50 % | 100 % | 100 % |
| Poids revenu | 1 | 1 | 1 |
| Poids blocage d'un rival | 0,8 | 0,2 | 0,5 |
| Poids monopole | 0,8 | 0,3 | 0,6 |
| Poids risque (liquidités) | 0,6 | 0,3 | 1,5 |

Pour le Techos, un terrain est « rentable » s'il s'agit d'une gare, ou d'un terrain dont aucun rival ne possède déjà une case du même groupe (`IsProfitableForTechie`).

Chaque profil se règle dans l'Inspector (`AIProfile`, ScriptableObject). Le menu contextuel « Charger les valeurs du document de règles » remet les valeurs par défaut. Si aucun asset n'est assigné, `AIController` crée le profil à la volée avec ces mêmes valeurs.

## Effet de la difficulté

La difficulté vient du niveau (`LevelData.Difficulty`) : Facile au niveau 1, Normale au niveau 2, Difficile au niveau 3. `AIDifficultyModifier.Apply` transforme les paramètres de base ; le niveau 2 les garde tels quels.

| Réglage | Facile (niveau 1) | Normale (niveau 2) | Difficile (niveau 3) |
| --- | --- | --- | --- |
| Chance d'acheter | −30 points | inchangée | +10 points (max 100 %) |
| Réserve | 0 | inchangée | ×1,5 (Techos : reste 300) |
| Chance d'utiliser le pouvoir | ÷2 | inchangée | remplacée par le « meilleur moment » |
| Poids blocage | 0 | inchangé | inchangé |
| Poids monopole | ÷2 | inchangé | inchangé |
| Pouvoir intelligent (`SmartPower`) | non | non | oui |
| Vente forcée intelligente (`SmartSelling`) | non | non | oui |
| Règle « rentable » du Techos | oui | oui | non : score complet |

Au niveau 3, le Techos abandonne la règle simple « terrain rentable » et achète selon le score complet de l'IA (décision d'équipe du 3 novembre). Mesuré au simulateur, ce choix fait passer son taux de victoire de 34 % à 42 %.

## Les briques de calcul

Toutes les décisions reposent sur trois calculs : où les joueurs vont s'arrêter, combien les loyers rapporteront d'ici la fin, et quel risque on court à dépenser son argent.

### Probabilités d'arrivée (`BoardProbabilities`)

- La loi de 2d6 est calculée exactement (7 a une chance sur 6, 2 et 12 une chance sur 36). Elle remplace l'approximation uniforme 1/N du premier jet.
- `LandingByTurn` propage la position d'un joueur tour après tour et donne, pour chaque tour à venir, le nombre moyen d'arrivées sur chaque case.
- La case Rattrapage renvoie le pion en colle avant le tour suivant.
- Le rejeu sur double est compté comme un bonus moyen de 1/6 d'arrivée par tour.

### Loyers et revenus espérés (`RentEstimator`)

- `Rent` applique les règles : terrain = loyer de base, doublé en monopole, puis loyers des niveaux 1 à 3 ; gare = selon le nombre de gares possédées ; Machine à café = multiplicateur × 7 (moyenne de 2d6).
- Les événements du semestre sont pris en compte pour le prochain tour seulement : Journée portes ouvertes double les loyers des terrains, Grève des transports annule ceux des gares.
- `ExpectedIncome` additionne, pour chaque adversaire et chaque tour qu'il lui reste, probabilité d'arrivée × loyer. Le revenu dépend donc du nombre de tours restants : un terrain vaut moins en fin de partie.
- Toutes ces fonctions acceptent une répartition de propriétaires et de niveaux hypothétique. L'IA compare ainsi « avant » et « après » une action sans toucher à la partie.
- `ExpectedPayments` estime les dépenses de l'IA (loyers adverses et taxes) sur ses 2 prochains tours ; `MaxRentAgainst` donne le plus gros loyer qu'un rival peut lui réclamer.

### Pénalité de liquidité (`UtilityScorer.LiquidityPenalty`)

Dans Campus Tycoon, la fortune finale compte le prix d'achat des terrains et des améliorations. Acheter ne fait donc pas baisser la fortune : le vrai coût est le risque de devoir revendre à 50 % faute d'argent. C'est pourquoi le prix n'est pas soustrait du score, contrairement au premier jet du PDF.

```math
\text{exposition} = \text{dépenses espérées sur 2 tours} + 0{,}5 \times \text{plus gros loyer adverse}
```

```math
\text{pénalité} = \text{poids risque} \times 0{,}5 \times \max(0,\ \text{exposition} - \text{argent restant})
```

Le manque est compté à 50 %, la perte subie en revendant à la banque. Le coût d'une action est la hausse de cette pénalité (`RiskDelta`). Un argent restant négatif donne une pénalité quasi infinie.

En plus de cette pénalité continue, `RespectsReserve` impose une règle stricte : après un achat, une amélioration ou une mise, il doit rester au moins la réserve du profil.

## Les décisions une par une

Chaque décision suit le même ordre dans `AIBrain` : éliminer les actions illégales, appliquer la réserve, calculer le score, puis tirer la personnalité. Le tableau donne où le `TurnManager` appelle l'IA ; le détail suit.

| Décision | Moment dans le tour | Méthode de `AIController` | Retour |
| --- | --- | --- | --- |
| Acheter un terrain libre | Arrivée sur une case achetable | `DecideBuy` | `Buy` ou `Pass` |
| Améliorer | Phase d'actions facultatives | `DecideUpgrades` | liste ordonnée d'`Upgrade` |
| Sortir de colle | Début de tour en colle | `DecideDetention` | attendre, payer, billet |
| Billet sur un loyer | Loyer à payer | `ShouldUseTicketOnRent` | oui / non |
| Pouvoir | Loyer, taxe ou lancer de dés | `DecidePower` | `UsePower` ou `KeepPower` |
| Vente forcée | Dette supérieure à l'argent | `ChooseAssetsToSell` | liste ordonnée de ventes |
| Roulette du BDE | Arrivée sur la Roulette (niveau 3) | `DecideRoulette` | jouer ou non |
| Amélioration offerte | Carte Événement | `ChooseFreeUpgrade` | case, ou −1 |

### Achat

```math
\text{score} = w_{\text{revenu}} \cdot \Delta\text{revenu} + w_{\text{blocage}} \cdot \text{blocage} + w_{\text{monopole}} \cdot \text{potentiel} - \Delta\text{risque}
```

- **Δrevenu** : revenu de loyers espéré avec le terrain moins sans, synergies de monopole et de gares comprises.
- **Blocage** : le plus gros gain qu'un rival aurait tiré de ce terrain.
- **Potentiel** : si l'achat complète un groupe, revenu supplémentaire si tout le groupe passait au niveau 1.
- **Δrisque** : hausse de la pénalité de liquidité pour le prix payé.

L'IA passe si la réserve n'est pas respectée, si le score est négatif ou nul, ou (Techos niveaux 1–2) si le terrain n'est pas « rentable ». Sinon, elle achète avec sa chance d'achat.

### Améliorations

`DecideUpgrades` travaille sur une copie de la partie. Tant qu'il reste une amélioration légale qui respecte la réserve, elle prend celle au meilleur score (gain de loyer espéré moins hausse du risque), la tire avec sa chance de construire, puis recalcule, car l'argent a baissé. Chaque terrain gagne au plus un niveau par tour. Pendant les Soldes de la rentrée, le coût est divisé par deux.

### Colle et billet d'absence

- **Valeur de jouer** = valeur espérée d'un lancer depuis la colle (chaque case d'arrivée valorisée : taxe négative, Foyer positif, carte +25, Rattrapage −40, loyer adverse négatif, terrain libre = score d'achat). S'y ajoute la part moyenne du bonus de La Rentrée perdue en attendant, car le nombre de tours est fixe.
- **Attendre** vaut 0. **Payer** vaut valeur de jouer − amende − hausse du risque. **Billet** vaut valeur de jouer − valeur de garder le billet (la moitié du plus gros loyer adverse). L'IA prend le meilleur des trois.
- Sur un loyer, l'IA utilise le billet s'il lui évite une vente forcée, au dernier tour, ou si le loyer dépasse 40 et 80 % du plus gros loyer adverse.

### Pouvoir

| Personnage | Niveaux 1–2 | Niveau 3 (meilleur moment) |
| --- | --- | --- |
| Major : Dossier béton | Loyer encaissé ≥ seuil, puis tirage de la chance | Loyer ≥ seuil et ≥ 60 % du plus gros loyer qu'il peut encaisser, ou dernier tour |
| Fêtard : Soirée mémorable | Paiement ≥ seuil, puis tirage de la chance | Paiement qui le ruinerait, ou ≥ seuil et ≥ 60 % du pire paiement possible, ou dernier tour |
| Techos : Relance | Arrivée sur Rattrapage ou loyer ≥ seuil, puis tirage | Même condition, et un nouveau lancer vaut en moyenne au moins 20 de plus |

### Vente forcée

Les améliorations d'un terrain partent avant le terrain, au prix de 50 %. En niveaux 1–2, l'IA vend d'abord ce qui vaut le moins. En niveau 3, elle vend ce qui coûte le moins en revenus futurs par unité d'argent récupérée. Si tout vendre ne suffit pas, la liste contient tout et le joueur est éliminé.

### Roulette du BDE et amélioration offerte

- **Roulette** : mise 50 ; dé 1–2 : rien, 3–4 : +100, 5–6 : +200, soit un gain moyen de +50. L'IA joue si la réserve le permet, si le gain moyen dépasse la hausse du risque, puis selon sa chance de jouer. Le barème `UtilityScorer.RoulettePayouts` doit rester identique à `TurnManager.roulettePayouts`.
- **Amélioration offerte** : l'IA choisit le terrain en monopole dont le loyer espéré gagne le plus ; sans monopole, elle reçoit 60.

## Répliques et panneau « cerveau de l'IA »

Ces deux systèmes montrent ce que pensent les IA ; aucun n'influence la partie.

### Répliques (`AIBarks`, `AIBarkController`)

- `AIBarkController` écoute le bus `CampusEvents` (achat, amélioration, loyer, colle, pouvoir, faillite) et envoie le texte à la bulle du HUD via l'événement « On Speech », relié à `CampusHUDController.ShowAISpeech`.
- `AIBarks` choisit une phrase selon le personnage et le moment, parmi 10 moments et 2 à 3 phrases chacun. Il ne répète pas la phrase précédente et remplace `{case}` et `{montant}`.
- Probabilité de parler : achat 70 %, achat d'un rival 30 %, amélioration 50 %, loyer encaissé 40 % (100 % dès 40), loyer payé 35 % (100 % dès 60), autres moments 100 %.
- Un délai de 3 secondes sépare deux répliques ordinaires. Monopole complété, colle, pouvoir et faillites passent toujours.
- Une phrase qui parle d'un amphi n'est dite que sur une case Amphi.

### Panneau « cerveau de l'IA » (`AIBrainPanel`, `AIDecisionLog`)

- Le panneau se crée seul au chargement de la scène et s'affiche avec la touche `I`.
- Il s'abonne à `AIController.DecisionMade` et garde les 10 dernières décisions de chaque IA : action, score, justification, ainsi que ses paramètres effectifs.
- Une erreur d'un abonné est interceptée : l'affichage ne peut jamais bloquer la partie.

### Rythme

Le `TurnManager` attend `aiPause` après chaque décision d'IA : 1,55 s dans `Scene_Main` (0,6 s par défaut dans le code et dans `Scene_Logique`).

## Tests et simulateur hors Unity

Le projet console `Tools/AISimulation` compile le code de l'IA avec des substituts d'Unity (`UnityStubs.cs`) et le lance sans l'éditeur : `dotnet run -c Release 200` (200 = parties simulées par configuration, 300 par défaut).

Il exécute dans l'ordre :

1. **Scénarios de vérification** (`Scenarios.cs`) : probabilités 2d6, règles de loyer, monopole mieux noté, respect de la réserve, Techos qui évite les groupes disputés, blocage d'un rival, choix et limites des améliorations, Soldes, ordre de vente forcée, choix en colle, pouvoirs, effets de la difficulté, Roulette.
2. **Pont avec le jeu** (`BridgeScenarios.cs`) : construction du snapshot par `AISnapshotBuilder`.
3. **Répliques** (`BarkScenarios.cs`) et **panneau cerveau** (`BrainPanelScenarios.cs`).
4. **Parties complètes** (`GameSimulator.cs`) : moteur simplifié aux règles du niveau 2 (3 joueurs, 1 000, +150 à La Rentrée, 15 tours, colle, 12 cartes, pouvoirs, événements aux tours 5 et 10, faillites). Il affiche les victoires, la fortune, les faillites, les achats et l'usage du pouvoir de chaque personnage par difficulté.
5. **Échelle de difficulté** : chaque personnage joué en Facile, Normale et Difficile contre deux rivaux en Normale. Son taux de victoire doit monter avec la difficulté.

Au dernier passage complet (24 novembre), les 77 vérifications de la suite étaient réussies.

Pour rejouer une partie à l'identique dans Unity, donner un `seed` non nul à l'`AIController` ; 0 signifie aléatoire.

## Approximations, limites et pistes d'amélioration

Ces simplifications sont assumées dans le code ; elles sont à connaître avant d'équilibrer ou de présenter l'IA.

- **Cartes qui déplacent le pion** : ignorées dans les probabilités d'arrivée. Les intégrer au calcul des probabilités est la prochaine amélioration prévue.
- **Doubles** : comptés comme +1/6 d'arrivée par tour, pas comme un vrai second déplacement.
- **Machine à café** : loyer estimé avec la moyenne des dés (7), pas le lancer réel.
- **Valeurs fixes** : une carte Événement vaut +25 en moyenne, un envoi en colle coûte 40. Elles ne changent pas selon le niveau ou le paquet.
- **Événements du semestre** : l'IA ne les compte que pour le prochain tour, et ne prévoit pas ceux à venir.
- **Horizon du risque** : la pénalité de liquidité ne regarde que les 2 prochains tours.
- **Barème de la Roulette en double** : il existe dans `UtilityScorer.RoulettePayouts` et dans `TurnManager.roulettePayouts`. Modifier l'un sans l'autre fausse les décisions de l'IA.
- **Simulateur** : il reproduit les règles du niveau 2 sur son propre plateau. L'équilibrage des niveaux 1 et 3 n'est pas encore mesuré par simulation.
