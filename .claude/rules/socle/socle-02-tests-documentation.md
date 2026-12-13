# Socle 02 — Tests et documentation

Source : dépôt socle. Périmètre : toute tâche.

- Une tâche n'est terminée que si le build et les tests passent, résultats réellement obtenus à l'appui.
- Toute fonctionnalité a ses tests ; tout accès protégé a son test de refus (mauvais rôle, autre tenant).
- Un calcul financier se teste contre des valeurs littérales validées, en `decimal`, jamais recalculées par la même formule.
- Un test de régression reproduit le scénario réel : pas de `ChangeTracker.Clear()` pour simuler un circuit Blazor neuf.
- Stack de test et pyramide : `stack/TESTING.md`. Qualité des assertions : skill `assertion-quality`.
- `stack/` se corrige dans le socle, jamais dans la copie d'un projet (`scripts/sync-stack.sh`).
- Une décision transverse va dans `docs/decisions/` du socle ; une décision propre au produit, dans le projet.
- Une leçon utile à tous va dans `LESSONS.md` du socle (`problème → cause → règle`).

Contrôle : `qa-tests`.
