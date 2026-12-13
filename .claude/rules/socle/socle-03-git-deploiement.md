# Socle 03 — Git et déploiement

Source : dépôt socle. Périmètre : git, Docker, scripts de déploiement, vhost.

- Le travail se fait sur une branche. `main` n'est fusionnée qu'après validation de Yamen. Pas de force push sur `main`.
- Pas de commit de fichier de secrets (`.env`, `appsettings.Production.json` réel, clés).
- Les règles VPS OVH du `CLAUDE.md` global et de `stack/DEPLOY_VPS_OVH.md` s'appliquent sans exception.
- Dans un vhost, seul `proxy_set_header Connection "upgrade";` est accepté : `$connection_upgrade` et `$http_upgrade` sont rejetés par la validation du script, sur les lignes actives.
- Un `docker kill --signal=HUP nginx-proxy` peut couper les circuits SignalR de **tous** les modules : surveiller `RestartCount` et retester le WebSocket de chaque module après.
- Toute mise en production, migration de production ou usage de données réelles demande l'accord explicite de Yamen.
- Aucune production sans sauvegarde testée par restauration.
- Un correctif d'infrastructure partagée se termine par une recherche sur tout `MesProjetsEnProd` (scripts, vhost, docs, prompts d'agents).

Contrôle : `devops-release`.
