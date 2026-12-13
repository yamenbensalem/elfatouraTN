---
name: reprise-existant
description: Méthode pour reprendre une brique technique d'un autre projet de Yamen par copie adaptée et tracée. À utiliser avant d'écrire une brique technique : droits, chiffrement, journal, email, PDF, sauvegarde, déploiement, tests.
---

# Reprise de l'existant

## Objectif
Ne pas redévelopper une brique existante, sans importer ses failles ni créer de dépendance entre produits.

## Périmètre
Briques techniques de MesProjetsEnProd. Le métier propre à chaque produit n'est pas concerné.

## Prérequis
- Carte des projets : `CLAUDE.md` du socle et `docs/inventaire/`.
- Rule `socle-01-securite-donnees`.

## Références
- Journal des reprises du projet cible (ex. `docs/architecture/REPRISE.md`).
- Registre des dépendances du projet cible.

## Méthode
1. Chercher la brique dans les projets et lire son code. Un nom de fichier ne prouve rien.
2. Comparer ses hypothèses à celles du projet cible : rôles, données, version de .NET, base (PostgreSQL ou SQL Server).
3. Copier le strict nécessaire depuis une version commitée, jamais depuis une modification en cours.
4. Adapter, puis écrire les tests propres au projet cible.
5. Noter source, commit ou date et changements dans le journal des reprises.
6. Faire relire par `reviewer-securite`.
7. Signaler au projet source toute faille trouvée.

## Bonnes pratiques
- Préférer une petite copie comprise à une grosse copie.
- Vérifier la version de MudBlazor et de .NET de la source.

## Erreurs à éviter
- Croire qu'une brique est sûre parce qu'elle tourne en production ailleurs.
- Ajouter une référence de projet vers un autre dépôt.
- Créer un paquet commun sans décision notée.

## Contrôles qualité
- [ ] La ligne du journal des reprises est complète.
- [ ] Les tests adaptés passent.
- [ ] La revue de sécurité est passée.
- [ ] Les licences sont vérifiées.

## Limites
Ne décide pas d'une dépendance entre produits : cette décision revient à Yamen.
