# Interfaces du jeu

Les écrans et les éléments répétés sont décrits en UXML, leur présentation en USS. `UiRuntime` charge les modèles à l'exécution et les contrôleurs C# les relient aux données du jeu. Les images sont dans `Assets/Resources/Art/TacticalUI`. Les icônes `ivory_*` reprennent les images générées en monochrome ; les sources originales restent dans `Docs/Concept Art/Sources UI`.

Les fichiers UXML couvrent le menu principal, la pause et les options, le HUD, les récompenses et la carte, ainsi que les composants partagés. Le HUD sert aussi au prototype carré. Les états dynamiques (wagon sélectionné, carte, données et disponibilité) sont renseignés par le code.
