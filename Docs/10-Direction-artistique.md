# TRAIN TO DEATH — Bible artistique

Version 0.3 · Entretiens 10 et 11 · [Vision](01-Vision.md) · [Bestiaire](06-Bestiaire.md) · [Désert osseux](07-Cartes-et-biomes.md)

## Intention validée

Biopunk low poly, macabre et stylisé. Les grandes facettes, les aplats simples et les articulations anguleuses des modèles 3D fournis donnent le niveau de détail recherché. Les illustrations de référence guident les formes anatomiques, la disposition des matières et la lumière. L’étrangeté vient de la fusion entre os et métal, de la croissance des organes et du mouvement de la machine.

## Locomotive — Étude 01, première exploration
La [sixième étude de la locomotive, validée](11-Locomotive.md) retient un crâne à crête recourbée sans dents, une mandibule en chasse-pierres et quatre paires de côtes reliées à une colonne dorsale au-dessus du cœur cristallin. La première planche ci-dessous permet de comparer les silhouettes.

![Étude de locomotive en trois quarts, vue supérieure et profil](Concepts/Locomotive-01.png)

La cible visuelle est de 70 % de biologique et 30 % de mécanique. Le crâne en bec indique l’avant, les côtes encadrent un cœur incandescent visible d’en haut et la cabine ferme l’arrière. Roues, bielles et cheminée gardent la locomotive reconnaissable. La première étude réduit le nombre de côtes et écarte les champignons de la silhouette de base. Leur retour comme mutations reste une piste.

Cette illustration guide la modélisation. Les proportions exactes restent à régler sur deux hexagones consécutifs. En virage, surveiller les débords du bec et le dégagement entre cabine et wagon suivant. Prévoir des pièces mobiles séparées pour les roues, les bielles, le cœur et les mutations.

## Palette du convoi

| Matière | Couleur de référence | Usage |
|---|---|---|
| Brun profond | `#382724` | Châssis et creux mécaniques |
| Bronze | `#976039` | Roues et pistons |
| Ivoire | `#E8C394` | Crâne, côtes et carapaces |
| Bordeaux | `#702C40` | Chair et tendons |
| Prune | `#482336` | Membranes et ombres des organes |
| Orange incandescent | `#FF7626` | Cœur et énergie |
| Ambre | `#FFBD48` | Fenêtres et bioluminescence |

## Reconnaissance des unités

La distinction entre le convoi et ses ennemis repose sur la silhouette et l’animation. Le train enchaîne des volumes longitudinaux, réguliers et articulés dans l’axe des rails. La horde rompt cette régularité par ses appuis, ses changements de direction et ses mouvements asymétriques. Pas de contours ni de cercles permanents pour identifier les camps.

Les cinq modèles fournis donnent des repères visuels. Ces observations ne modifient pas les rôles du bestiaire de combat.

| Modèle fourni | Repère à préserver en plongée | Animation proposée |
|---|---|---|
| Rampant | Corps bas entre de longues pattes rayonnantes | Course saccadée |
| Traqueur | Bras allongés, queue et posture penchée | Bond suivi d’une reprise d’appui |
| Fouisseur | Anneaux et gueule circulaire | Émergence verticale |
| Cuirassé | Dos large hérissé et appuis massifs | Transfert de poids lent |
| Cracheur | Sacs dorsaux arrondis et gueule ouverte | Gonflement avant la projection |

**Point sensible.** Le Rampant et le Cracheur partagent une base arachnéenne. À faible taille, conserver une masse dorsale nettement plus haute chez le Cracheur. La chambre gastrique du train doit garder un profil ferroviaire distinct malgré la présence de poches similaires.

## Désert osseux

Sable ocre, os blanchis, ciel orangé et soleil écrasant. Pour que le crâne ivoire du train se lise sur le sable, tester des traverses sombres et des ombres courtes sous les véhicules. Réserver les contrastes les plus francs aux unités et aux leviers. Les fossiles du décor peuvent être plus mats et partiellement ensablés. Éviter de masquer une ligne de tir derrière une côte géante lorsque la caméra pivote.

## Mouvement et impacts

- Animer les roues, les pistons et la rotation des tourelles. Le cœur incandescent bat au repos.
- À l’acquisition d’une compétence, faire pousser une pièce anatomique. La nouvelle silhouette doit rester reconnaissable une fois l’animation terminée.
- Limiter les particules. Donner du poids aux tirs par le recul et les impacts. Réserver les ralentissements aux éliminations importantes. Tester une vibration brève et désactivable pour éviter de perturber la visée.
- Lors d’un tir perforant, éviter de cumuler une vibration ou un ralenti par cible.

## Caméra et interface

Caméra orthographique à rotation libre. Interface moderne et minimaliste. En exploration, laisser le terrain continu. Afficher les hexagones uniquement pendant la sélection et la visée d’une arme. Maj révèle les zones de danger à la demande. Tester une surface translucide sans quadrillage complet pour cette commande hors visée.

## Contrôles visuels à réaliser dans Unity

1. Avec le convoi complet et une cinquantaine de monstres, identifier le sens du train, la première attache et les deux types de tourelles sans interface. Refaire l’essai en niveaux de gris.
2. Faire tourner la caméra sur 360° autour d’un aiguillage. Vérifier que le levier reste identifiable devant les fossiles et les créatures.
3. Passer de l’exploration à la visée, puis annuler. Vérifier la disparition de la grille et le maintien des alertes uniquement tant que Maj est enfoncée.
4. Comparer un wagon de base et sa version à trois compétences. Les ajouts doivent rester distincts à la distance de jeu et ne pas empiéter visuellement sur le wagon voisin.

La planche est un concept 2D. La modélisation et les essais de lisibilité en jeu restent à réaliser.
