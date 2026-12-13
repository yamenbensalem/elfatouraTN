---
name: package-management
description: Gérer les paquets NuGet : gestion centrale des versions, fichier de verrouillage, licences, vulnérabilités. À utiliser pour ajouter, retirer, mettre à jour ou auditer un paquet.
---

# Gestion des paquets NuGet

## Objectif
Des versions figées, connues et justifiées, avec une licence vérifiée.

## Périmètre
Paquets NuGet de la solution. Composants d'agents externes : Rule `socle-04-composants-externes`.

## Prérequis
- Le registre des dépendances du projet (ex. `docs/governance/DEPENDANCES.md`). Tout nouveau paquet demande une justification et une revue (Rule `socle-00-gouvernance`).

## Références
- [Gestion centrale des paquets](https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management). `PROVENANCE.md`.

## Méthode
1. Avant d'ajouter : vérifier le besoin, la licence à la source, l'activité du paquet et son nom exact.
2. Noter dans le registre des dépendances : paquet, version, licence, raison.
3. Ajouter avec la CLI et une version explicite.

```bash
dotnet add package <Nom> --version <Version>
```

4. Activer la gestion centrale et le verrouillage à la racine de la solution.

```xml
<!-- Directory.Packages.props -->
<PropertyGroup>
  <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
</PropertyGroup>

<!-- Directory.Build.props -->
<PropertyGroup>
  <RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
</PropertyGroup>
```

5. Versionner `packages.lock.json`, et restaurer en mode verrouillé dans le pipeline.

```bash
dotnet restore --locked-mode
```

6. Auditer à chaque lot.

```bash
dotnet list package --vulnerable --include-transitive
dotnet list package --deprecated
dotnet list package --outdated
```

## Bonnes pratiques
- Variable de version commune aux paquets d'une même famille, comme EF Core ou MudBlazor.
- Dans un projet : `<PackageReference Include="..." />`, sans version.
- Source limitée à `nuget.org` dans `NuGet.config`, avec `<clear />`.
- Mise à jour dans un commit à part, avec les tests et la lecture des notes de version.

## Erreurs à éviter
- Mélanger des versions centrales et des versions dans les projets.
- `VersionOverride` sans décision notée.
- Version flottante ou préversion en production.
- Mot de passe de flux écrit dans `NuGet.config` ou en clair sur la ligne de commande.
- Outil installé globalement sans version ni revue.
- Supposer une licence : QuestPDF (licence communautaire sous conditions de chiffre d'affaires) et MediatR (licence commerciale depuis la v13) se vérifient à chaque montée de version.

## Contrôles qualité
- [ ] Le paquet est noté dans le registre des dépendances, avec sa licence.
- [ ] `dotnet restore --locked-mode` passe.
- [ ] Aucune vulnérabilité élevée ou critique n'est ouverte sans décision.

## Limites
`--vulnerable` dépend de la base d'avis de la source configurée. Un audit de paquet ne prouve pas l'absence de code malveillant.
