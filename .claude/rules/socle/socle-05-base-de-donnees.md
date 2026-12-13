---
paths:
  - "**/*.cs"
  - "**/Migrations/**"
  - "**/*.sql"
---

# Socle 05 — Base de données et EF Core

Source : dépôt socle. Périmètre : accès aux données, migrations.

- Les pièges EF Core du `CLAUDE.md` global s'appliquent : `Update()` uniquement sur une entité détachée, `DetachStaleTrackedEntry` avant `Update()`/`Remove()` dans un circuit Blazor Server, `SaveChangesAsync` qui annexe `InnerException.Message`.
- Numéro séquentiel (code client, référence) : `MAX(numéro existant) + 1`, jamais `COUNT(*) + 1`.
- Une migration suit la skill `database-migrations` : relue, testée sur base vide et base remplie, script idempotent, jamais modifiée après livraison.
- `dotnet ef database update` en production : jamais sans l'accord de Yamen. Arrêter l'application avant toute mise à jour locale (verrou de DLL).
- Montant : `decimal`, jamais `double` ni `float`. Arrondi selon le marché (EUR à 2 décimales, TND à 3).
- Optimisation : skill `optimizing-ef-core-queries`, mesure avant et après.
- `stack/` suppose PostgreSQL : sur SQL Server (`elfatouraTN`, `vente-voiture`), vérifier chaque conseil avant de l'appliquer.

Contrôle : `reviewer-securite`, `qa-tests`.
