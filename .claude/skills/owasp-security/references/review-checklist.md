# Liste de contrôle de revue

Pour l'étape 3 de `SKILL.md`. Sauter les sections que le changement ne touche pas. Un point non
coché est une piste à suivre, pas un constat : il passe d'abord par les quatre questions.

## Blazor Server et EF Core (ajout du projet)
- [ ] Un identifiant reçu par route, requête ou appel JS est contrôlé contre le tenant courant et le rôle.
- [ ] Le droit est vérifié dans le cas d'usage. `[Authorize]` sur la page ne suffit pas.
- [ ] Aucun `MarkupString` sur une donnée saisie.
- [ ] Aucun service scopé ni singleton ne conserve de donnée sensible entre deux actions : un circuit vit longtemps.
- [ ] Aucune donnée sensible n'est chargée ni tracée pendant le prérendu.
- [ ] Contexte EF court par action, créé par `IDbContextFactory`. Aucun `DbContext` dans un composant.
- [ ] Pas de `FromSqlRaw` concaténé, pas d'`IgnoreQueryFilters` sur une donnée métier sans décision.
- [ ] `[JSInvokable]` : les arguments venus du navigateur sont traités comme des entrées non fiables.
- [ ] `DetailedErrors` et les détails de circuit sont désactivés en production.
- [ ] `exception.Message` n'arrive jamais à l'écran. Il va au journal, sans donnée sensible.

## Entrées (A05)
- [ ] Toute entrée est validée côté serveur, avec une limite de longueur et de préférence une liste blanche.
- [ ] Requêtes paramétrées, jamais de concaténation.
- [ ] Sortie encodée selon son contexte : HTML, attribut, URL, JS, CSS.
- [ ] Commandes système appelées avec une liste d'arguments, jamais une chaîne de shell.
- [ ] Analyseurs XML sans résolution d'entités externes.
- [ ] Aucun modèle de document construit à partir d'une entrée utilisateur.

## Authentification et sessions (A07)
- [ ] Mots de passe hachés avec Argon2 ou bcrypt.
- [ ] Jetons de session d'au moins 128 bits d'entropie, nouveaux à la connexion.
- [ ] Sessions invalidées à la déconnexion, au changement de mot de passe et à la désactivation du compte.
- [ ] Cookies `HttpOnly`, `Secure` et `SameSite=Lax` ou plus strict.
- [ ] Double authentification du médecin (Rule `02`).

## Contrôle d'accès (A01)
- [ ] Droit vérifié à chaque action, refus par défaut.
- [ ] Contrôle au niveau de l'objet : appartenance au tenant et droit du rôle, pas seulement « connecté ».
- [ ] Chemins d'élévation de privilège relus.
- [ ] Requêtes HTTP qui modifient un état protégées contre le CSRF.
- [ ] Redirections validées sur une liste blanche.
- [ ] CORS : pas d'origine `*` avec identifiants, pas d'origine renvoyée telle quelle.

## Requêtes côté serveur, SSRF (A01)
- [ ] URL fournie par l'utilisateur validée sur une liste blanche d'hôtes et de schémas.
- [ ] Plages privées, de bouclage et locales bloquées, y compris après résolution DNS.
- [ ] Redirections revalidées à chaque saut.

## Fichiers (A01)
- [ ] Type d'un fichier reçu validé par son contenu, pas par son extension.
- [ ] Fichiers stockés hors de la racine web, servis après contrôle des droits, sans exécution.
- [ ] Taille et quota limités.
- [ ] Chemins issus d'une entrée normalisés et confinés à un dossier de base.
- [ ] Extraction d'archive protégée contre `../` et les bombes de décompression.

## Conception (A06)
- [ ] Montants, rôles et transitions d'état décidés côté serveur, jamais repris du client.
- [ ] Limites de débit sur la connexion, la réinitialisation, le code à usage unique.
- [ ] Parcours en plusieurs étapes impossibles à sauter, réordonner ou rejouer.
- [ ] Mises à jour de solde atomiques, sans course entre contrôle et écriture.

## Configuration (A02)
- [ ] Mode débogage et outils de développement désactivés en production.
- [ ] Comptes par défaut retirés.
- [ ] Fonctions, ports et méthodes HTTP inutiles désactivés.
- [ ] En-têtes présents : CSP, HSTS, `X-Content-Type-Options: nosniff`, `Referrer-Policy`.
- [ ] Conteneur sans privilège ni secret dans ses couches.

## Dépendances (A03)
- [ ] Fichier de verrouillage versionné, versions figées.
- [ ] Vulnérabilités et paquets abandonnés recherchés, licence notée dans `DEPENDANCES.md`.
- [ ] Nom de paquet vérifié contre le typosquatting et la confusion de dépendances.
- [ ] Scripts tiers auto-hébergés ou protégés par l'intégrité de sous-ressource.
- [ ] Scripts de build et de pipeline relus.

## Sérialisation et intégrité (A08)
- [ ] Aucune désérialisation de donnée non fiable avec `BinaryFormatter`, `JavaScriptSerializer` ou `TypeNameHandling.All`.
- [ ] JSON validé, avec une liste de types autorisés.

## Protection des données (A04)
- [ ] Données sensibles et sauvegardes chiffrées selon les exigences du projet.
- [ ] TLS pour les données en transit.
- [ ] Aucune donnée sensible dans les URL ni les logs.
- [ ] Secrets hors du code, de l'historique git et des couches de conteneur.
- [ ] Chiffrement authentifié (AES-GCM), nonce unique, aléa cryptographique.
- [ ] Secrets et jetons comparés en temps constant.

## Erreurs et journaux (A09, A10)
- [ ] Aucune pile d'appels montrée à l'utilisateur.
- [ ] En cas d'erreur, l'accès est refusé.
- [ ] Exceptions journalisées avec leur contexte. Pas de `catch` vide.
- [ ] Réponses uniformes : pas d'énumération de comptes par le message ou le temps.
- [ ] Authentifications, refus et échecs des contrôles de sécurité journalisés.
- [ ] Journaux sans identifiant de connexion, jeton ni donnée sensible, entrées encodées.
