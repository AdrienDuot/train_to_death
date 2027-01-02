# TRAIN TO DEATH — Système de combat

Version 0.5 · Entretiens 04 à 08 · [Train vivant](03-Train-vivant.md) · [Campagne](02-Campagne.md)

## Le tour du joueur

1. **Récupérer les points d’action.** Chaque wagon commence avec un maximum de 2 PA. Des améliorations peuvent augmenter ce maximum. Au début de chaque tour, chaque réserve revient à son propre maximum. Les PA inutilisés ne s’accumulent pas.
2. **Lire la menace.** Maintenir Maj (Shift) affiche les zones de danger, sans chiffrer les dégâts. Relâcher la touche masque ces zones. La prévisualisation d’une attaque reste disponible indépendamment de cette commande.
3. **Agir.** Le joueur sélectionne un wagon, choisit une compétence et vise. Le clic sur une cible valide déclenche l’attaque immédiatement. Le joueur peut observer le résultat avant de choisir sa prochaine action. Seul le wagon utilisé dépense des PA. Une cible invalide ou un coût trop élevé empêche le tir et la dépense.
4. **Terminer le tour.** Le tour se termine automatiquement dès qu’aucune action valide ne reste disponible dans le convoi. Le joueur peut aussi terminer le tour plus tôt avec le bouton en bas à droite ou Espace. Le train avance automatiquement d’une case sur la voie. Les attaques déjà effectuées ne se répètent pas. L’ordre actuel du prototype pour la suite du tour reste la base de travail avec les actions des monstres, les renforts puis le bilan.

## Arsenal initial de conception

Un wagon peut posséder **trois compétences au maximum**. Ce plafond laisse une place libre à la chambre gastrique. Le moment du déblocage et le coût de chaque attaque restent à définir.

| Wagon | Compétence | Effet recherché |
|---|---|---|
| Baliste osseuse | Trait osseux | Traverse les ennemis en ligne jusqu’à la cible choisie. |
| Baliste osseuse | Triple tir | Projette trois flèches en éventail à courte portée. |
| Baliste osseuse | Trait explosif | Provoque une explosion sur la case visée. |
| Chambre gastrique | Crachat d’acide | Frappe immédiatement une zone circulaire. |
| Chambre gastrique | Flaque corrosive | Dépose une zone qui inflige des dégâts pendant plusieurs tours. |

Le trait osseux reprend la visée libre du prototype hexagonal. Les angles, rayons, durées et règles de cumul des autres attaques restent à tester. Chaque acquisition modifie physiquement le wagon.

## La locomotive

La locomotive possède des compétences actives et passives. Son arsenal comprend des options offensives, des capacités de soutien et une capacité ultime à recharge progressive. Les dégâts subis chargent l’ultime. Il se sélectionne comme une compétence de tourelle et apparaît dans le panneau uniquement quand la locomotive est sélectionnée. Les sources de dégâts admissibles, la réserve éventuelle de PA et le nombre de compétences de la locomotive restent à préciser.

**Exemple proposé par le joueur.** Une compétence permettrait d’avancer de deux cases. Pour le premier essai, compter deux cases au total pendant le tour et résoudre chaque case séparément. Une collision sur la première case peut détruire la locomotive avant la deuxième. Reste à choisir si le déplacement est immédiat ou déclenché en fin de tour.

## Perte des wagons

Un wagon détruit entraîne tous les wagons derrière lui. Si le convoi perd son premier wagon, la locomotive poursuit la carte seule. Ses compétences doivent donc rester accessibles sans wagon. La destruction de la locomotive met fin à la tentative.

## Essais à prévoir

- Donner 3 PA à une baliste améliorée et 2 à une autre. Vérifier que l’action de la première ne réduit pas la réserve de la seconde et que les deux retrouvent leur maximum au tour suivant.
- Éliminer immédiatement un monstre pendant que Maj est maintenue. Vérifier que la zone de danger se met à jour, puis disparaît au relâchement.
- Détruire le premier wagon et terminer la carte avec la locomotive seule.
- Comparer le trait explosif au crachat d’acide. Si les deux répondent toujours à la même situation, tester une différence de portée ou de forme avant d’ajouter une nouvelle compétence.

## État du prototype

Ces règles décrivent la conception cible. Dans la version Unity actuelle, les tirs sont encore programmés puis résolus à la fin du tour. Les essais ci-dessus restent à réaliser.

[05 — Expérience, progression et mutations](05-Progression.md)

[06 — Bestiaire, hordes et boss](06-Bestiaire.md)

[07 — Cartes, exploration et biomes](07-Cartes-et-biomes.md)

[08 — Économie et progression permanente](08-Economie.md)

## Essai d’équilibrage du prototype

Les nouvelles parties testent des PV ennemis et une puissance de tir variable : grouillant 5 PV, coureur 8 PV, cracheur 10 PV et explosif 12 PV. Chaque utilisation d’une compétence de wagon tire une puissance commune de 5 à 15 pour les ennemis touchés ; une flaque corrosive inflige ensuite 5 dégâts à chaque résolution de tour. Les obstacles et les nids gardent leurs règles actuelles. Les PV d’un ennemi visible apparaissent au survol et la dernière puissance de tir est affichée dans le HUD. L’XP, la biomasse et la dépouille ne sont attribuées qu’à la mort.

Ces valeurs sont des hypothèses à tester. Les anciennes sauvegardes gardent le fonctionnement précédent à un PV ; les nouveaux jets utilisent une séquence déterministe pour permettre la reprise. Les vitesses évoquées dans `idea.md` restent à définir séparément.
