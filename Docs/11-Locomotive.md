# TRAIN TO DEATH — Locomotive vivante

Version 0.2 · Entretien 11 · [Bible artistique](10-Direction-artistique.md)

## Direction retenue

La V6 est la référence validée. Le crâne anguleux porte une crête recourbée vers l’arrière. La mandibule sans dents descend en V au ras des rails pour former le chasse-pierres. Une colonne vertébrale segmentée relie la nuque à la cheminée sur le dessus. Quatre paires de côtes simples encadrent le cœur cristallin incandescent, visible des deux côtés de la colonne.

![Étude 06, trois quarts, dessus et profil](Concepts/Locomotive-06.png)

[Étude 02, conservée pour comparaison](Concepts/Locomotive-02.png)

## Traduction en géométrie procédurale Blender

La planche indique les volumes. Relier les quatre paires de côtes par une rangée étroite de vertèbres. Utiliser la même géométrie pour les trois rendus.

| Ensemble | Construction proposée | Contrôle à exposer |
|---|---|---|
| Châssis | Placer l’origine entre les deux centres d’hexagones, puis construire le volume longitudinal par sections | Longueur, largeur, garde au sol |
| Crâne | Construire un demi-crâne par anneaux polygonaux et appliquer une symétrie. Évider les orbites et former une crête recourbée. Conserver une mâchoire ouverte sans dents | Largeur et pente du museau |
| Chasse-pierres | Former une seule mandibule en V avec une arête continue devant les roues | Ouverture du V, hauteur de la pointe |
| Cœur | Placer une icosphère à facettes au centre. Séparer l’émission du cœur de celle des fenêtres | Rayon, intensité, pulsation |
| Colonne | Répartir les vertèbres sur une courbe dorsale entre nuque et cheminée | Largeur, écart, hauteur |
| Côtes | Construire quatre paires d’arcs simples ancrés aux vertèbres | Épaisseur et ouverture |
| Cabine et roues | Garder un toit bas, des pivots de roues séparés et une bielle articulée par côté | Hauteur de cabine, entraxe, rayon des roues |

Dans le prototype hexagonal, la distance entre deux centres voisins vaut √3 unités Unity. Avec des hexagones de rayon 1, les deux cases mesurent ensemble environ 3,46 unités le long de la voie. Utiliser cette longueur comme gabarit de départ. Vérifier le dégagement de la pointe et de la cabine pendant une rotation à 60° avec un wagon attelé.

## Dégâts et lecture à distance

Les blessures créent des fissures sur les os et réduisent progressivement l’éclat du cœur. Le rythme du battement reste distinct de l’intensité liée aux PV. Garder les fenêtres indépendantes pour que le joueur identifie la source qui faiblit.

Pour un premier essai, produire trois rendus du même modèle à 100 %, 50 % et 15 % des PV. À pleine santé, les os sont intacts. À mi-vie, quelques fissures traversent les grandes plaques. À faible santé, le cœur reste perceptible au soleil du Désert osseux. Ces valeurs servent de points de comparaison.

## Vérification avant validation du modèle

- Vérifier que la colonne ne masque pas le cœur lorsque la caméra tourne.
- Vérifier que la silhouette du chasse-pierres indique le sens de marche à la taille de jeu.
- Vérifier la lecture des quatre paires de côtes avec une baliste attelée et des ennemis voisins.
- Générer deux fois le modèle avec les mêmes paramètres et vérifier que le script ne duplique pas les pièces.

Cette fiche prépare la modélisation. Aucun modèle Blender n’a été généré ni testé à ce stade.
