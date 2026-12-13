---
name: assertion-quality
description: Évaluer la qualité des assertions d'une suite de tests .NET : tests sans assertion, assertions triviales ou circulaires, absence de refus. À utiliser avant QA PASSED, ou quand des tests passent sans donner confiance.
---

# Qualité des assertions

## Objectif
Détecter les tests qui passent sans rien prouver.

## Périmètre
Tests xUnit du projet. Hors écriture de nouveaux tests et hors taux de couverture.

## Prérequis
- Stratégie de tests du projet si elle existe. Rule `socle-02-tests-documentation`.

## Références
- `PROVENANCE.md`.

## Méthode
1. Lire les tests et, si possible, le code testé.
2. Classer chaque assertion : égalité, booléen, nul, exception, type, texte, collection, comparaison, approximation, négative, état ou effet, structure.
3. Compter : tests sans assertion, tests triviaux, tests circulaires, tests à une seule catégorie, tests avec une assertion négative.
4. Pour chaque assertion dite faible, **donner une valeur erronée réaliste qui la ferait passer quand même**. Sans contre-exemple, ne pas la déclarer faible.
5. Rapporter : verdict, tableau par test si la suite est petite, tableau de mesures si elle est grande, recommandations nommant le test et l'assertion à ajouter.

### Exigences du socle
- **Test de refus :** vérifier l'échec précis et l'absence d'effet. Vérifier aussi qu'aucune donnée n'est rendue et qu'aucune écriture n'a eu lieu.
- **Calcul financier :** comparer à une valeur littérale validée, en `decimal`, jamais recalculée par la même formule.
- **Accès à une donnée sensible :** vérifier la trace écrite, et l'absence de la donnée elle-même dans cette trace.
- **Chiffrement :** vérifier que la valeur en base diffère du texte clair et que le déchiffrement croisé échoue.

## Bonnes pratiques
- Une vérification de `null` suivie d'une vraie assertion n'est pas triviale.
- Une assertion booléenne sur une propriété précise n'est pas triviale.
- Un test d'exception peut n'avoir qu'une assertion, si le type et l'absence d'effet sont pertinents.
- Dire que la suite est bonne quand elle l'est.

## Erreurs à éviter
- Confondre le nombre d'assertions et leur variété.
- `Assert.NotNull(resultat)` seul sur une lecture protégée.
- Assertion circulaire : comparer une valeur à elle-même, ou à la même formule que le code.
- `Assert.ThrowsAsync` non attendu : le test passe sans rien vérifier.
- Tester un refus par l'absence de bouton.
- Recommander des assertions variées sans bug réel à attraper.

## Contrôles qualité
- [ ] Les comptes s'additionnent et chaque recommandation nomme un test précis.
- [ ] Chaque assertion faible a son contre-exemple.
- [ ] Les tests de refus vérifient l'absence d'effet.

## Limites
Ne prouve pas qu'un test attraperait un bug précis : c'est le rôle d'une revue ou d'un test de mutation, non retenu ici.
