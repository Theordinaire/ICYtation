## Objet

<!-- Que change cette pull request, et pourquoi ? Lien vers l'issue : « Closes #… » -->

## Type de changement

- [ ] Nouvelle fonctionnalité
- [ ] Correction de bug
- [ ] Refactorisation / nettoyage
- [ ] Documentation
- [ ] Données ou schéma de base (migration, script SQL)

## Comment tester

<!-- Étapes pour vérifier le changement : pages à ouvrir, endpoints à appeler, données nécessaires. -->

1.

## Vérifications

- [ ] `dotnet build` passe sans avertissement
- [ ] `dotnet test` passe, et j'ai ajouté des tests si la logique métier change
- [ ] Si le modèle de données change : une migration est incluse et `dotnet ef database update` fonctionne sur une base existante
- [ ] Aucun secret (mot de passe, chaîne de connexion, clé JWT) dans le code ni dans les fichiers de configuration
- [ ] Le README ou CONTRIBUTING est à jour si l'installation ou l'usage change

## Captures d'écran

<!-- Pour un changement visible dans le front : avant / après. -->
