# TRAIN TO DEATH — Bestiaire, hordes et boss

Version 0.4 · Entretiens 06 à 09 · [Campagne](02-Campagne.md) · [Combat](04-Combat.md)

## La horde

Des créatures sauvages coexistent avec plusieurs factions. La bible narrative décrit six groupes. Leurs relations et la répartition des espèces restent ouvertes. La densité visée est d’environ **50 ennemis simultanément à l’écran**. C’est un objectif de mise en scène pour les combats de masse, à vérifier avec la caméra tactique et un train de cinq wagons.

Les petits et moyens ennemis occupent un hexagone. Les grands en occupent trois. Tester un triangle compact et une ligne de trois cases dans un virage avant de choisir leur géométrie. Le gabarit des boss reste à définir.

## Neuf comportements retenus

Les noms sont provisoires. La dernière colonne donne des exemples d’utilisation pour concevoir les rencontres.

| Espèce | Comportement | Situation à tester |
|---|---|---|
| Grouillant | Attaque au contact en grand nombre | Créer une file que la baliste peut traverser |
| Coureur | Franchit plusieurs cases par tour | Rattraper le dernier wagon après un virage |
| Colosse | Avance lentement et encaisse de nombreux coups | Occuper trois hexagones à proximité d’un aiguillage |
| Cracheur | Attaque à distance | Menacer le premier attelage depuis l’autre côté d’une rivière |
| Explosif | Se fait exploser au contact du train | Forcer un tir prioritaire malgré une cible plus dense ailleurs |
| Parasite | S’accroche à un wagon et le blesse | Obliger le joueur à protéger un wagon avant une rupture |
| Géniteur | Produit de nouvelles créatures | Donner le choix entre éliminer la source et contenir la horde |
| Fouisseur | Émerge près des rails | Surprendre le convoi à la sortie d’un passage étroit |
| Diviseur | Se scinde en plusieurs créatures à sa mort | Créer une seconde vague au milieu d’une flaque corrosive |

## Apparitions et déplacement

Trois sources structurent les rencontres. Les bords de carte alimentent la horde, les nids biologiques destructibles créent des foyers locaux et les vagues scénarisées interviennent à certains endroits du parcours. Le Fouisseur conserve son mode d’arrivée propre.

Les ennemis cherchent l’élément du train le plus proche et peuvent anticiper son déplacement pour lui couper la route. Une première règle à tester consiste à viser la prochaine position de cette cible quand l’interception est possible, puis à reprendre la poursuite directe si la case est inaccessible. Avec Maj enfoncée, vérifier que les zones de danger restent compréhensibles malgré les interceptions.

## Difficulté choisie en route

Le joueur peut emprunter un embranchement plus dangereux pour obtenir une meilleure récompense. La conception des rencontres doit permettre au joueur d’expliquer quel risque il accepte. La nature et la quantité des gains restent à fixer.

**Exemple à tester.** Une voie longe un nid et offre une amélioration. L’autre traverse deux nids sous les tirs de Cracheurs et offre une amélioration supplémentaire. Les deux rejoignent le même boss. Observer si un convoi endommagé choisit parfois la voie prudente et si la voie difficile reste attractive avec cinq wagons.

## Boss de fin de carte

Chaque boss peut combiner plusieurs formes de combat. Les conditions de victoire dépendent de la rencontre.

| Forme retenue | Rapport aux rails | Question à résoudre |
|---|---|---|
| Barrage | Le boss bloque la voie et le train s’immobilise | Comment une locomotive seule peut-elle le vaincre ? |
| Poursuite | Le boss rattrape le convoi | Faut-il l’éliminer ou atteindre la sortie en vie ? |
| Combat parallèle | Le boss longe le train et change de flanc | Comment annoncer sa prochaine attaque ? |
| Embuscade | Une horde accompagne le boss dans une arène | Quels ennemis faut-il éliminer pour sortir ? |

### Proposition de rencontre en boucle

Le train pénètre dans une arène où la voie fait le tour d’un boss central. Il continue d’avancer automatiquement. Une excroissance vulnérable sur un côté du boss passe à portée des wagons l’un après l’autre. Au même moment, des ennemis arrivent par l’extérieur de la boucle. Le joueur doit choisir entre exploiter la fenêtre de tir et défendre les attelages.

Premier essai proposé avec une sortie qui s’ouvre à la mort du boss. Vérifier que le trajet est assez long pour les douze cases du convoi complet, que la locomotive seule garde une option offensive et qu’aucune attente excessive ne sépare deux fenêtres de tir. Le point faible et la condition de sortie restent des hypothèses.

## Cadavres et effets

Un ennemi mort laisse temporairement une dépouille visible. La locomotive peut dévorer les cadavres et certaines compétences peuvent les exploiter. La durée, le bénéfice, le mode de consommation et le cas du Diviseur restent à décider. Pour préserver la lisibilité, essayer des dépouilles au sol qui ne bloquent pas les déplacements.

Le système général d’effets de statut est reporté. La flaque corrosive reste une zone persistante au sol. Le Parasite reste une créature attachée au wagon. Ces comportements peuvent être testés indépendamment d’un système de poison, de ralentissement ou d’étourdissement.

## Points à vérifier en jeu

- Distinguer une menace immédiate sur le premier attelage au milieu de cinquante ennemis, avec et sans l’affichage Maj.
- Tester si un tir perforant qui traverse trois cases d’un même Colosse le touche une ou plusieurs fois.
- Mesurer si les créatures issues des Géniteurs et des Diviseurs permettent de gagner des niveaux indéfiniment sur une boucle de boss.
- Comparer les deux branches en relevant les dégâts subis, les wagons perdus et les récompenses obtenues.

Ces essais restent à réaliser dans Unity.

[07 — Cartes, exploration et biomes](07-Cartes-et-biomes.md)

[08 — Économie et progression permanente](08-Economie.md)

[09 — Bible narrative](09-Bible-narrative.md)
