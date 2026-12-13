# Socle 01 — Sécurité et données sensibles

Source : dépôt socle. Périmètre : tout code, configuration, journal et test.

- Aucun secret (mot de passe, clé, jeton, chaîne de connexion de production) dans le dépôt, un prompt, un journal ou un message de commit.
- Les droits se vérifient côté serveur, dans une couche de confiance. Masquer un bouton n'est pas un contrôle.
- Multi-tenant : toute donnée métier porte sa clé de tenant et passe par un filtre global. `IgnoreQueryFilters` est interdit sans décision notée.
- SuperAdmin (gestion de plateforme) n'a aucun accès aux données métier ; seul Admin bénéficie d'un bypass de permission (voir `CLAUDE.md` global, Architecture multi-tenant).
- Données sensibles (santé, paie, identité, secrets, factures) : jamais dans un journal, une URL, le stockage du navigateur ni un message d'erreur affiché.
- `exception.Message` ne s'affiche jamais tel quel à l'utilisateur : message générique à l'écran, détail au journal.
- Tests, captures et démonstrations : données fictives seulement.
- Une revue de sécurité suit la skill `owasp-security`, et `reviewer-securite` rend le verdict.

Contrôle : `reviewer-securite`.
