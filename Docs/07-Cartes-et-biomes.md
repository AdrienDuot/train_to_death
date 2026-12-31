# TRAIN TO DEATH — Cartes, exploration et biomes

Version 0.2 · Entretiens 07 à 08 · [Campagne](02-Campagne.md) · [Combat](04-Combat.md) · [Bestiaire](06-Bestiaire.md)

## Une carte continue, quatre choix de route

La campagne suit un ordre linéaire. Chaque carte propose quatre décisions d’itinéraire sur un trajet d’environ vingt minutes. Le joueur traverse de grandes sections reliées par des aiguillages et des événements. Les concepteurs créent les sections à la main. Le jeu les assemble de façon procédurale sur une seule grille hexagonale continue.

Le joueur consulte le réseau ferroviaire pour préparer sa route. Sur le terrain, il doit tirer sur le levier d’un aiguillage pour changer de voie. Il peut ainsi consacrer un tir à l’itinéraire ou garder ce tir pour défendre le convoi et suivre la voie déjà engagée.

## Deux échelles de lecture

| Vue | Informations disponibles |
|---|---|
| Carte stratégique | Réseau de voies, embranchements et symboles des rencontres, dont les événements et les boss |
| Terrain tactique | Rails visibles au-delà du brouillard de guerre. Le terrain se découvre progressivement et les ennemis lointains restent cachés. |

Les icônes permettent de déduire le risque d’une ruche ou d’un antre d’élite. La carte ne dévoile ni la composition ennemie ni le butin exact. Le rayon de vision, la mémoire du terrain exploré et le moment où le levier devient visible restent à définir.

## Les sept lieux retenus

| Lieu | Fonction |
|---|---|
| Gare abandonnée | Récupérer un wagon |
| Laboratoire | Obtenir une mutation |
| Bassin nutritif | Régénérer le train |
| Zone infestée | Affronter une horde massive |
| Antre d’élite | Combattre un adversaire particulièrement puissant |
| Ruche | Détruire plusieurs nids pour ouvrir la sortie |
| Arène de boss | Affronter le boss de fin de carte |

Les voies difficiles procurent des gains supérieurs. Les deux objectifs secondaires retenus sont la destruction d’un nombre donné de nids et l’accès à une destination particulière. Dans une ruche, distinguer les nids nécessaires à la sortie des éventuels nids facultatifs.

## Premier biome — Désert osseux

Le Désert osseux est le premier terrain à concevoir pour sa simplicité. La Forêt mycélienne, le Marais viscéral et la Cité contaminée sont également retenus. Leur ordre dans la campagne reste ouvert.

### Traduction visuelle proposée

Sur un sable mat, des côtes géantes délimitent le champ de bataille. Réserver les contrastes les plus forts à la locomotive, aux ennemis et au levier. Les cinq fonctions du terrain sont retenues. Les formes ci-dessous restent des essais visuels.

| Élément proposé | Fonction à reconnaître en vue plongeante |
|---|---|
| Vertèbre massive | Bloque le passage des ennemis |
| Plaque osseuse dressée | Interrompt la ligne de tir |
| Cage thoracique fissurée | Peut être détruite pour ouvrir un passage |
| Sable meuble | Ralentit les ennemis qui le traversent |
| Poche de gaz dans une carcasse | Explose et peut déclencher une réaction en chaîne |

Le ralentissement dépend de la case traversée. Le système général de statuts reste reporté. La prévisualisation du trait perforant devrait montrer son point d’arrêt si un obstacle protège un levier.

## Exemple de parcours à tester

Chaque paire de voies se rejoint avant le choix suivant. Cette disposition permet de comparer les itinéraires sur une même carte. Elle ne fixe pas la structure de toutes les cartes.

| Aiguillage | Voie initiale | Voie après activation | Décision |
|---|---|---|---|
| 1 | Gare abandonnée | Laboratoire | Allonger le train ou renforcer ses capacités actuelles |
| 2 | Bassin nutritif | Zone infestée | Réparer les dégâts ou affronter la horde pour un gain supérieur |
| 3 | Laboratoire | Ruche | Obtenir une mutation ou poursuivre l’objectif de destruction de nids |
| 4 | Gare abandonnée | Antre d’élite | Remplacer un wagon perdu ou risquer un dernier combat avant le boss |

Les deux dernières voies rejoignent l’arène. Une destination secondaire pourrait être la gare du quatrième embranchement. Les quatre choix de route et les dix montées de niveau représentent quatorze décisions sur vingt minutes. Observer en jeu si les récompenses interrompent la visée au moment où le train atteint un levier.

## Règles proposées pour le premier essai

- Montrer la voie active et le dernier tour où le joueur peut encore tirer sur le levier.
- Réserver l’activation au tir qui cible directement le levier pour éviter les changements involontaires dus aux projectiles perforants ou aux explosions.
- Verrouiller l’itinéraire dès le passage de la locomotive et le conserver jusqu’au passage du dernier wagon.
- Donner à la locomotive seule un moyen d’actionner le levier. Son coût et les autres attaques compatibles restent à décider.

## Vérifications à prévoir

1. Parcourir chaque branche avec une locomotive seule, puis avec cinq wagons. Vérifier que les douze cases du train complet restent distinctes dans les virages et les boucles.
2. Vérifier que les raccords entre sections laissent assez de temps pour voir et atteindre le levier avant de franchir l’aiguillage.
3. Vérifier que chaque objectif secondaire peut être accompli sur au moins un trajet et que le joueur peut identifier la dernière bifurcation qui y mène.
4. Contrôler que la carte stratégique, la touche Maj et les prévisualisations ne révèlent pas les ennemis masqués par le brouillard.
5. Tester les deux voies avec un train complet, puis endommagé. Vérifier notamment l’intérêt d’une gare quand les cinq emplacements sont occupés.

Ces vérifications concernent la conception. Elles restent à réaliser dans Unity.

[08 — Économie et progression permanente](08-Economie.md)
