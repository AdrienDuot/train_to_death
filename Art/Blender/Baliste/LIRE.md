# Baliste osseuse · Étude 01

Ouvrir Baliste.blend dans Blender 4.3.2. Choisir la scène Baliste V1 si nécessaire. Utiliser le mode rendu ou F12 pour voir la lumière des mutations. En mode solide, seules les formes sont fiables.

| Image de la timeline | État |
|---|---|
| 1 | Trait osseux de base |
| 2 | Triple tir seul |
| 3 | Trait explosif seul |
| 4 | Les deux mutations, triple tir actif |
| 5 | Les deux mutations, trait explosif actif |
| 6 | Les deux mutations, trait osseux actif |

Tourner le parent Tourelle autour de Z pour essayer un autre angle. Le parent Wagon déplace le véhicule complet. La scène est une étude de forme, sans animation de tir ni intégration Unity.

Pour reconstruire dans un dossier de travail, lancer la commande suivante depuis le dossier contenant le script. Elle réécrit Baliste.blend. Conserver ses modifications sous un autre nom.

    blender -b --factory-startup -P baliste.py -- --save-study --skip-render

Retirer --skip-render pour produire aussi les six vues PNG de la planche.
