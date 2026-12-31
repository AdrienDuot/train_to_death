# Chambre gastrique V1

Ouvrir Chambre.blend dans Blender 4.3.2. La timeline montre la pulsation au repos, l’ouverture de la fleur et la croissance fongique.

| Image | État |
|---|---|
| 1 | Repos |
| 42 | Fleur ouverte |
| 83 | Mutation visible au repos |
| 116 | Fleur ouverte et lamelles lumineuses |

Pour reconstruire la scène et les vues, exécuter cette commande dans un dossier de travail contenant une copie du script.

    blender -b --factory-startup -P chambre.py -- --save-study --render-study
