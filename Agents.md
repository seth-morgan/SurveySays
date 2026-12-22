# Agent instructions

Survey Says is an ASP.NET Core MVC game. Players answer questions, admins moderate those questions, and players then order the top answers. Follow the layout and patterns already in this repository, and write new code so it stays small, named, and safe to change.

When a file you are editing already departs from a rule below, keep that file consistent with itself. Apply these rules to every new file and to any behavior you add.

## Repository layout

The solution is `SurveySays.slnx`. The only project is `SurveySays/SurveySays.csproj`, targeting `net10.0` with nullable reference types and implicit usings enabled.

| Path | What belongs there |
| --- | --- |
| `SurveySays/Program.cs` | Host setup, dependency registration, middleware, and endpoint mapping. |
| `SurveySays/Controllers/` | MVC controllers. One controller per feature, actions return views or redirects. |
| `SurveySays/Api/` | JSON API controllers (`ControllerBase`), versioned under `api/v1/...`. |
| `SurveySays/Models/DbModels/` | Entity types persisted by Entity Framework. |
| `SurveySays/Models/ViewModels/` | Types bound to views and forms. Do not expose entities directly to forms. |
| `SurveySays/Mappings/` | Extension methods that convert between entities and view models. |
| `SurveySays/Data/` | `ApplicationDbContext`, `ApplicationUser`, and `DbInitializerAndSeeder`. |
| `SurveySays/Data/StartupSeeding.json` | Seed data copied to the build output. |
| `SurveySays/Migrations/` | EF Core migrations. Generate them; do not hand-write schema changes. |
| `SurveySays/Services/` | External integrations. Register implementations in `Program.cs`. |
| `SurveySays/Views/{Controller}/` | Razor views. One view per action, named after the action. |
| `SurveySays/Views/Shared/` | `_Layout.cshtml`, partials, and the error view. |
| `SurveySays/Areas/Identity/` | Scaffolded ASP.NET Identity UI. Extend it; do not replace the scaffold. |
| `SurveySays/wwwroot/css/site.css` | Shared styles. |
| `SurveySays/wwwroot/js/` | Page scripts. |
| `SurveySays/wwwroot/images/` | Static images. |
| `SurveySays/wwwroot/lib/` | Vendor libraries (Bootstrap, jQuery). Do not edit these files. |
| `SurveySays/Views/**/*.cshtml.css` | Styles scoped to a single view. |

`Views/_ViewStart.cshtml` sets `Layout = "_Layout"`. `Views/_ViewImports.cshtml` imports `SurveySays.Models.ViewModels` and the MVC tag helpers.

## Clean code

- Give types, methods, and variables names that say what they hold. Match existing domain words: Question, Response, Demographic, CanonicalCategory, OrderingGame.
- Keep each type in its own file, and name the file after the type.
- Keep methods short. A controller action should authorize, validate, call a mapping or service, save, and return. Put conversion in `Mappings/` and outbound HTTP in `Services/`.
- Prefer one reason for a type to change. Do not add persistence, Groq calls, and HTML shaping to the same new class.
- Duplicate a few lines only when extracting them would hide the flow. Shared conversion belongs in an extension method, as `QuestionMappings` and `DemographicMappings` already do.
- Use async methods for database and HTTP work, and pass `CancellationToken` through when the caller has one.
- Enable the compiler to help: this project has nullable reference types on. Do not silence warnings with `!` unless the value is truly initialized by the framework (navigation properties on entities already use `null!`).
- Validate input with data annotations and `ModelState.IsValid`. Return the same view with the posted model when validation fails.
- Trim user text at the mapping boundary, the way `QuestionMappings` trims prompts.
- Store instants as UTC (`CreatedAtUtc`, `UpdatedAtUtc`, `ReviewedAtUtc`).
- Do not leave unused usings, unused locals, or commented-out code.
- Comment why a constraint exists (a role check, a privacy floor, a unique index). Do not comment what a well-named line already says. Public controller actions and mapping methods in this repo use `///` summaries; add those on new public members.

## C# style

- Indent with four spaces. Use Allman braces (opening brace on its own line).
- Application code uses file-scoped namespaces that match the folder: `namespace SurveySays.Controllers;`. Scaffolded Identity page models use block namespaces; leave that style when you edit those files.
- New entity and enum types go in `SurveySays.Models.DbModels`, even where an older file omitted a namespace.
- Private fields in controllers are camelCase (`dbContext`, `userManager`). Private fields in services may use a leading underscore (`_httpClient`). Match the file you are in.
- Constructor-inject dependencies. Do not new up `HttpClient` or `ApplicationDbContext`.
- Read-only queries use `AsNoTracking()`.
- POST actions that change data take `[ValidateAntiForgeryToken]`.
- Role names are `"Admin"` and `"User"`. Authorize at the controller or action with `[Authorize]` / `[Authorize(Roles = "...")]`. Home and encyclopedia pages that are public use `[AllowAnonymous]`. Return `Forbid()`, `Challenge()`, `Unauthorized()`, or `NotFound()` instead of rendering another user's data.
- Users may edit only their own unapproved questions. Admins may moderate. Keep that split when you add question or response actions.
- The demographic explorer API is admin-only and refuses groups smaller than its minimum group size. Keep that privacy floor on any new aggregate endpoint.
- Register new services next to the existing `AddDbContext`, Identity, and `AddHttpClient` calls in `Program.cs`. Development-only middleware (OpenAPI, Swagger UI) stays inside `IsDevelopment()`.

