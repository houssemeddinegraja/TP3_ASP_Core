# TP2 — Entity Framework Core & CRUD

Projet construit à partir de l'état final du TP1 (le projet garde le nom `TP1_ASP_Core`).

## Lancer le projet

```bash
podman start sqlserver mongodb
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'Server=localhost,1433;Database=CinemaDb;User Id=sa;Password=...;TrustServerCertificate=True;'
dotnet user-secrets set "ConnectionStrings:DefaultConnection2" 'Server=localhost,1433;Database=CinemaRentalDb;User Id=sa;Password=...;TrustServerCertificate=True;'
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet watch run
```

| URL | Contenu |
|---|---|
| `/Movie` | CRUD des films, avec tri et pagination |
| `/Genre` | liste et création des genres |
| `/Rental` | locations (deux `DbContext`) |
| `/Review` | avis clients (MongoDB) |

---

## Réponses

### I. Code First : configuration et migration

- Le TP est réalisé sous **Linux (Fedora)** : `(localdb)` et `Trusted_Connection` n'existent pas sur Linux. SQL Server tourne dans un conteneur Podman, avec une authentification SQL (`sa`). La chaîne de connexion est stockée dans les **User Secrets** ; `appsettings.json` ne contient qu'un `CHANGE_ME`.
- Les packages EF Core sont en version **10.x** (projet en .NET 10).
- Les migrations `InitialCreate` (tables) et `SeedGenres` (données initiales) sont séparées, comme demandé.

### II. Contrôleurs et vues

- `MovieController` lit les films depuis la base via `ApplicationDbContext` injecté (`AsNoTracking()` + `ToListAsync()`).
- `GenreController` : Index et Create, vues générées avec `dotnet aspnet-codegenerator` (équivalent en ligne de commande du scaffolding de Visual Studio).
- Le champ `Name` est non nullable (`<Nullable>enable</Nullable>`), donc ASP.NET Core le considère automatiquement comme **obligatoire** lors de la validation.

### C'est à vous

#### 1. Relation Genre – Movie

Migration `AddGenreToMovie`. Les films existaient déjà dans la table : la nouvelle colonne `GenreId` (non nullable) aurait reçu la valeur par défaut `0`, qui ne correspond à aucun genre, et la clé étrangère aurait été refusée. La valeur par défaut a donc été modifiée à `1` (Action) dans la migration avant de l'appliquer.

#### 2. CRUD complet de Movie

- **Index** : `Include(m => m.Genre)` charge le genre dans la même requête SQL (jointure).
- **Create / Edit** : la liste des genres est fournie à la vue via une `SelectList`.
- **Delete** : page de confirmation en GET, suppression uniquement en POST (`[ActionName("Delete")]`).
- Vues Create, Edit et Delete générées par scaffolding.

#### 3. Tri dynamique et pagination

Paramètres `sortOrder`, `page` et `pageSize` (5 par défaut). La requête est construite avec `OrderBy`, `Skip` et `Take`, puis exécutée en une seule requête SQL (`ORDER BY ... OFFSET ... FETCH NEXT`). Un tri est toujours appliqué (par `Id` par défaut), car sans ordre la pagination n'est pas stable.

### Partie avancée

#### 1. Deux DbContext

- `ApplicationDbContext` (catalogue : `Movie`, `Genre`) pointe sur `CinemaDb`, `RentalDbContext` (location : `Customer`, `Rental`) sur `CinemaRentalDb`.
- Chaque contexte a sa propre chaîne de connexion, ses propres migrations (`--context`, dossier `Migrations/Rental`) et son propre suivi des modifications.
- L'utilisation de `DbContextOptions<T>` (générique) est indispensable : elle permet à chaque contexte de recevoir ses propres options.

**Comportements observés :**

- **Pas de transaction commune.** Louer un film nécessite deux `SaveChanges` (un `Rental` dans `CinemaRentalDb`, `IsAvailable = false` dans `CinemaDb`). Avec une panne simulée entre les deux, la location est enregistrée mais le film reste disponible : les données deviennent **incohérentes**. Chaque `SaveChanges` est une transaction distincte ; une transaction couvrant deux bases nécessiterait une transaction distribuée, non supportée sous Linux.
- **Pas d'intégrité référentielle entre les bases.** Une clé étrangère ne peut pas référencer une table d'une autre base : une location avec `MovieId = 999` (film inexistant) est acceptée.
- **Pas de jointure.** `Include` est impossible entre les deux contextes : il faut exécuter des requêtes séparées puis assembler les résultats en mémoire.

#### 2. MongoDB pour les avis clients

Connexion avec le driver officiel `MongoDB.Driver` à une instance MongoDB lancée dans Podman. Les avis sont stockés dans la collection `reviews` de la base `CinemaReviews`.

**Changements notés par rapport à SQL Server / EF Core :**

- **Schéma** : aucun schéma imposé par la base. Les documents d'une même collection peuvent avoir des champs différents (un document inséré avec un champ supplémentaire est accepté). La structure est définie uniquement par la classe C# ; `[BsonIgnoreExtraElements]` permet de lire des documents contenant des champs inconnus.
- **Migrations** : aucun outil de migration (`dotnet ef migrations` n'existe pas ici). La base et la collection sont créées automatiquement à la première insertion. L'évolution de la structure se gère dans le code (champs optionnels, valeurs par défaut).
- **Transactions** : une écriture est atomique au niveau d'**un document**. Les transactions multi-documents existent mais nécessitent un *replica set* (non disponible avec une instance seule), et aucune transaction ne peut englober à la fois MongoDB et SQL Server.
- **Relations** : pas de clés étrangères ni de jointures avec le catalogue SQL. `MovieId` est une simple valeur, et les noms des films sont récupérés par une requête séparée (comme pour le deuxième `DbContext`). Les données liées sont plutôt **imbriquées** dans le document (ex. la liste `Tags`).
- **Accès aux données** : pas de `DbContext`, pas de suivi des modifications ni de `SaveChanges`. On manipule directement une `IMongoCollection<Review>` (`InsertOneAsync`, `Find`), et chaque opération est écrite immédiatement.
- **Identifiants** : un `ObjectId` généré par MongoDB au lieu d'un entier auto-incrémenté (`IDENTITY`).
