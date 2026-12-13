# Provenance

- **Source :** https://github.com/Aaronontheweb/dotnet-skills, chemin `skills/package-management`
- **Commit :** `5ca5db8cf25566f19d2a5dc53204d4af22b23a0d`, récupéré le 2026-10-31
- **Licence :** MIT, copie dans `LICENSE`
- **Cadre :** D-016, validée par Yamen le 2026-11-14, et Rule 07 : copie partielle à un commit figé, lue en entier et tracée, sans installateur, plugin, hook ni serveur MCP externe
- **Lu en entier :** `SKILL.md`

## Modifications
- Texte réécrit et réduit en français.
- Retrait des exemples Akka et Aspire, des flux privés et de `dotnet-outdated-tool`.
- Fichier de verrouillage rendu obligatoire, ajout de `--locked-mode` et de `DEPENDANCES.md`.
- **Règle d'origine assouplie :** elle interdisait toute modification manuelle du XML. Avec la gestion centrale, une montée de version se fait dans `Directory.Packages.props`.

## Mise à jour
Comparer avec le nouveau commit, relire, faire valider. Jamais d'automatisme.

## Reprise dans le socle

- **Depuis :** `cabinetmedical/.claude/skills/package-management`, commit `40ef7aa` (branche `engineering-system`), le 2026-12-13.
- **Modifications :** mentions propres au cabinet médical rendues génériques (tenant, donnée sensible),
  renvois vers les rules `socle-0x-*` et vers le registre des dépendances du projet.
- **Diffusion :** `bash scripts/sync-socle.sh`. Une skill de même nom déjà présente dans un projet
  n'est jamais écrasée : celle du projet prime.
- Toute correction se fait ici d'abord, puis se recopie.
