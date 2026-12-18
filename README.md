# QuoteBoosters

Application web d'ouverture de **boosters de citations** : chaque booster contient des cartes-citations tirées selon des **raretés** et des **taux de drop** configurables en base. On gagne des pièces chaque jour, on ouvre des boosters, on complète sa collection et on revend ses doublons.

- **Back** : API ASP.NET Core (.NET 8, contrôleurs), Swagger en développement
- **Base** : PostgreSQL via Entity Framework Core + Npgsql, schéma géré par migrations (code-first)
- **Front** : HTML / CSS / JavaScript vanilla servis par l'API (`wwwroot`), sans outil de build
- **Tests** : xUnit

Vous rejoignez le projet ? Lisez [CONTRIBUTING.md](CONTRIBUTING.md) : installation rapide avec `setup-once.ps1`, branches, pull requests et migrations.

## Structure

```
QuoteBoosters.sln
src/
  QuoteBoosters.Api/             Contrôleurs, DTOs, Program.cs, gestion d'erreurs, wwwroot (front)
  QuoteBoosters.Core/            Entités, interfaces, logique métier (tirage, monnaie), sans EF
  QuoteBoosters.Infrastructure/  DbContext, configurations EF, migrations, repositories, BCrypt
tests/
  QuoteBoosters.Tests/           Tests xUnit (tirage, solde, revente, récompense quotidienne)
sql/
  exemple-donnees.sql            Raretés, boosters et citations d'exemple pour pgAdmin
.config/dotnet-tools.json        Outil local dotnet-ef (version 8)
.vscode/                         launch.json (F5) et tasks.json
```

## Prérequis

- **SDK .NET 8** (ou plus récent : un SDK 9/10 sait compiler un projet `net8.0`) — vérifier avec `dotnet --list-sdks`
- **Runtime ASP.NET Core 8** (installé avec le SDK 8) — vérifier avec `dotnet --list-runtimes`
- **PostgreSQL** (12 ou plus) et **pgAdmin**
- **VS Code** avec l'extension **C#** (`ms-dotnettools.csharp`)

## 1. Créer la base dans pgAdmin

1. Dans pgAdmin, clic droit sur **Databases** → **Create** → **Database…**
2. Nom : `quoteboosters`, propriétaire : `postgres` (ou un utilisateur dédié) → **Save**.

Les tables ne se créent pas à la main : ce sont les migrations EF Core qui s'en chargent (étape 3).

> Optionnel, un utilisateur dédié (Query Tool sur la base `postgres`) :
> ```sql
> CREATE USER quoteboosters WITH PASSWORD 'choisissez-un-mot-de-passe';
> CREATE DATABASE quoteboosters OWNER quoteboosters;
> ```

## 2. Configurer les secrets (user-secrets)

