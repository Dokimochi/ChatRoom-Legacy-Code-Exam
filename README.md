# ChatRoom Legacy Code Exam

Solution for the Software Engineering exam on maintaining legacy code. The
supplied ChatRoom ASP.NET Core application has been upgraded to **.NET 10 LTS**,
refactored to a service layer with asynchronous database access, covered with
automated tests and extended with room membership management.

| | |
| --- | --- |
| Student | Miro Genov |
| Class | _add your class here_ |

The original exam instructions are in
[docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx).

## Requirements

- **.NET 10 SDK** (10.0.100 or newer). `global.json` requires SDK 10.0.100 and
  rolls forward to newer 10.0 feature bands; the solution was verified with SDK
  10.0.401.
- An IDE that supports .NET 10 (Visual Studio 2026, JetBrains Rider or VS Code
  with C# Dev Kit), or just the .NET CLI.
- **SQL Server Express LocalDB** to run the web application (installed with
  Visual Studio's "Data storage and processing" workload or with SQL Server
  Express). The tests do **not** need SQL Server.

## Local database setup

The web application uses the connection string from
`ChatRoom.WebApp/appsettings.json`:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

1. Check that LocalDB is available: `sqllocaldb info` should list
   `MSSQLLocalDB` (start it with `sqllocaldb start MSSQLLocalDB` if needed).
2. Run the application. The `ChatRoom` database is created and seeded
   automatically on the first request (`Database.EnsureCreated()` in
   `ApplicationDbContext`), so no migrations have to be applied.
3. To use another SQL Server instance, override the connection string without
   committing it, for example with user secrets:

   ```text
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection string>" --project ChatRoom.WebApp
   ```

   or with the environment variable `ConnectionStrings__DefaultConnection`.
4. To start over with fresh seed data, drop the database:
   `sqlcmd -S "(localdb)\mssqllocaldb" -Q "DROP DATABASE ChatRoom"`.

## Build, test and run

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The application listens on `https://localhost:13369` and
`http://localhost:13370`. If the browser does not trust the HTTPS certificate,
trust the ASP.NET Core development certificate once with
`dotnet dev-certs https --trust`.

The seed contains these demonstration accounts (username = password):

| Username | Password | Owns |
| --- | --- | --- |
| guest | guest | Our Journey to London |
| guest2 | guest2 | Informatics University Group |
| maria | maria | – |

## Project structure

| Project | Responsibility |
| --- | --- |
| `ChatRoom.Data` | Entities, `ApplicationDbContext` and seed data |
| `ChatRoom.Services` | Service contracts, implementations and service models |
| `ChatRoom.WebApp` | MVC controllers, views and Identity pages |
| `ChatRoom.Tests.Common` | `TestDb` – seeded EF Core InMemory database for tests |
| `ChatRoom.Tests` | NUnit tests for the services |

## Summary of changes

### Upgrade to .NET 10 LTS

- All five projects target `net10.0` instead of `net6.0`; `global.json` pins
  the SDK band.
- NuGet packages were updated to stable versions compatible with .NET 10, and
  Entity Framework Core, SQL Server, InMemory and Identity packages are aligned
  on the same version:

  | Package | Before | After |
  | --- | --- | --- |
  | Microsoft.EntityFrameworkCore | 6.0.11 | 10.0.15 |
  | Microsoft.EntityFrameworkCore.SqlServer | 6.0.11 | 10.0.15 |
  | Microsoft.EntityFrameworkCore.InMemory | 7.0.0 | 10.0.15 |
  | Microsoft.EntityFrameworkCore.Tools | 6.0.11 | 10.0.15 |
  | Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | 10.0.15 |
  | Microsoft.AspNetCore.Identity.UI | 6.0.11 | 10.0.15 |
  | Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.15 |
  | Microsoft.NET.Test.Sdk | 17.1.0 | 18.12.0 |
  | NUnit | 3.13.3 | 4.6.1 |
  | NUnit3TestAdapter | 4.2.1 | 6.3.1 |
  | NUnit.Analyzers | 3.3.0 | 4.15.0 |
  | coverlet.collector | 3.1.2 | 10.1.1 |

- Removed packages:
  - `Microsoft.AspNetCore.Identity` 2.2.0 – an obsolete ASP.NET Core 2.2
    package that conflicted with the current Identity packages; the Identity
    types now come from `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
  - `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` – never enabled in
    `Program.cs` (Hot Reload covers editing views during development).
  - `Microsoft.VisualStudio.Web.CodeGeneration.Design` – a design-time
    scaffolding package that is not needed to build or run the application.
  - `Moq` – not used by any test.
- Adapted code: removed a stale `using` that only compiled through the removed
  packages, disposed the test `DbContext` in a `[TearDown]` method (required by
  NUnit.Analyzers 4) and fixed nullable warnings. The solution builds with
  0 warnings and 0 errors.

### Service layer and asynchronous database access

- The view and form models moved from `ChatRoom.WebApp/Models` to
  `ChatRoom.Services/Models` (`ChatRoom`, `Home`, `Message` and `User`
  namespaces). Views use a small `UserModel` instead of the `ChatUser` entity.
- Business logic and database access moved from the controllers into the
  services:
  - `IChatService` – room existence and membership checks, room lookup, room
    details, create, edit and delete.
  - `IHomeService` – the rooms of the current user.
  - `IMessageService` – saving a message.
  - `IUserService` – users to add/remove and membership changes.
- Services are registered as scoped dependencies in `Program.cs`. Controllers
  depend only on the service interfaces; they keep request handling, model
  validation, authorization responses (404/401) and redirects.
- Every database operation is asynchronous (`AnyAsync`, `FindAsync`,
  `FirstOrDefaultAsync`, `ToListAsync`, `SaveChangesAsync`, ...) and is awaited
  through the services and controller actions. No `Task.Run`, `.Result` or
  `.Wait()` is used in the application code.
- Small robustness fixes while preserving behaviour:
  - a new room and its owner membership are saved in one `SaveChanges` call;
  - posting a message checks that the room exists and that the user is a
    member (before, an invalid room id caused a database error);
  - messages are shown in the order they were written and members
    alphabetically;
  - room details and room deletion load messages and members with split
    queries;
  - all MVC POST requests validate the antiforgery token that the forms
    already contain.

### Room membership management

- The **Add** and **Remove** buttons on the room page are shown to the owner
  only and lead to the `AddUser` and `RemoveUser` pages.
- **Add User** lists only users who are not members of the room yet.
  **Remove User** lists the members of the room except the owner (the owner
  cannot remove themselves, otherwise they would lose access to their room).
- `UserService` enforces the rules on the server: the room and the selected
  user must exist and only the room owner may change its members. Duplicate
  additions are rejected, and the composite key of `ChatRoomUser` also
  prevents duplicates in the database.
- After a successful change the user is redirected to the room page with the
  up-to-date member list. A missing room or user returns 404, a non-owner gets
  401, and duplicate or otherwise invalid requests show a message on the form
  without changing any data.

### Automated tests

`ChatRoom.Tests` contains 30 NUnit tests. They inherit from `UnitTestsBase`,
use the seeded InMemory database from `TestDb` (a new database per test), await
the service calls and verify returned data and persisted changes through a
fresh `DbContext`.

| Test class | Covers |
| --- | --- |
| `ChatServiceTests` (11) | room details, lookup, existence and membership checks, create, edit, delete, missing rooms |
| `HomeServiceTests` (3) | rooms of a user, user without rooms, only joined rooms |
| `MessageServiceTests` (2) | saving one and several messages |
| `UserServiceTests` (14) | users to add/remove, successful add/remove, duplicate add, missing room or user, non-owner requests, removing the owner or a non-member |

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. The exam starter repository is
<https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam>. Existing third-party
license files are retained in `ChatRoom.WebApp/wwwroot/lib`.