## Razor, CSS, and JavaScript

- Set `ViewData["Title"]` in every view.
- Use tag helpers (`asp-action`, `asp-controller`, `asp-for`, `asp-validation-for`) and `asp-validation-summary`.
- Forms that need client validation include `@section Scripts { <partial name="_ValidationScriptsPartial" /> }`.
- Navigation lives in `Views/Shared/_Layout.cshtml`. Gate new links with the same `User.IsInRole` checks the navbar already uses.
- Put shared rules in `wwwroot/css/site.css`. Put rules that apply to one view in a sibling `.cshtml.css` file. The layout already loads `~/SurveySays.styles.css`.
- Use the existing CSS variables (`--bg-color`, `--text-color`, `--border-color`) and Bootstrap utility classes. Do not add a second CSS framework.
- Put page scripts in `wwwroot/js/` and keep them scoped to the elements on that page, as `ordering-game.js` does. Reference them from the view; do not grow `site.js` into a catch-all.
- Do not edit files under `wwwroot/lib/`.

## Data and configuration

- PostgreSQL is accessed through `ApplicationDbContext` and Npgsql. Connection string key: `ConnectionStrings:DefaultConnection`.
- Google authentication keys are `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret`. The Groq key is `Groq:ApiKey`.
- Keep secrets in user secrets or the host environment. `appsettings.json` holds logging and `AllowedHosts` only. Do not commit connection strings, API keys, or client secrets.
- A web launch must set `ASPNETCORE_ENVIRONMENT=Production`, a real `AllowedHosts` value, and secrets in the host environment. Development enables demo user seeding and database recreate.
- Forwarded headers run before HSTS and trust only `ForwardedHeaders:KnownProxies` (`ForwardedHeaders__KnownProxies`). Document that setting for any reverse proxy or load balancer.
- Schema changes go through EF Core migrations (`dotnet ef migrations add <Name> --project SurveySays`). Do not edit `ApplicationDbContextModelSnapshot.cs` by hand.
- Startup calls `DbInitializerAndSeeder.SeedAsync`, which runs `Database.MigrateAsync()` and ensures the `Admin` and `User` roles. Demo user seeding runs only in Development. Question and answer seed data stay in `Data/StartupSeeding.json`. `RecreateAndSeedAsync` deletes the database. Do not call it from the normal startup path, and keep the admin recreate action on development hosts.
- A new Production database gets its first Admin from `FirstAdmin__Email`, plus `FirstAdmin__Password` when that email is not already registered. Do not check in a production password. Registration stays User.
- Do not commit `appsettings.Production.json` or database dumps. Put placeholders only in `appsettings.Production.example.json`.
- Unique indexes already exist for one response per user per question, one category name per question, and one category assignment per response. Preserve those invariants.

## Build and run

Requires the .NET 10 SDK.

```bash
dotnet build SurveySays/SurveySays.csproj
dotnet run --project SurveySays/SurveySays.csproj --launch-profile https
```

The HTTPS profile listens on `https://localhost:7070`. VS Code tasks `Build SurveySays` and `Watch SurveySays` in `.vscode/tasks.json` wrap the same commands.

There is no test project. When you add behavior that can break, add a focused test project rather than leaving the change unverified. Do not weaken nullable checking or authorization to make a change compile.

## Leave in place

- Identity scaffold under `Areas/Identity/`.
- Vendor assets under `wwwroot/lib/`.
- Generated migration files, except by adding a new migration.
- Seed passwords and emails already checked in under `Data/`; do not copy that password into new configuration files.

## Cursor Cloud specific instructions

Cloud agents run on an Ubuntu VM. `.cursor/environment.json` installs the .NET 10 SDK and PostgreSQL, builds and tests the solution, then starts Postgres and the site.

- Build and test with `dotnet test SurveySays.slnx`. Host tests use in-memory SQLite and do not need PostgreSQL.
- The playable site is `https://localhost:7070`. If it is not already running, use `bash .cursor/cloud-run.sh`.
- PostgreSQL lives on the VM at `127.0.0.1:5432`. Do not point the connection string at a developer laptop.
- Local User Secrets are not available here. Nested config uses `__` in environment variables:
  - `ConnectionStrings__DefaultConnection`
  - `Authentication__Google__ClientId`
  - `Authentication__Google__ClientSecret`
  - `Groq__ApiKey`
  - `AllowedHosts`
  - `ForwardedHeaders__KnownProxies`
  - `FirstAdmin__Email`
  - `FirstAdmin__Password`
- If those values are missing, `.cursor/cloud-run.sh` supplies a VM-only database connection and placeholder Google keys so the host can start. Google sign-in and Groq categorization still need the real values from the Cloud Agents secrets dashboard.
- Do not commit connection strings, API keys, or client secrets. Do not copy seed passwords into new configuration files.
