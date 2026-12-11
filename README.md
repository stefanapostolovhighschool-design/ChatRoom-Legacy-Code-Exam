# ChatRoom Legacy Code Exam – Solution

**Student:** _<Име и фамилия>_  
**Class:** _<Клас>_

## Requirements

- **.NET 10 SDK** (10.0.100 or newer; built and tested with 10.0.401). `global.json` requires at least SDK 10.0.100 and also accepts newer SDKs.
- SQL Server Express **LocalDB** (`(localdb)\mssqllocaldb`) for the web application. Tests need no SQL Server.

## Local database setup

The connection string is in `ChatRoom.WebApp/appsettings.json`:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

The database is created and seeded automatically on first start (`EnsureCreated`), no migrations are needed.
To use another SQL Server instance, override the connection string without editing the file, e.g.

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=.;Database=ChatRoom;Trusted_Connection=True;TrustServerCertificate=True"
```

The entity model and the user secrets id are unchanged, so an existing `ChatRoom` database created by the .NET 6 version
keeps working (`EnsureCreated` does not touch an existing database). If you get schema errors, drop it and it will be recreated.

## Build, test and run

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The app listens on `https://localhost:13369` and `http://localhost:13370`. Demo accounts: `guest/guest`, `guest2/guest2`, `maria/maria`.

## Summary of changes

### Upgrade to .NET 10 LTS
- All five projects: `net6.0` → `net10.0`.
- EF Core, SqlServer, InMemory, Tools, Identity.EntityFrameworkCore, Identity.UI and Diagnostics.EntityFrameworkCore aligned to **10.0.16**
  (previously a mix of 6.0.11 and InMemory 7.0.0). Version 11.x was deliberately not used – it targets .NET 11.
- Removed obsolete/unneeded packages: `Microsoft.AspNetCore.Identity` 2.2.0 (part of the shared framework),
  `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation` (obsolete in .NET 10, never used),
  `Microsoft.VisualStudio.Web.CodeGeneration.Design` (scaffolding only) and the unused `Moq`.
  Removed a stale `using Microsoft.AspNetCore.Razor.Language.Intermediate` that only compiled because of RuntimeCompilation.
- Tests: Microsoft.NET.Test.Sdk 18.13.0, NUnit 4.6.1, NUnit3TestAdapter 6.4.0, NUnit.Analyzers 4.15.0, coverlet.collector 6.0.4.

### Service layer
- `ChatService`, `HomeService`, `MessageService`, `UserService` with their interfaces in `ChatRoom.Services`,
  registered in DI (`Program.cs`). Controllers depend only on the interfaces and no longer use `ApplicationDbContext`.
- Service models moved to `ChatRoom.Services.Models.{ChatRoom,Message,Home}`; form models with validation stay in the web app.
  Views get a `UserModel` (id + username) instead of the `ChatUser` entity.
- All database work is asynchronous (`ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`, …) and awaited through
  services and controller actions – no `Task.Run`, `.Result` or `.Wait()`.
- The "room exists and current user is the owner" check lives in one helper (`GetOwnedRoomAsync`) in `ChatRoomController`;
  membership changes repeat the check inside `UserService`, so the rule is enforced even if a service is called directly.
- Fixed: the room details query called `dbContext.Users.Find` inside a LINQ projection; creating a room now saves the
  room and the owner's membership in one `SaveChanges`; deleting a room loads its members and messages so the cascade
  also works with the InMemory provider.

### Room membership management
- Add User lists users who are not members; Remove User lists members except the owner (the owner cannot remove themself).
- AddUser/RemoveUser POST check on the server that the room exists, the current user owns it, and the selected user exists;
  duplicates and non-members are rejected without changing data. On success the user is redirected to the room details with
  the updated member list. New view `RemoveUser.cshtml`.

### Other fixes
- Global `AutoValidateAntiforgeryToken` for MVC POST actions (all forms already emit the token).
- Posting a message now requires the room to exist and the user to be a member.
- Added the missing `Error400` page; Details page script no longer fails when a room has no messages.
- `TestDb` no longer blocks on `UserManager.CreateAsync(...).Wait()`; it uses a GUID database name; `UnitTestsBase` disposes the context.

### Tests
59 NUnit tests.

**Service tests** (`*ServiceTests.cs`, 25 tests) – over the InMemory database (`UnitTestsBase` + `TestDb`) covering room details, creation, editing, deletion,
a user's rooms, message creation, add/remove candidate lists, successful add/remove, duplicate adds, invalid room/user and
non-owner attempts. Persisted changes are verified through a fresh `DbContext`.

**Controller tests** (`Controllers/*ControllerTests.cs`, 23 tests) – the controllers are tested in isolation from the database
with hand-written stubs of the service interfaces (`Stubs/`), as in the course demo. They check authorization (owner/member),
404/401 handling, validation, and how membership results are mapped to redirects and error messages.

**Validation boundary tests** (`ModelValidationTests.cs`, 11 tests) – room name and message length limits (null, empty, min−1, min, max, max+1).

### Commit history
The work is split into commits that follow the course steps: upgrade and build → test infrastructure → service layer and
membership feature → service tests → controller tests with stubs → documentation.

---

## Original starter README

Starter project for a Software Engineering exam on maintaining legacy code.
The source is taken from the supplied SoftUni exam skeleton. This repository
contains the starting point, not a completed solution.

Read the [exam instructions](docs/05.Working-with-Legacy-Code-Exam.docx).

## Get your own working copy

1. Fork [this repository](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)
   to your GitHub account.
2. Clone your fork to your computer and open `ChatRoom.sln`.
3. Keep your changes in your own repository and submit its GitHub URL.

## Starting point and environment

- The five projects currently target **.NET 6**. Upgrading all of them to
  **.NET 10 LTS** is part of the exam and has not been done for you.
- Install the .NET 10 SDK and an IDE that supports it, or use the .NET CLI.
- The web application uses SQL Server. Its default connection string targets
  SQL Server Express LocalDB on Windows; configure a local SQL Server instance
  if you use a different environment.
- Tests have an Entity Framework Core InMemory setup in
  `ChatRoom.Tests.Common`. They must not require a running SQL Server instance.
- Service interfaces, service implementations and test bodies are incomplete.
  Some service files refer to model namespaces that are not yet present.
  Completing the model organization, project references and namespaces is
  part of extracting the service layer.
- The initial Entity Framework Core package versions are inconsistent between
  projects. Align compatible versions during the upgrade.
- Make database operations asynchronous where appropriate and complete the
  room-owner functionality for adding and removing members.

After completing the required upgrade and project changes, verify from the
solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Use the development URL printed by the application. The supplied launch
profile uses `https://localhost:13369` and `http://localhost:13370`.

## Application overview

ChatRoom provides registration, login, chat rooms, room membership and messages.
The existing controllers contain database operations and business logic that
must be extracted into services. The exam also requires completing room-owner
actions for adding and removing members.

The supplied seed contains these demonstration accounts, with the username
also used as the password:

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Submission

Submit the URL of your own GitHub repository containing the complete solution,
implemented tests and updated README. Include your name and class, required
SDK version, local database setup, run/test instructions and a short description
of your changes in the README. Ensure the teacher can access the repository.

Do not commit build outputs, IDE caches, database files or personal credentials.
Passing empty test methods does not meet the testing requirement.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
