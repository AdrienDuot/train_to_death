# TRAIN TO DEATH — Interface et expérience utilisateur

Version 0.3 · [Combat](04-Combat.md) · [Cartes](07-Cartes-et-biomes.md) · [Direction artistique](10-Direction-artistique.md)

## Règles établies

- L’interface est moderne et minimaliste. La caméra orthographique tourne librement.
- La sélection d’une arme révèle la grille. Maintenir Maj affiche les zones de danger sans afficher les dégâts.
- Le joueur sélectionne un wagon puis une compétence. Un clic sur une cible valide exécute l’action et dépense les PA du wagon.
- Le réseau ferroviaire montre les embranchements et les symboles des rencontres. Pour changer de voie, le joueur tire sur le levier.

## Disposition validée

| Zone | Contenu |
|---|---|
| En haut à gauche | Bandeau du convoi dans l’ordre réel des wagons. Chaque entrée affiche les PV et les PA du wagon. |
| En bas à gauche | Panneau simple des compétences de l’élément sélectionné. L’ultime apparaît uniquement quand la locomotive est sélectionnée. |
| En bas à droite | Bouton « Fin du tour », également accessible avec Espace. |
| Sur le terrain, avec Maj | Zones de danger et indication des wagons qui seraient entraînés en cas de rupture. Ces indications disparaissent au relâchement. |
| Plein écran, à la demande | Carte stratégique avec les rails, les bifurcations et les symboles des rencontres. |

```text
┌───────────────────────────────────────────────┐
│ Convoi → [Wagon 1] [Wagon 2] …                │
│           PV · PA   PV · PA                    │
│                                               │
│                  Terrain                      │
│           Danger et rupture avec Maj         │
│                                               │
│ Wagon sélectionné                             │
│ [Compétences]             [Fin du tour · Espace] │
└───────────────────────────────────────────────┘
```

## Interactions proposées

Cliquer sur une entrée du bandeau pour sélectionner le wagon correspondant. Sous le curseur, prévisualiser le coût de l’action et les cases ciblées. Le tour se termine automatiquement dès qu’aucune action valide ne reste disponible pour la locomotive ni pour les wagons. Le bouton et Espace permettent de passer le tour plus tôt. Le raccourci de la carte reste à définir.

## Vérifications à prévoir

- Afficher cinq wagons en haut à gauche sans gêner la lecture du terrain.
- Maintenir Maj lorsqu’un wagon intermédiaire est menacé. Vérifier que les wagons en aval se distinguent des cases directement menacées.
- Ouvrir et fermer la carte stratégique pendant la préparation d’un tir. Vérifier que la sélection est restaurée et que la fermeture ne déclenche aucune attaque.
