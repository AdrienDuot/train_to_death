# TRAIN TO DEATH — Prototype 02 sur grille carrée

Dans **Unity 6000.3.11f1**, ouvrir [Prototype_02](Assets/Scenes/Prototype_02.unity)
et lancer Play. Les deux scènes partagent les prefabs et les réglages de base.
La scène Prototype_01 conserve le jeu hexagonal.

- Chaque élément occupe deux cases de large sur trois de long. Les six cases pivotent
  dans les virages. Les ennemis peuvent circuler sur les rails.
- Sélectionner B1 ou B2 dans le panneau ou cliquer sur un wagon. Le disque bleu
  représente les centres de cases à sept cases maximum du centre de la tourelle.
- Survoler puis cliquer sur une case du disque, même vide. Le jaune indique les
  cases traversées, l’orange les ordres enregistrés. Les monstres concernés grossissent.
  Le tir élimine tous les ennemis traversés jusqu’à la cible incluse. Il survole les alliés.
- Pour changer de tourelle en pleine visée, utiliser B1 ou B2 dans le panneau.
  Clic droit annule l’ordre sélectionné. Espace valide le tour.
- Flèches pour déplacer la vue, C pour recentrer, molette pour zoomer.

Les réglages de la scène carrée se trouvent sur Main Camera > Square Defense
(minimum 12 colonnes et 24 rangées). Le projet de tests décrit plus bas vérifie
les deux simulations avec .NET 8, y compris les trajectoires et les virages.

---

# TRAIN TO DEATH — Prototype 01

## Pause et options

Échap ouvre le menu pause et suspend le jeu. Les options permettent de choisir la qualité, limiter les FPS, changer la résolution et modifier les touches du prototype hexagonal. Les réglages sont enregistrés localement par Unity. Dans l’éditeur, la résolution du jeu dépend de la vue Game. Tester les changements de résolution dans un build.

## Campagne prototype

Ouvrir la scène `Assets/Scenes/Bootstrap.unity` pour démarrer ou reprendre une partie. Le profil et le journal d’actions sont enregistrés dans `Application.persistentDataPath/train-to-death.json`. Le menu permet de dépenser l’ADN en coque renforcée et chambre gastrique. La distance rapporte de l’ADN en fin de partie et la victoire donne un bonus.

La reprise reconstruit la carte à partir de sa seed et des actions sauvegardées. Une fermeture pendant le déplacement reprend au dernier état enregistré. Les coûts et gains sont provisoires. La campagne comporte actuellement une seule carte prototype. `Prototype_01` reste accessible pour les essais directs.

## Lancer la partie

Ouvrir la racine du dépôt dans Unity Hub avec **Unity 6000.3.11f1**.
Attendre la restauration des paquets URP et Input System. Ouvrir
[Prototype_01](Assets/Scenes/Prototype_01.unity), appuyer sur Play et cliquer
dans la vue Game. Le plateau est construit au lancement. La scène de démarrage
SampleScene et la liste des scènes du build restent inchangées.

## Terrain du prototype hexagonal

Huit os fissurés sont placés hors des rails. Ils bloquent les monstres et les tirs. Deux impacts les détruisent. Leur position dépend de la seed.

## Dépouilles du prototype hexagonal

Les ennemis vaincus laissent des dépouilles non bloquantes pendant deux tours complets. La locomotive gagne une biomasse supplémentaire en passant dessus. Un trait explosif consomme aussi les dépouilles déjà présentes dans sa zone et rapporte une biomasse par dépouille. Les ennemis écrasés rapportent seulement la biomasse de leur élimination. Ces valeurs sont provisoires.

## Objectifs secondaires

Détruire tous les nids rapporte cinq biomasses supplémentaires. Emprunter la voie alternative rapporte cinq biomasses à son tour. Ces montants sont provisoires.

## Exploration du prototype hexagonal

Appuyer sur M pour ouvrir ou fermer la carte ferroviaire. Les rails sont visibles sur toute la carte, tandis que les nids apparaissent une fois découverts. Le train voit à six cases de ses éléments. Les ennemis hors de vue restent cachés et ne peuvent pas être ciblés.

## Aiguillage du prototype hexagonal

