# Provenance

- **Source :** écrit pour `cabinetmedical` (Bitbucket `aivor_ybs/cabinetmedical`), aucune source externe.

## Reprise dans le socle

- **Depuis :** `cabinetmedical/.claude/skills/reprise-existant`, commit `40ef7aa` (branche `engineering-system`), le 2026-12-13.
- **Modifications :** mentions propres au cabinet médical rendues génériques (tenant, donnée sensible),
  renvois vers les rules `socle-0x-*` et vers le registre des dépendances du projet.
- **Diffusion :** `bash scripts/sync-socle.sh`. Une skill de même nom déjà présente dans un projet
  n'est jamais écrasée : celle du projet prime.
- Toute correction se fait ici d'abord, puis se recopie.
