# Socle 00 — Gouvernance et coordination des agents

Source : dépôt socle `MesProjetsEnProd/.claude/rules/`. Périmètre : tous les projets.
En cas de conflit, la rule du projet prime sur celle du socle.

- Avant d'agir, lire le `CLAUDE.md` du projet (et `AVANCEMENT.md` ou `docs/governance/` s'ils existent), puis `LESSONS.md` du socle.
- Une règle métier, fiscale, médicale ou juridique incertaine n'est jamais inventée : elle est notée comme question ouverte, avec son responsable.
- Un conflit entre documents se note et se soumet à Yamen. Il ne se tranche pas seul.
- Celui qui écrit ne valide pas : le QA et le relecteur ne contrôlent jamais leur propre code. Un seul agent modifie un même fichier à la fois.
- Un état n'est rapporté que s'il est vérifié. Ce qui n'a pas pu l'être est dit.
- Checkpoints humains obligatoires (Yamen) : architecture, migration de base en production, mise en production, suppression de code ou de dossier.
- Toute nouvelle rule, skill ou dépendance est justifiée et revue avant adoption. Aucune n'est supprimée sans décision notée.
- `.claude/settings*.json` et `~/.claude/` ne se modifient qu'avec l'accord de Yamen.
- Chaque produit reste autonome : aucune référence de code vers un autre projet de `MesProjetsEnProd`.

Contrôle : `tech-lead` en fin de tâche.