Tirer un trait osseux directement sur le levier orange pour changer la voie de la prochaine bifurcation. Le levier se verrouille au passage de la locomotive et s’assombrit. Un second tir avant le passage permet de revenir à la voie initiale. Les voies se rejoignent rapidement pour cet essai.

## Commandes du prototype hexagonal

Deux nids apparaissent hors des rails. Chacun crée un monstre tous les deux tours et peut être détruit en deux tirs pour obtenir trois biomasses. Les ennemis violets avancent normalement, les jaunes avancent jusqu’à deux cases, les cyan attaquent à trois cases et les rouges disparaissent après leur attaque au contact. Chaque wagon dispose de 2 PA. Pour cet essai, les wagons alternent baliste et chambre gastrique. La flaque corrosive persiste deux phases ennemies. Maintenir Maj affiche les cases adjacentes aux monstres. La locomotive charge une onde de choc après 5 dégâts subis. Le trait coûte 1 PA, le triple tir et le trait explosif coûtent 2 PA. Le triple tir, le trait explosif et la flaque corrosive se débloquent par les récompenses de niveau. À chaque niveau, choisissez une des trois améliorations proposées. Sélectionnez d’abord un wagon pour lui attribuer un bonus individuel. Le triple tir porte à 4 cases et le trait explosif touche la cible et ses six voisins. Cliquez sur un wagon puis sur une case à portée pour tirer immédiatement. Le tour se termine automatiquement quand tous les wagons encore attachés ont épuisé leurs PA. Le bouton ou Espace permet de terminer plus tôt. Avec la locomotive seule, utilisez le bouton ou Espace.

## Commandes

- Cliquer sur B1, B2 ou le wagon correspondant. La case cyan indique la sélection.
- Survoler une case du disque bleu pour voir le trajet en jaune. Cliquer pour
  tirer immédiatement. Les monstres sur le trajet grossissent.
  Utiliser B1 ou B2 pour changer de baliste pendant la visée.
- Clic droit désélectionne la baliste.
  Sans ordre, elle passe automatiquement.
- Espace ou « Terminer le tour » fait avancer le train.
  La portée circulaire vaut sept intervalles entre centres voisins. Le tir
  survole les alliés et élimine tous les ennemis traversés jusqu’au centre
  de la case choisie. Un tir qui longe une arête touche les deux hexagones.
  Un simple contact avec un sommet ne compte pas.
- Molette pour zoomer, flèches pour décaler le suivi, C pour recentrer.
  « Recommencer » réinitialise aussi une partie en cours de résolution.

La locomotive et chaque wagon occupent deux hexagones consécutifs sur les rails
(2 × 1). Le convoi couvre six cases. Cliquer sur l’une des deux cases pour
sélectionner un wagon. Le tir et la mesure de portée partent du milieu du wagon.
La caméra suit le wagon central.

Atteindre la case verte avec la locomotive en vie. Elle démarre à 24 PV et
perd 1 PV quand elle écrase un ennemi sur la prochaine case des rails.
Chaque wagon a 10 PV.
Les épaves restent attachées. Les monstres attaquent au contact du bord ou
avancent après le convoi. Ils peuvent emprunter les rails.

La partie commence avec 12 monstres. Cinq autres arrivent tous les deux tours.
Chaque groupe privilégie une apparition sur les rails si une case convient.

## Réglages et tests

Hors mode Play, sélectionner Main Camera puis Defense > Settings. Le parcours
fixe impose au moins 9 colonnes et 21 rangées. Les apparitions alternent entre
gauche et droite, à 3–6 cases du bord du convoi par défaut, et sont ignorées si aucune case ne convient.
La graine 31 permet de comparer une partie passive à une défense active.

Avec le SDK .NET 8, exécuter depuis la racine

    dotnet run --project Tests -c Release

Le programme compile Battle.cs et SquareBattle.cs et vérifie les règles sans Unity. Pour
chaque graine de 0 à 49, il vise le monstre à portée le plus haut sur la carte
puis sans tirer. Les contrôles de superposition à chaque phase portent sur les
parties avec tirs. Ces tests ne couvrent ni l'import Unity ni Defense.cs.

Pour la vérification en éditeur, tester les deux sélections, changer un ordre,
maintenir Espace pendant le mouvement, suivre le premier virage, puis recommencer
pendant un tir. Vérifier les couleurs, les PV et l'absence d'erreurs dans la console.
