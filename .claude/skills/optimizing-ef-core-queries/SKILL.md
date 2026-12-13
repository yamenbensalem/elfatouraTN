---
name: optimizing-ef-core-queries
description: Revue et optimisation de l'accès aux données avec EF Core : requêtes lentes, N+1, chargement prématuré, pagination, index, écritures en masse. À utiliser pour relire ou corriger une requête, un service ou une tâche de fond qui utilise EF Core.
---

# Optimiser les requêtes EF Core

## Objectif
Corriger les requêtes lentes ou incorrectes, en se fondant sur des preuves, pas sur des habitudes.

## Périmètre
Code applicatif qui utilise EF Core. Hors Dapper et ADO.NET. Les index et les migrations suivent aussi le Skill `database-migrations`.

## Prérequis
- Rules `socle-01-securite-donnees` et `socle-05-base-de-donnees`. Une optimisation n'affaiblit jamais l'isolation entre tenants.

## Références
- `references/source-en.md` : texte d'origine complet, à lire pour le détail de chaque correction.
- `PROVENANCE.md`.

## Méthode
1. Trouver la frontière EF : contexte, dépôt, aide de requête. Lire l'implémentation, pas seulement l'interface.
2. Suivre chaque requête jusqu'à son exécution. Un `IEnumerable` peut cacher une requête différée.
3. Compter les opérations et les transactions réelles sur le chemin d'appel.
4. Examiner filtres, projections, bornes, tri, `Include`, suivi des entités, paramètres SQL et modèle.
5. Préserver le contrat : résultats, ordre, clés générées, transactions, concurrence, journal.
6. Rapporter les constats classés, avec lieu, impact et correction. Dire ce qui n'a pas été mesuré.

## Bonnes pratiques
- Mesurer avant et après avec les logs SQL, sur des données fictives.
- Projeter plutôt que charger des entités entières. Le déchiffrement d'une donnée chiffrée reste en mémoire applicative.
- Index commençant par la clé de tenant (`CompanyId`, `CabinetId`…) sur les tables métier.
- Pagination par clé sur les grandes listes, avec un tri unique et stable.

## Erreurs à éviter
- `IgnoreQueryFilters` pour accélérer une requête : interdit sans décision.
- `ExecuteUpdate` ou `ExecuteDelete` sur une donnée protégée sans refaire droits, tenant, version et journal : ces appels contournent `SaveChanges`.
- Filtrer ou trier en SQL sur une colonne chiffrée : cela ne donne aucun résultat utile. Traiter le besoin à la conception.
- Logs SQL avec les valeurs de paramètres en production. `EnableSensitiveDataLogging` reste interdit sur une donnée réelle.
- Appliquer une migration avec `dotnet ef database update` sans accord.
- Partager un contexte entre deux opérations simultanées.

## Contrôles qualité
- [ ] Le nombre de requêtes est connu avant et après.
- [ ] Le gain est mesuré, ou présenté comme non vérifié.
- [ ] Les tests d'isolation passent avec le rôle restreint.

## Limites
Une relecture du code ne prouve pas un plan d'exécution. Les exemples de la source sont génériques et priment moins que les Rules du projet.
