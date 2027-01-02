# Modèles du prototype de combat

Les FBX proviennent des études et des exports conservés dans `Art/Blender`. Ils peuvent être régénérés avec `blender -b -t 1 -P Tools/exporter_modeles_combat.py` depuis la racine du dépôt. Les modèles du bestiaire incluent leur squelette mais pas de clips d'animation. Le prototype anime les articulations et les roues par code ; les couleurs utilisent une palette provisoire adaptée au pipeline de rendu.

Correspondances actuelles : grouillant → Rampant, coureur → Traqueur, cracheur → Cracheur, explosif → Cuirassé (apparence provisoire). Le Fouisseur est exporté, mais aucun type de monstre du prototype ne possède encore son comportement. Les wagons de baliste et de chambre gastrique utilisent leurs études complètes. Aucun modèle 3D de locomotive n'était disponible dans le dépôt : son prefab de prototype reste utilisé.