La **chaîne de connexion** et la **clé JWT** ne sont pas dans `appsettings.json` : en développement elles sont stockées hors du dépôt avec `dotnet user-secrets` (dans `%APPDATA%\Microsoft\UserSecrets\`).

Depuis la racine du projet (dossier qui contient `QuoteBoosters.sln`) :

```powershell
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=quoteboosters;Username=postgres;Password=VOTRE_MOT_DE_PASSE" --project src/QuoteBoosters.Api
```

Générer une clé JWT aléatoire (64 caractères base64) et l'enregistrer :

```powershell
$bytes = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes); dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project src/QuoteBoosters.Api
```

Vérifier :

```powershell
dotnet user-secrets list --project src/QuoteBoosters.Api
```

La clé JWT doit faire au moins 32 octets ; l'API refuse de démarrer sinon (avec un message expliquant la commande à lancer). Changer la clé déconnecte tous les utilisateurs.

## 3. Créer les tables (migrations)

Restaurer l'outil `dotnet-ef` déclaré dans `.config/dotnet-tools.json`, puis appliquer les migrations :

```powershell
dotnet tool restore
```

```powershell
dotnet ef database update --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api
```

La commande lit la chaîne de connexion depuis les user-secrets (environnement `Development`). Les tables créées sont en `snake_case` (`rarities`, `quotes`, `booster_types`, `users`, `user_quotes`, `booster_openings`, `booster_opening_cards`) : pas besoin de guillemets dans pgAdmin.

## 4. Insérer les données d'exemple

Dans pgAdmin : base `quoteboosters` → **Query Tool** → ouvrir `sql/exemple-donnees.sql` → **Execute** (F5).

Il insère 5 raretés (Commune 60, Peu commune 25, Rare 10, Épique 4, Légendaire 1), 2 boosters (Classique : 5 cartes / 100 pièces ; Grand : 10 cartes / 180 pièces) et 21 citations. Il peut être relancé sans créer de doublons.

## 5. Lancer l'application

```powershell
dotnet run --project src/QuoteBoosters.Api
```

Puis ouvrir :

- **http://localhost:5080** : l'application (inscription → 500 pièces offertes)
- **http://localhost:5080/swagger** : la documentation Swagger (bouton **Authorize** : collez le jeton renvoyé par `/api/auth/login`)

Dans VS Code : **F5** (configuration « QuoteBoosters.Api » de `.vscode/launch.json`) compile, lance l'API avec le débogueur et ouvre le navigateur.

## 6. Lancer les tests

```powershell
dotnet test
```

Les tests n'ont pas besoin de PostgreSQL : ils utilisent un faux stockage en mémoire, un aléatoire simulé (`IRandomProvider`) et une horloge simulée (`FakeTimeProvider`).

## Ajouter mes propres citations et raretés

Tout se fait dans pgAdmin, **sans recompiler ni redémarrer** : l'API relit les raretés, citations et boosters à chaque requête.

### Ajouter une citation

```sql
INSERT INTO quotes (text, author, rarity_id)
SELECT 'Ma citation, avec l''apostrophe doublée.', 'Moi', id
FROM rarities WHERE name = 'Rare';
```

- `is_active` vaut `true` par défaut.
- Dans une chaîne SQL, une apostrophe s'écrit `''`.
- Vous pouvez aussi utiliser la grille de pgAdmin : clic droit sur la table `quotes` → **View/Edit Data** → **All Rows**, puis ajouter une ligne et cliquer sur **Save Data Changes** (F6). Laissez la colonne `id` vide.

### Retirer une citation

Préférez la **désactivation** à la suppression : la citation ne sort plus des boosters mais reste dans les collections qui la possèdent déjà (affichée « Retirée »).

```sql
UPDATE quotes SET is_active = false WHERE id = 12;
```

La suppression (`DELETE`) est refusée par la base si un joueur possède la citation ou l'a obtenue dans un booster.

### Remplacer toutes les citations d'exemple

Sur une base où personne n'a encore ouvert de booster :

```sql
DELETE FROM quotes;
```

Sinon, désactivez-les : `UPDATE quotes SET is_active = false;`

### Ajouter ou modifier une rareté

```sql
INSERT INTO rarities (name, color_hex, drop_weight, sort_order, sell_value)
VALUES ('Mythique', '#FF4D6D', 1, 6, 300);

UPDATE rarities SET drop_weight = 2 WHERE name = 'Légendaire';
```

- `drop_weight` est un **poids relatif**, pas un pourcentage : le taux réel d'une rareté est `poids / somme des poids des raretés tirables`. Avec 60 / 25 / 10 / 4 / 1 la somme vaut 100, donc les poids sont aussi les pourcentages ; si vous ajoutez « Mythique » avec un poids de 1, la somme passe à 101.
- Une rareté **sans citation active** (ou de poids `0`) n'est jamais tirée et les autres taux sont recalculés automatiquement.
- `color_hex` : couleur de la bordure et de l'éclat des cartes (`#RRGGBB`).
- `sort_order` : ordre d'affichage (de la plus commune à la plus rare).
- `sell_value` : pièces gagnées par doublon revendu.
- Les taux réels sont visibles dans l'application et sur `GET /api/rarities/drop-rates`.

### Ajouter un type de booster

```sql
INSERT INTO booster_types (name, price, card_count) VALUES ('Mini', 30, 2);
```

Pour le retirer de la boutique : `UPDATE booster_types SET is_active = false WHERE name = 'Mini';`

