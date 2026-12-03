# SurveySays

SurveySays is an ASP.NET Core MVC web app. Signed-in users write survey questions and answer approved questions. Administrators moderate questions, categorize free-form answers with Groq, and activate one question for an ordering game where players rank the top categories. The app also stores demographics, has an admin demographic explorer API, and includes a signed-in encyclopedia of short web-development pages.

Authors: Seth Morgan and Kenzie Smith.

## Requirements

- .NET 10 SDK. The web project targets `net10.0` (`SurveySays/SurveySays.csproj`).
- PostgreSQL. The app uses `Npgsql.EntityFrameworkCore.PostgreSQL` and `UseNpgsql`.
- A Google OAuth client. `Program.cs` reads `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` and throws on startup if either is missing.

There is one project and no solution file. There is no test project.

## Configuration

Committed `SurveySays/appsettings.json` contains logging levels and `AllowedHosts` only. Secrets are not stored there.

`Program.cs` does not load a `.env` file. Set the keys with environment variables or with `dotnet user-secrets` from this repository. `.env.example` lists the environment-variable names and placeholder values.

| Configuration key | Environment variable | When it is required |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Startup. The Npgsql connection string. |
| `Authentication:Google:ClientId` | `Authentication__Google__ClientId` | Startup. |
| `Authentication:Google:ClientSecret` | `Authentication__Google__ClientSecret` | Startup. |
| `Groq:ApiKey` | `Groq__ApiKey` | Only when an admin runs AI categorization. |

User-secret examples (values are placeholders):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=surveysays;Username=postgres;Password=YOUR_PASSWORD" --project SurveySays/SurveySays.csproj
dotnet user-secrets set "Authentication:Google:ClientId" "YOUR_GOOGLE_CLIENT_ID" --project SurveySays/SurveySays.csproj
dotnet user-secrets set "Authentication:Google:ClientSecret" "YOUR_GOOGLE_CLIENT_SECRET" --project SurveySays/SurveySays.csproj
dotnet user-secrets set "Groq:ApiKey" "YOUR_GROQ_API_KEY" --project SurveySays/SurveySays.csproj
```

The `https` launch profile in `SurveySays/Properties/launchSettings.json` listens on `https://localhost:7070`. For that URL, the Google client's authorized redirect URI is `https://localhost:7070/signin-google`.

Do not commit `.env` or `appsettings.*.json` files that hold secrets. `appsettings.json` and an optional `appsettings.Example.json` are the exceptions in `.gitignore`.

## Run

PostgreSQL has to be running. The login in the connection string needs permission to create the application database. On startup, `DbInitializerAndSeeder.SeedAsync` calls `Database.MigrateAsync()`, so existing migrations in `SurveySays/Migrations` are applied before the process listens. Those migrations are `InitialSchema` and `AddOrderingGame`.

```bash
dotnet run --project SurveySays/SurveySays.csproj --launch-profile https
```

Then open `https://localhost:7070`.

Startup also creates the `Admin` and `User` roles if they are missing, and seeds accounts from `SurveySays/Data/StartupSeeding.json` when those emails are not already present. The seeder password in `DbInitializerAndSeeder` is `xyzzy123`. The seeded administrator email is `admin@surveysays.org`. Questions and responses from that file are inserted only when the corresponding tables are empty.

Password rules set in `Program.cs`: at least 8 characters, at least one digit, and no requirement for uppercase, lowercase, or a non-alphanumeric character.

Identity provides email/password accounts and Google sign-in. In Development, OpenAPI is at `/openapi/v1.json` and Swagger UI is enabled for that document (`Charting API v1`).

## Verify

Build the project:

```bash
dotnet build SurveySays/SurveySays.csproj --configuration Release
```

That is the check in `.github/workflows/ci.yml`. `dotnet test` is not part of CI because the repository has no test project. The build does not need PostgreSQL or the secret values above. Running the app does.

## Layout

- `SurveySays/Controllers` — MVC controllers. Conventional route `{controller=Home}/{action=Index}/{id?}`.
- `SurveySays/Api` — `DemographicExplorerController`, route `api/v1/demographic-explorer`, admin only.
- `SurveySays/Views` — Razor views. `Views/Shared/_Layout.cshtml` is the shared navbar, footer, and main region.
- `SurveySays/Models/DbModels` — EF entities. `SurveySays/Models/ViewModels` — page models.
- `SurveySays/Data` — `ApplicationDbContext`, `ApplicationUser`, `DbInitializerAndSeeder`, and `StartupSeeding.json`.
- `SurveySays/Services` — `IGroqCategorizationService` / `GroqCategorizationService`.
- `SurveySays/Mappings` — demographic and question mapping helpers.
- `SurveySays/Areas/Identity` — scaffolded ASP.NET Core Identity UI.
- `SurveySays/Migrations` — EF Core migrations. Edit schema by adding a migration, not by changing these files in place.
- `SurveySays/wwwroot` — static CSS, JavaScript, and vendored Bootstrap and jQuery.

## What the running app includes

- Home, About, and Privacy are anonymous. Other app pages require a signed-in user.
- Users in the `User` or `Admin` role can create and edit their questions and submit responses to approved questions.
- Admins moderate questions, run Groq categorization and confirm the proposed categories, choose the single active ordering-game question, open the database dashboard (including a database recreate action), import demographics, and view demographic insights.
- The ordering game and its leaderboard are available to `User` and `Admin`.
- Signed-in users can edit their own demographic record. Admins can open another user's record.
- The encyclopedia is a set of signed-in teaching pages (forms, request flow, auth, CSS, migrations, JavaScript, APIs, and Chart.js). The CSS page links to the Spin and Spell unstyled, styled, and responsive examples.
- The admin demographic explorer API returns grouped demographic and answer data and omits groups smaller than 5.

## License

MIT. See `LICENSE`. Copyright (c) 2026 Seth Morgan.
