---
name: owasp-security
description: Méthode de revue de sécurité du code : tri des constats, format de rapport, OWASP Top 10:2025 et ASVS 5.0, adaptés à Blazor Server et EF Core. À utiliser pour relire un changement ou un lot, et avant d'écrire une authentification, un droit, un chiffrement ou un traitement d'entrée.
---

# Revue de sécurité OWASP

## Objectif
Trouver les failles réellement exploitables, et ne pas noyer le rapport sous des alertes théoriques.

## Périmètre
Code, configuration et dépendances du projet. Les listes OWASP pour LLM et agents ne sont pas reprises : à ajouter dans le projet qui intègre de l'IA. Serveur et hébergement : `stack/DEPLOY_VPS_OVH.md`.

## Prérequis
- Rules `socle-01-securite-donnees` et `socle-04-composants-externes`.
- Le diff complet ou les fichiers de la zone relue.

## Références
- `references/review-checklist.md` : liste de contrôle de l'étape 3.
- Skills métier du projet (ex. `medical-data-security` dans cabinetmedical), qui priment sur ce Skill dans leur domaine.
- ASVS 5.0.0 officiel : https://github.com/OWASP/ASVS/tree/v5.0.0/5.0
- Provenance et modifications : `PROVENANCE.md`.

## Méthode
1. **Repérer les entrées et les frontières de confiance** : paramètres de route et de requête, champs de formulaire, cookies, fichiers, appels JS vers .NET, réponses de services tiers. Noter où les droits sont vérifiés.
2. **Charger les références utiles** : la liste de contrôle, et le Skill métier de la zone.
3. **Chercher les candidats** : parcourir les sections concernées, puis suivre chaque candidat depuis son entrée jusqu'à son point d'effet.
4. **Trier chaque candidat** avec les quatre questions ci-dessous. Écarter ou rétrograder ce qui échoue.
5. **Rapporter** au format ci-dessous, du plus grave au moins grave.

### Les quatre questions avant de signaler
1. L'entrée est-elle vraiment contrôlée par un attaquant ? Une constante ou une configuration interne ne l'est pas.
2. Le point d'effet est-il atteignable avec cette entrée ? Chercher la validation, l'ORM ou le contrôle déjà présent.
3. Quelle est la portée : qui peut déclencher, pour obtenir quoi, à travers quelle frontière ?
4. L'attaquant peut-il faire chaque étape depuis sa position ? Sinon, le constat est « À vérifier », pas « Élevé ».

### Format d'un constat
```
[GRAVITÉ] Titre (CWE-###, OWASP A##:2025)
Lieu :      chemin/fichier.ext:ligne
Chemin :    entrée -> étapes -> point d'effet
Impact :    qui peut déclencher, ce qu'il obtient, la frontière franchie
Correction : le changement concret
Confiance : Confirmé | Probable | À vérifier (dire ce qui n'a pas été vu)
```

| Gravité | Sens | Verdict de `reviewer-securite` |
|---|---|---|
| Critique | Exécution de code, contournement d'authentification, exposition massive | Bloquant |
| Élevée | Exploitation authentifiée franchissant une frontière : autre tenant, rôle sans droit sur la donnée | Bloquant |
| Moyenne | Conditions inhabituelles, ou impact limité aux données de l'attaquant | À corriger |
| Faible | Manque de défense en profondeur, sans chemin d'exploitation | Suggestion |
| Info | Durcissement, à présenter comme n'étant pas une faille | Suggestion |

Tout accès possible à une donnée sensible (santé, paie, secret, facture d'un autre tenant) sans droit est au moins Élevé, même si l'attaquant est déjà connecté.

### OWASP Top 10:2025
| N° | Catégorie | Prévention |
|---|---|---|
| A01 | Contrôle d'accès défaillant, y compris SSRF | Refus par défaut, contrôle serveur, appartenance vérifiée |
| A02 | Mauvaise configuration | Durcir, retirer les valeurs par défaut |
| A03 | Chaîne d'approvisionnement logicielle | Versions figées, intégrité, audit (Skill `package-management`) |
| A04 | Défaillances cryptographiques | AES-GCM, TLS 1.2 ou plus, Argon2 ou bcrypt |
| A05 | Injection | Requêtes paramétrées, validation, API sûres |
| A06 | Conception non sécurisée | Modèle de menace, limites de débit |
| A07 | Échecs d'authentification | MFA, mots de passe compromis, sessions sûres |
| A08 | Intégrité des logiciels et des données | Signatures, sérialisation sûre |
| A09 | Journalisation et alerte défaillantes | Tracer les événements de sécurité |
| A10 | Mauvaise gestion des cas exceptionnels | Refus en cas d'erreur, détails cachés |

### ASVS 5.0 : exigences repères
Identifiants contrôlés sur la version 5.0.0. Les identifiants de la version 4 ne correspondent pas. Repère proposé : niveau 2.

**Niveau 1**
- Mot de passe d'au moins 8 caractères, 15 recommandés (6.2.1), sans règle de composition (6.2.5), collage et gestionnaires permis (6.2.7), 3000 mots de passe courants bloqués (6.2.4).
- Protection contre le bourrage d'identifiants et la force brute (6.3.1), aucun compte par défaut (6.3.2).
- Jeton de session aléatoire et unique (7.2.3), nouveau à chaque authentification (7.2.4), inutilisable après déconnexion ou expiration (7.4.1).
- Droits explicites par fonction et par donnée (8.2.1, 8.2.2), appliqués dans une couche de confiance (8.3.1).
- Requêtes paramétrées ou ORM (1.2.4), appels système paramétrés (1.2.5), encodage de sortie selon le contexte (1.2.1 à 1.2.3), pas d'exécution dynamique de code (1.3.2).
- Validation des entrées (2.2.1) dans une couche de confiance (2.2.2).
- TLS à jour (12.1.1, 12.2.1, 12.2.2), chiffrements approuvés (11.3.1, 11.3.2), aucune donnée sensible dans l'URL (14.2.1).

**Niveau 2**
- MFA (6.3.3), mots de passe compromis refusés (6.2.12), pas de renouvellement forcé (6.2.10).
- Journal des authentifications, des refus, des événements de sécurité et des erreurs (16.3.1 à 16.3.4), avec qui, quoi, quand, où, sur horloge synchronisée (16.2.1, 16.2.2).
- Journal protégé contre l'injection et la modification (16.4.1, 16.4.2), transmis à un système séparé (16.4.3). Message d'erreur générique pour l'utilisateur (16.5.1).

## Bonnes pratiques
- Annoncer clairement un constat théorique, et dire quand rien d'exploitable n'a été trouvé.
- Si l'atteignabilité ne peut pas être établie, le dire au lieu de trancher.
- Utiliser `security-review` en second regard, jamais à la place de cette méthode.

## Erreurs à éviter
- Signaler un motif sans suivre le chemin d'exploitation.
- Compléter le rapport avec des remarques Info pour paraître complet.
- Conclure à un droit manquant sans chercher le contrôle dans le cas d'usage.
- Donner un identifiant ASVS de mémoire : le vérifier dans la version 5.0.0.

## Contrôles qualité
- [ ] Les cinq étapes sont faites, et chaque constat a passé les quatre questions.
- [ ] Chaque constat a un lieu, un chemin, un impact, une correction et une confiance.
- [ ] Les chemins secondaires sont vus : URL directe, export, impression, tâche de fond.

## Limites
Ne remplace ni un test d'intrusion ni un audit externe. Le Top 10:2025 est repris de la source sans contrôle sur le site d'OWASP.
