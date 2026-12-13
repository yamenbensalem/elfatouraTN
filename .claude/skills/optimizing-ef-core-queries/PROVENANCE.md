# Provenance

- **Source :** https://github.com/dotnet/skills, chemin `plugins/dotnet-data/skills/optimizing-ef-core-queries`
- **Commit :** `95e7d0cb7994d47b5789baa68e13f7a2f348b956`, récupéré le 2026-10-31
- **Licence :** MIT, copie dans `LICENSE`
- **Cadre :** D-016, validée par Yamen le 2026-11-14, et Rule 07 : copie partielle à un commit figé, lue en entier et tracée, sans installateur, plugin, hook ni serveur MCP externe
- **Lu en entier :** `SKILL.md`

## Modifications
- `references/source-en.md` : copie sans changement du `SKILL.md` d'origine.
- `SKILL.md` : méthode résumée en français, dans les sections du projet, avec les limites propres au projet : isolation, colonnes chiffrées, journal.

## Mise à jour
Comparer avec le nouveau commit, relire, faire valider. Jamais d'automatisme.

## Reprise dans le socle

- **Depuis :** `cabinetmedical/.claude/skills/optimizing-ef-core-queries`, commit `40ef7aa` (branche `engineering-system`), le 2026-12-13.
- **Modifications :** mentions propres au cabinet médical rendues génériques (tenant, donnée sensible),
  renvois vers les rules `socle-0x-*` et vers le registre des dépendances du projet.
- **Diffusion :** `bash scripts/sync-socle.sh`. Une skill de même nom déjà présente dans un projet
  n'est jamais écrasée : celle du projet prime.
- Toute correction se fait ici d'abord, puis se recopie.
