---
id: "ttd-18-sauvegarde"
status: "in-progress"
priority: "medium"
assignee: null
epic: null
dueDate: null
created: "2026-12-31T02:19:30.911Z"
modified: "2026-12-31T02:19:30.911Z"
completedAt: null
labels: []
order: "a18"
---
# Sauvegarde et reprise

Sauvegarder campagne, progression permanente et paramètres. Vérifier reprise, défaite, victoire et compatibilité des versions.

Référence : [document de conception](../../Docs/02-Campagne.md)

Sauvegarde locale versionnée du profil et des actions de la carte prototype. Reprise déterministe au dernier tour terminé ou action sauvegardée. Les paramètres, les migrations et la campagne multicartes restent à développer.

Les options graphiques et les touches sont conservées localement par PlayerPrefs. Leur restauration dans un build reste à vérifier.
