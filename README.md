# TP3 — Relations, Seed Data & DbContext

Projet construit à partir de l'état final du TP2 (le projet garde le nom `TP1_ASP_Core`).

## Réponses

### 2. SQL généré et AsNoTracking

- **Include** génère un `INNER JOIN` qui sélectionne **toutes** les colonnes de `Customers` et `MembershipTypes`.
- **Select vers un ViewModel** génère la même jointure mais ne sélectionne que les 4 colonnes utiles : moins de données transférées, et rien n'est suivi puisqu'aucune entité n'est retournée.
- `AsNoTracking()` ne change pas le SQL. Il évite que EF conserve les objets pour détecter les modifications : moins de mémoire et lecture plus rapide, adapté aux pages en lecture seule.

### 2. Erreurs de ModelState

`ModelState.Values` contient une entrée par champ ; `SelectMany(v => v.Errors)` rassemble toutes les erreurs en une seule liste, `Select(e => e.ErrorMessage)` ne garde que les messages. La vue affiche toutes les erreurs ensemble en haut du formulaire, en plus des messages par champ (`asp-validation-for`).

### 3. Seed data

Les clés primaires sont explicites et stables (Guid fixes dans le JSON), seules les clés étrangères sont renseignées, et chaque `DbContext` sème ses propres tables. La relation Genre–Movie utilise `DeleteBehavior.Restrict` : un genre utilisé ne peut pas être supprimé, ce qui évite de supprimer en cascade tous ses films.

### 4.2 Location sur deux bases

`RentalService` réserve d'abord le film par un `UPDATE ... WHERE IsAvailable = 1` atomique (`ExecuteUpdateAsync`), ce qui empêche deux locations simultanées du même film (concurrence). Il écrit ensuite la location ; si cette écriture échoue, une **compensation** remet `IsAvailable` à `true`. Il n'existe pas de transaction commune aux deux bases.

### 5. MongoDB

Les avis d'un film sont lus avec `Find(r => r.MovieId == id)`, insérés avec `InsertOneAsync`, et la moyenne est calculée à partir de la liste des notes. Le film vient de SQL Server et les avis de MongoDB ; le `MovieDetailsViewModel` les réunit dans la vue.