## Réglages de la monnaie

Dans `src/QuoteBoosters.Api/appsettings.json`, section `Currency` (redémarrage nécessaire) :

| Clé | Défaut | Rôle |
|---|---|---|
| `StartingCoins` | 500 | Solde d'un nouveau compte |
| `DailyReward` | 100 | Pièces de la récompense quotidienne |
| `DailyRewardCooldownHours` | 24 | Délai entre deux récompenses |

## API (préfixe `/api`)

| Méthode | Route | Auth | Description |
|---|---|---|---|
| POST | `auth/register` | — | Inscription `{ username, password }` → jeton JWT |
| POST | `auth/login` | — | Connexion → jeton JWT |
| GET | `me` | ✔ | Profil, solde, prochaine récompense |
| POST | `me/daily-reward` | ✔ | Récompense quotidienne (1 fois / 24 h) |
| GET | `boosters` | — | Types de boosters actifs |
| POST | `boosters/{id}/open` | ✔ | Ouvre un booster (transaction unique) |
| GET | `collection` | ✔ | Citations, quantités, progression par rareté |
| POST | `collection/{quoteId}/sell?quantity=N` | ✔ | Revend N doublons (il reste toujours 1 exemplaire) |
| GET | `rarities/drop-rates` | — | Pourcentage réel de chaque rareté |
| GET | `history?page=1&pageSize=10` | ✔ | Dernières ouvertures, paginées |

Les erreurs sont renvoyées au format **ProblemDetails** (RFC 7807) avec un champ `code` :

| Code | Statut | Cas |
|---|---|---|
| `validation` | 400 | Pseudo / mot de passe invalide |
| `invalid-sell-quantity` | 400 | Revente sous 1 exemplaire ou quantité ≤ 0 |
| `invalid-credentials` | 401 | Mauvais identifiants |
| `not-found` | 404 | Booster, citation ou utilisateur introuvable |
| `insufficient-coins` | 409 | Solde insuffisant (`required`, `available`) |
| `daily-reward-not-available` | 409 | Récompense déjà réclamée (`nextAvailableAt`) |
| `no-quotes-available` | 409 | Aucune citation active dans une rareté tirable |
| `username-taken` | 409 | Pseudo déjà pris |
| `concurrency-conflict` | 409 | Deux opérations simultanées sur le même solde : réessayer |
| `unique-violation` | 409 | Valeur unique déjà présente (ex. deux inscriptions simultanées du même pseudo) |

## Règles métier

- **Tirage** : pour chaque carte, une rareté est tirée de façon pondérée (`drop_weight`) parmi les raretés qui ont au moins une citation active, puis une citation active de cette rareté est tirée uniformément. L'aléatoire passe par `IRandomProvider`.
- **Ouverture atomique** : vérification du solde, débit, tirage, mise à jour de la collection (quantité + 1 si déjà possédée) et historique dans **une seule transaction**. Le solde est protégé par un contrôle de concurrence optimiste (colonne système PostgreSQL `xmin`).
- **Revente** : `sell_value × quantité`, sans jamais descendre sous 1 exemplaire.
- **Récompense quotidienne** : réclamable si 24 h se sont écoulées depuis la précédente (horloge injectée via `TimeProvider`).

## Faire évoluer le modèle

Après une modification d'une entité ou d'une configuration EF :

```powershell
dotnet ef migrations add NomDeLaMigration --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api --output-dir Persistence/Migrations
```

```powershell
dotnet ef database update --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api
```

## Dépannage

- **« Chaîne de connexion 'ConnectionStrings:Default' manquante »** : refaire l'étape 2 (le secret est lié au projet `src/QuoteBoosters.Api`).
- **`password authentication failed`** : mot de passe PostgreSQL incorrect dans la chaîne de connexion.
- **`relation "rarities" does not exist`** : lancer `dotnet ef database update` avant le script SQL.
- **« Aucune citation disponible »** à l'ouverture : aucune rareté de poids > 0 n'a de citation active ; exécuter `sql/exemple-donnees.sql` ou ajouter des citations.
- **`dotnet ef` introuvable** : lancer `dotnet tool restore` depuis la racine du projet.
