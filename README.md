# Game Night Tracker

A .NET 9 REST API for tracking board game nights: who played which game, when, and with what score.
It uses Entity Framework Core and PostgreSQL.

## Run it

You need the .NET 9 SDK and Docker Desktop.

```bash
docker compose up -d
dotnet run --project src/GameNightTracker.Api
```

Then open http://localhost:5036/swagger.

In Development the app creates the tables and adds demo data to an empty database on startup.

- **App stops with a database connection error?** The database may still be starting. Wait a few
  seconds and run it again.
- **Port 5432 already in use?** Stop the other PostgreSQL first, for example
  `brew services stop postgresql@16`.
- **Start over with fresh demo data:** `docker compose down -v`, then run the two commands above again.
  This deletes this project's database.

## Tests

```bash
dotnet test
```

The tests use SQLite in memory, so they need neither Docker nor PostgreSQL.

## Endpoints

| Address | Methods |
|---|---|
| `/api/players`, `/api/players/{id}` | GET, POST, PUT, DELETE |
| `/api/games`, `/api/games/{id}` | GET, POST, PUT, DELETE |
| `/api/game-nights`, `/api/game-nights/{id}` | GET, POST, PUT, DELETE |
| `/api/game-nights/{id}/players` | GET: who attended, with scores |
| `/api/attendances`, `/api/attendances/{id}` | POST, PUT (score only), DELETE |
| `/api/players/search` | GET |

Errors come back as `ProblemDetails`: 400 for invalid input, 404 for a missing record, 409 for a conflict
(for example a duplicate email, a full game night, or deleting a game that has nights).

## Search

```
GET /api/players/search?name=&email=&gameTitle=&from=&to=&sortBy=
```

Every parameter is optional. Dates are written as `2026-11-14`, and `sortBy` is `name` (default) or `email`.
Each player is returned with their game nights. `gameTitle`, `from` and `to` narrow both the players
and the nights listed for them.

```
/api/players/search?name=ada
/api/players/search?gameTitle=chess
/api/players/search?from=2026-11-14&to=2026-11-14&sortBy=email
```

More examples are in [GameNightTracker.Api.http](src/GameNightTracker.Api/GameNightTracker.Api.http).
You can run them from your editor, for instance with the REST Client extension.

## Course requirements

Apart from `tests/`, the paths below are inside `src/GameNightTracker.Api/`.

| Requirement | Where |
|---|---|
| At least 3 related tables | `Models/`: Player, Game, GameNight, Attendance |
| CRUD | `Controllers/` |
| Search across several tables | `Services/PlayerSearchService.cs` |
| LINQ built from the search arguments | The same file: optional filters and an expression-tree sort |
| Unit tests and mocks | `tests/`, with Moq in `PlayerSearchControllerTests.cs` |
