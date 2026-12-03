# GymApp

REST API for a gym training catalogue, built with ASP.NET Core and a layered
architecture:

```
Api ──► Infrastructure ──► Application ──► Domain
```

## Theme

The domain is a gym training catalogue.

| Role | Entity |
| --- | --- |
| Main entity | `Exercise` |
| Group entity | `MuscleGroup` |
| Link entity | `ExerciseMuscleGroup` |
| Attachment entity | `ExerciseImage` |
| Owned value object | `ExerciseAttributes` (stored as `jsonb`) |

An `Exercise` has a unique title, a description, calories burned per hour,
an equipment flag, sets, reps, an owned `Attributes` value object and belongs
to one or more `MuscleGroup`s. Images uploaded for an exercise are tracked as
`ExerciseImage` attachments and stored on disk under `uploads/{exerciseId}`.

`ExerciseAttributes` is a value object owned by `Exercise`. It holds the
difficulty, required equipment and free-form notes and is persisted as a
single PostgreSQL `jsonb` column.

As an extension beyond the minimum scope, the API also models **workout
plans**: a `Workout` has a unique name, a description, a scheduled date and a
list of exercises with planned sets and reps (`WorkoutExercise`). Workouts
reuse the existing `Exercise` catalogue and do not change the role mapping
above.

## Projects

| Project | Responsibility |
| --- | --- |
| `Domain` | Entities, value objects and domain rules, no external dependencies |
| `Application` | Commands, queries, validators and repository abstractions |
| `Infrastructure` | EF Core persistence, file storage and notifications |
| `Api` | Controllers, DTOs and application setup |

## Architecture

Write operations are modelled as MediatR commands handled in `Application`.
Read operations go through the `IExerciseQueries` and `IMuscleGroupQueries`
interfaces, so controllers never depend on the write side for reads.

```csharp
[HttpPost]
public async Task<ActionResult<ExerciseDto>> CreateExercise(
    [FromBody] CreateExerciseDto request,
    CancellationToken cancellationToken)
{
    var command = new CreateExerciseCommand { /* ... */ };
    var result = await sender.Send(command, cancellationToken);
    // ...
}
```

Each command has a FluentValidation validator in the same folder. The
`ValidationBehaviour` pipeline behaviour runs all registered validators before
the handler, and `ValidationExceptionFilter` turns failures into a
`400 ValidationProblemDetails` response. Data annotation failures on DTOs are
handled by `[ApiController]` in the same shape.

## Typed identifiers

`Exercise`, `MuscleGroup` and `ExerciseImage` expose strongly typed ids
(`ExerciseId`, `MuscleGroupId`, `ExerciseImageId`) instead of raw `Guid`s.
EF Core value converters keep the database columns as `uuid`, so the schema
does not change.

Repository lookups return `Option<T>` rather than nullable references, and
command handlers return `Either<TError, TResult>`. Controllers unwrap the
result with `Match`, mapping the error side to a response. The exercise and
workout update handlers open a transaction through `ITransactionManager`,
commit on `Right` and let the transaction roll back on `Left` or an exception.

## Error handling

Each aggregate has an exception hierarchy in `Application`:

| Error | Status |
| --- | --- |
| `...AlreadyExistsException` | `409 Conflict` |
| `...NotFoundException` | `404 Not Found` |
| `ExerciseGroupsNotFoundException` | `404 Not Found` with the missing ids |
| `WorkoutExercisesNotFoundException` | `404 Not Found` with the missing ids |
| `...UnhandledException` | `500 Internal Server Error` |

`ExerciseErrorFactory` and `MuscleGroupErrorFactory` in `Api` convert those
errors into `ObjectResult`s, so controllers stay free of `try`/`catch` blocks.
`WorkoutErrorFactory` does the same for the workout aggregate.

## Persistence

PostgreSQL is accessed through EF Core with snake_case naming. The connection
string is bound to the strongly typed `DatabaseSettings` class from
`ConnectionStrings:DefaultConnection` and validated on startup. Local
development uses the default in `src/Api/appsettings.Development.json`.
Migrations are applied automatically on startup.

```bash
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api --output-dir Persistence/Migrations
```

## Endpoints

### Exercises

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/exercises` | List exercises with muscle groups and images |
| `GET` | `/exercises/{id}` | Get a single exercise |
| `POST` | `/exercises` | Create an exercise |
| `PUT` | `/exercises/{id}` | Update an exercise |
| `DELETE` | `/exercises/{id}` | Delete an exercise |
| `POST` | `/exercises/{id}/images` | Upload an image attachment (`multipart/form-data`) |

### Muscle groups

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/muscle-groups` | List muscle groups |
| `GET` | `/muscle-groups/{id}` | Get a single muscle group |
| `POST` | `/muscle-groups` | Create a muscle group |

### Workouts

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/workouts` | List workouts with their exercises |
| `GET` | `/workouts/{id}` | Get a single workout |
| `POST` | `/workouts` | Create a workout |
| `PUT` | `/workouts/{id}` | Update a workout and re-sync its exercises |
| `DELETE` | `/workouts/{id}` | Delete a workout |

Creating or updating an exercise requires at least one existing muscle group
id. Duplicate titles and duplicate muscle group names return `409`. Workouts
follow the same rules: the name is unique, every referenced exercise must
exist, and `PUT` replaces the planned exercise list in one transaction.

## Run

If PostgreSQL is not already running locally, start one that matches the
default connection string:

```bash
docker run --name gym-postgres \
  -e POSTGRES_PASSWORD=4321 \
  -e POSTGRES_DB=gym-db \
  -p 5432:5432 \
  -d postgres:latest
```

Then start the API:

```bash
dotnet run --project src/Api
```

The database schema is created automatically by the committed EF Core
migrations on startup. Swagger UI is available in the Development environment
at `/swagger`.

## Tests

Integration tests live under `tests/` and exercise the API over HTTP. A real
PostgreSQL instance is started by Testcontainers, so Docker must be running.

| Project | Purpose |
| --- | --- |
| `Tests.Common` | Web application factory, database container and base test class |
| `Tests.Data` | Reusable domain objects for arrange steps |
| `Api.Tests.Integration` | xUnit tests for the HTTP endpoints |

```bash
dotnet test
```

`IntegrationTestWebFactory` replaces the registered `DbContext` with one that
points at the container and applies the migrations before the tests run. It
also replaces the real notification service and file storage with in-memory
test doubles, so tests never send notifications or write uploads to disk.
`Program` is declared as `public partial` so `WebApplicationFactory<Program>`
can boot the API, and `appsettings.Test.json` supplies the test connection
string. Each test class seeds data in `InitializeAsync` and removes it in
`DisposeAsync`.
