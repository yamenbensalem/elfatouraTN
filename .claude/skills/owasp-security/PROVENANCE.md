# Provenance

- **Source :** https://github.com/agamm/claude-code-owasp, chemin `.claude/skills/owasp-security`
- **Commit :** `8ac7965caa212b4a850aff8d3df0081ab3fa9eed`, récupéré le 2026-10-31
- **Licence :** MIT, copie dans `LICENSE`
- **Cadre :** D-016, validée par Yamen le 2026-11-14, et Rule 07 : copie partielle à un commit figé, lue en entier et tracée, sans installateur, plugin, hook ni serveur MCP externe
- **Lu en entier :** `SKILL.md`, `reference/review-checklist.md`, section C# de `reference/languages.md`
- **Non repris et non lus en entier :** `reference/owasp-report.md`, `reference/config-and-supply-chain.md`, reste de `reference/languages.md`

## Modifications
- Traduction et réduction du texte, découpage dans les sections du projet.
- Retrait des listes LLM, IA agentique et des contrôles JWT (pas d'IA en V1, cookie proposé par D-010).
- Ajout de la section Blazor Server et EF Core, de la correspondance gravité et verdict, et de la règle sur le contenu clinique.
- Les 39 identifiants ASVS cités ont été comparés au fichier CSV officiel de la version 5.0.0, le 2026-10-31 : tous existent et leurs niveaux correspondent.

## Mise à jour
Comparer avec le nouveau commit, relire, faire valider. Jamais d'automatisme.

## Reprise dans le socle

- **Depuis :** `cabinetmedical/.claude/skills/owasp-security`, commit `40ef7aa` (branche `engineering-system`), le 2026-12-13.
- **Modifications :** mentions propres au cabinet médical rendues génériques (tenant, donnée sensible),
  renvois vers les rules `socle-0x-*` et vers le registre des dépendances du projet.
- **Diffusion :** `bash scripts/sync-socle.sh`. Une skill de même nom déjà présente dans un projet
  n'est jamais écrasée : celle du projet prime.
- Toute correction se fait ici d'abord, puis se recopie.
