# Contribuer à QuoteBoosters

Merci de participer ! Ce guide explique comment installer le projet sur votre poste, comment organiser votre travail avec Git et ce qu'on vérifie avant d'intégrer une modification.

Le [README](README.md) décrit le projet, l'API et les règles métier en détail.

## Installer le projet sur un nouveau poste

### Prérequis

- **SDK .NET 8** ou plus récent (`dotnet --list-sdks`)
- **PostgreSQL** (12 ou plus) et, si vous voulez, **pgAdmin**
- **Git**
- **VS Code** avec l'extension **C#** (proposée automatiquement à l'ouverture du dossier)

### Étapes

1. Cloner le dépôt et se placer sur la branche `dev` :

   ```powershell
   git clone https://github.com/Theordinaire/ICYtation.git
   ```

   ```powershell
   cd ICYtation; git switch dev
   ```

2. Enregistrer **votre** chaîne de connexion PostgreSQL dans les user-secrets (elle reste sur votre poste, jamais dans Git) :

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=quoteboosters;Username=postgres;Password=VOTRE_MOT_DE_PASSE" --project src/QuoteBoosters.Api
   ```

   La base `quoteboosters` n'a pas besoin d'exister : la migration la crée.

3. Lancer le script de préparation. Il génère une clé JWT, crée les tables et insère les données d'exemple (psql vous demande alors votre mot de passe PostgreSQL) :

   ```powershell
   .\setup-once.ps1
   ```

   Options : `-DbUser`, `-Port`, `-Database`, `-DbHost`, et `-SkipSampleData` pour ne pas insérer les données d'exemple. Si psql est introuvable, exécutez `sql/exemple-donnees.sql` dans pgAdmin.

4. Lancer l'application, puis ouvrir http://localhost:5080 (Swagger sur http://localhost:5080/swagger) :

   ```powershell
   dotnet run --project src/QuoteBoosters.Api
   ```

   Dans VS Code, **F5** fait la même chose avec le débogueur.

5. Vérifier que les tests passent :

   ```powershell
   dotnet test
   ```

## Organisation des branches

| Branche | Rôle |
|---|---|
| `main` | Version stable. On n'y pousse jamais directement : elle reçoit `dev` par pull request quand une version est prête. |
| `dev` | Branche d'intégration : toutes les fonctionnalités terminées y arrivent par pull request. |
| `feature/<sujet>` | Une branche par fonctionnalité, créée depuis `dev`. Ex. `feature/echange-cartes`. |
| `fix/<sujet>` | Une correction de bug, créée depuis `dev`. Ex. `fix/compte-a-rebours`. |

### Cycle de travail

```powershell
git switch dev
```

```powershell
git pull
```

```powershell
git switch -c feature/mon-sujet
```

Codez, commitez par petites étapes, puis poussez la branche et ouvrez une **pull request vers `dev`** sur GitHub :

```powershell
git push -u origin feature/mon-sujet
```

Avant d'ouvrir la pull request, récupérez les dernières modifications de `dev` pour régler les conflits chez vous :

```powershell
git fetch origin; git rebase origin/dev
```

### Messages de commit

Une ligne courte au présent qui dit ce que fait le commit, en français, éventuellement précédée d'un type :

```
feat: ajoute l'échange de cartes entre joueurs
fix: le compte à rebours de la récompense quotidienne ne se met plus à jour
docs: explique l'ajout d'une rareté dans le README
```

Types courants : `feat`, `fix`, `refactor`, `test`, `docs`, `chore`.

## Pull requests

- Une pull request = un sujet. Mieux vaut plusieurs petites PR qu'une grosse.
- Remplissez le modèle (objet, comment tester, vérifications).
- L'intégration continue (GitHub Actions) doit être verte : compilation sans avertissement, tests, migrations à jour.
- Au moins une autre personne relit la PR avant la fusion.
- Fusionnez avec **Squash and merge** vers `dev` pour garder un historique lisible.

## Intégration continue

Le workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml) s'exécute à chaque push et pull request sur `main` et `dev`. Il :

1. compile la solution en Release, les avertissements comptant comme des erreurs ;
2. lance les tests xUnit (sans base de données) ;
3. vérifie qu'aucune migration ne manque : si vous modifiez une entité ou une configuration EF sans créer de migration, la CI échoue.

Pour reproduire la CI en local :

```powershell
dotnet build -c Release -warnaserror
```

```powershell
dotnet test -c Release
```

## Architecture : où mettre quoi

| Projet | Contient | Règle |
|---|---|---|
| `QuoteBoosters.Core` | Entités, interfaces, logique métier (`Services/`, `Drawing/`), exceptions métier | **Aucune dépendance** à EF Core ni à ASP.NET Core. C'est ici qu'on teste. |
| `QuoteBoosters.Infrastructure` | `AppDbContext`, configurations EF, migrations, repositories, BCrypt | Implémente les interfaces de Core. |
| `QuoteBoosters.Api` | Contrôleurs, DTOs, `Program.cs`, gestion d'erreurs, front (`wwwroot`) | Les contrôleurs restent minces : ils appellent un service de Core et convertissent en DTO. |
| `QuoteBoosters.Tests` | Tests xUnit | Faux stockage en mémoire (`Fakes/InMemoryStore.cs`), aléatoire et horloge simulés. |

Conventions :

- **Erreurs métier** : lever une exception dérivée de `DomainException` (dans `Core/Exceptions`). Le `DomainExceptionHandler` de l'API la transforme en ProblemDetails ; ajoutez-y le code HTTP si vous créez un nouveau type.
- **Aléatoire et temps** : toujours passer par `IRandomProvider` et `TimeProvider`, jamais `Random` ou `DateTime.Now` directement, pour que le code reste testable.
- **Opérations qui modifient plusieurs tables** (ex. ouverture de booster) : une seule transaction via `IUnitOfWork.BeginTransactionAsync`.
- **Nouvelle logique métier** = nouveaux tests dans `QuoteBoosters.Tests`.
- **Front** : JavaScript vanilla en modules ES, sans outil de build. Tous les appels HTTP passent par `wwwroot/js/api.js`. Utilisez `textContent` (via la fonction `el()` de `ui.js`) plutôt que `innerHTML` pour afficher du texte venant de l'API.
- **Textes** : l'interface et les messages d'erreur sont en français.

## Modifier le modèle de données (migrations EF Core)

1. Modifiez l'entité dans `Core/Entities` et, si besoin, sa configuration dans `Infrastructure/Persistence/Configurations`.
2. Créez la migration avec un nom explicite :

   ```powershell
   dotnet ef migrations add AjouteEchangeCartes --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api --output-dir Persistence/Migrations
   ```

3. Relisez le fichier généré (une suppression de colonne efface des données !), puis appliquez-la sur votre base :

   ```powershell
   dotnet ef database update --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api
   ```

4. Commitez **les trois fichiers** : la migration, son `.Designer.cs` et `AppDbContextModelSnapshot.cs`.

### Éviter les conflits de migrations

Deux migrations créées en parallèle sur deux branches entrent en conflit dans `AppDbContextModelSnapshot.cs`. Pour l'éviter :

- **Prévenez l'équipe** quand vous touchez au modèle de données, et fusionnez la PR rapidement.
- Si `dev` a reçu une migration pendant que vous travailliez : supprimez la vôtre, récupérez `dev`, puis recréez-la.

  ```powershell
  dotnet ef migrations remove --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api
  ```

  ```powershell
  git fetch origin; git rebase origin/dev
  ```

  Puis relancez `dotnet ef migrations add …` et `dotnet ef database update`.
- Ne modifiez jamais une migration déjà fusionnée dans `dev` : créez-en une nouvelle.

## Données : citations, raretés, boosters

- Les raretés, citations et boosters vivent **en base**, pas dans le code : on les gère dans pgAdmin ou par des scripts SQL (voir la section « Ajouter mes propres citations et raretés » du README).
- `sql/exemple-donnees.sql` sert à initialiser un poste de développement. Il doit rester ré-exécutable (pas de doublons) et commencer par `SET client_encoding = 'UTF8';` : sinon les accents sont abîmés quand on l'exécute avec psql sous Windows.
- Pour partager de nouvelles données avec l'équipe, ajoutez-les à ce script, ou créez un nouveau script ré-exécutable dans `sql/`.

## Secrets et sécurité

- **Jamais** de mot de passe, de chaîne de connexion ou de clé JWT dans le code, dans `appsettings*.json` ou dans un commit. Chacun utilise ses propres `dotnet user-secrets`.
- Si un secret a été commité par erreur : prévenez l'équipe, changez-le (mot de passe PostgreSQL, nouvelle clé JWT), puis retirez-le du dépôt. Le supprimer dans un nouveau commit ne suffit pas, il reste dans l'historique.
- Les mots de passe des joueurs sont hachés avec BCrypt : ne les journalisez jamais.

## Signaler un bug ou proposer une idée

Ouvrez une **issue** sur GitHub en décrivant :

- pour un bug : ce que vous avez fait, ce qui s'est passé, ce que vous attendiez, et le message d'erreur (réponse ProblemDetails de l'API ou console du navigateur) ;
- pour une fonctionnalité : le besoin côté joueur, et une idée de solution si vous en avez une.
