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
result with `Match`, mapping the error side to a response.

## Error handling

Each aggregate has an exception hierarchy in `Application`:

| Error | Status |
| --- | --- |
| `...AlreadyExistsException` | `409 Conflict` |
| `...NotFoundException` | `404 Not Found` |
| `ExerciseGroupsNotFoundException` | `404 Not Found` with the missing ids |
| `...UnhandledException` | `500 Internal Server Error` |

`ExerciseErrorFactory` and `MuscleGroupErrorFactory` in `Api` convert those
errors into `ObjectResult`s, so controllers stay free of `try`/`catch` blocks.

## Persistence

PostgreSQL is accessed through EF Core with snake_case naming. The connection
string lives in `src/Api/appsettings.Development.json` under
`ConnectionStrings:DefaultConnection`. Migrations are applied automatically on
startup.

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

Creating or updating an exercise requires at least one existing muscle group
id. Duplicate titles and duplicate muscle group names return `409`.

## Run

```bash
dotnet run --project src/Api
```

Swagger UI is available in the Development environment at `/swagger`.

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
points at the container and applies the migrations before the tests run.
`Program` is declared as `public partial` so `WebApplicationFactory<Program>`
can boot the API, and `appsettings.Test.json` supplies the test connection
string.
