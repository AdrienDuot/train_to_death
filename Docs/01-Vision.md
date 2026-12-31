# TRAIN TO DEATH — Vision du jeu

Version 0.10 · Entretiens 01 à 10 · Document de conception évolutif

## Promesse

Faire grandir un train vivant jusqu’à en faire une machine de guerre, puis survivre de justesse à bord de la créature qu’on a façonnée.

Le joueur dirige un convoi sur des rails et déclenche ses attaques une par une pendant son tour. L’itinéraire du train donne un sens à chaque choix de tir. Une horde encore lointaine peut déjà menacer le prochain virage.

Après une guerre biologique, les rails sont les dernières voies de circulation entre les villes survivantes. Une faim incontrôlable pousse la créature vers sa forme ultime. Le conducteur infecté fusionne peu à peu avec elle. Les cartes se suivent dans un ordre fixe, mais le joueur peut choisir une voie plus dangereuse et mieux récompensée à l’intérieur de chacune. Le train partage une barre d’expérience. La locomotive dévore les wagons encore attachés au terminus, ce qui oblige le joueur à composer une nouvelle défense.

## Décisions de conception

| Sujet | Direction retenue |
|---|---|
| Expérience | Ressentir à la fois la puissance acquise et la menace de perdre le train. |
| Campagne | Une tentative couvre une campagne entière. La destruction du train oblige à repartir du début. L’ADN, les déblocages et les bonus statistiques permanents survivent à la défaite. |
| Durée | Environ 20 minutes par carte. Environ cinq heures pour une campagne complète. |
| Rejouabilité | Viser quelques campagnes marquantes. Prévoir aussi du jeu sans fin. |
| Progression | Environ dix montées de niveau par carte. À chaque niveau, le joueur choisit une amélioration parmi trois. |
| Commandes | Sélectionner une tourelle, choisir une attaque parmi celles acquises, puis viser. Les anciennes attaques restent disponibles. |
| Identité | Une créature fusionnée avec une locomotive, dans un univers biopunk industriel. Chaque compétence ajoute un élément physique au wagon. |

## Ce que le prototype permet déjà d’explorer

La scène hexagonale comporte une locomotive et deux wagons de deux cases chacun. Les balistes visent librement dans un disque de sept cases. Le projectile traverse les alliés et touche tous les ennemis jusqu’à la cible. Ces valeurs servent de point de départ aux essais. Le système de campagne et le choix entre plusieurs attaques restent à concevoir.

## Exemple de décision tactique à tester

Une baliste conserve son trait perforant et acquiert une volée de trois flèches à courte portée. À l’approche d’un virage, le joueur voit une file de monstres sur la voie et trois créatures dispersées contre un wagon. Le trait dégage la voie. La volée pourrait sauver le wagon.

**Critère de réussite proposé** — Après le déblocage, le joueur peut décrire une situation où il préfère encore le trait initial. Si la volée est toujours préférable, il faut revoir sa couverture ou sa portée. L’angle et la portée exacte du triple tir restent à tester.

## Direction artistique

Le rendu retenu est une 3D low poly macabre et stylisée. La [bible artistique](10-Direction-artistique.md) précise comment adapter la référence illustrée aux modèles 3D fournis.

La référence fournie montre une locomotive de profil. La cabine éclairée, les roues et les bielles restent visibles sous une carapace osseuse. Une lumière orange traverse les côtes comme un foyer vivant. Les tissus bordeaux relient la chaudière, la cabine et les excroissances fongiques.

| Élément observé | Piste à tester en vue tactique |
|---|---|
| Crâne ivoire au bec pointu | Donner un avant immédiatement reconnaissable à la locomotive. |
| Côtes claires sur chair sombre | Conserver de grands contrastes lisibles sur deux hexagones. |
| Cœur incandescent et fenêtres ambrées | Réserver un espace visible depuis le dessus pour le foyer. |
| Roues, pistons et métal bruni | Garder des repères ferroviaires lorsque le train mute. |
| Membranes, fanions et champignons | Explorer des silhouettes propres à chaque famille de wagons. |

**Premier essai visuel proposé** — Comparer trois silhouettes à la taille réelle de jeu, sans interface. Le joueur doit pouvoir identifier la locomotive, son sens de marche et la tourelle de chaque wagon. Vérifier ensuite que la lumière du foyer laisse les trajectoires de tir lisibles.

## Références citées

The Last Spell, Into the Breach et « Monster Are Coming » (titre à confirmer). Les rapprochements à explorer sont la pression des hordes, la lecture des menaces et la montée en puissance du convoi.

## Conception détaillée

[02 — Campagne et progression](02-Campagne.md) distingue les règles retenues des propositions à tester.

[03 — Le train vivant](03-Train-vivant.md) décrit les deux premiers wagons, les points d’action et la rupture du convoi.

[04 — Système de combat](04-Combat.md)

[05 — Expérience, progression et mutations](05-Progression.md)

[06 — Bestiaire, hordes et boss](06-Bestiaire.md)

[07 — Cartes, exploration et biomes](07-Cartes-et-biomes.md)

[08 — Économie et progression permanente](08-Economie.md)

[09 — Bible narrative](09-Bible-narrative.md)
