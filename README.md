# Survey Says

Survey Says is an ASP.NET Core MVC survey guessing game. Players answer approved questions. Administrators moderate those questions and group the stored answers into categories. Players then guess the most popular answers in Ordering Game or Family Feud.

The solution is `SurveySays.slnx`. The web project is `SurveySays/SurveySays.csproj` and targets .NET 10. Data lives in PostgreSQL through Entity Framework Core.

## Who uses the site

| Audience | Access |
| --- | --- |
| Visitors | Home, About, Privacy, registration, and sign-in. |
| `User` | Answer approved questions, author questions, save demographics, and play both games. |
| `Admin` | Everything a `User` can do, plus moderation, categorization, game activation, demographics tools, and the database dashboard. |

Registration and Google sign-in assign the `User` role. A new Production database gets its first `Admin` from host configuration, described below.

## How a round works

1. A signed-in player submits one free-text answer to each approved question.
2. An administrator approves questions. Stored answers are grouped into categories, with Groq proposals that an administrator reviews before they are saved.
3. An administrator activates one approved question at a time for Ordering Game or Family Feud when that question has five categorized answers.
4. Players guess the popular answers. Finished scores go to each game's leaderboard.

Ordering Game and Family Feud keep separate active questions. Activating a question for one game leaves the other game's active question unchanged.

## Features

### Public pages

- Home (`/`) describes the game loop and links signed-in players to surveys and games.
- About (`/Home/About`) covers the Green Team and each member's profile.
- Privacy (`/Home/Privacy`) is the site privacy page.

### Accounts

- ASP.NET Identity registration and login, plus Google authentication.
- Roles `Admin` and `User`. Navigation and controllers gate pages by those roles.

### Questions and answers

- Signed-in players with the `User` or `Admin` role can create questions. New questions start as drafts.
- Authors can edit their own unapproved questions, delete drafts, and submit drafts or rejected questions for approval.
- Administrators approve or reject pending questions from Moderate Questions (`/Admin/Questions`).
- Players submit one answer per approved question from Responses (`/Responses`).

### Categorization

Administrators open AI Response Categorization (`/Admin/Categorization`) for approved questions.

- Groq proposes category names from a sample of pending answers, then assigns every pending answer in batches against that frozen name list.
- Answers that fit no frozen name stay unassigned.
- The administrator can add optional instructions, add a category by hand, or reset a question's categories.
- A proposal stays in memory for review. Approving saves new categories and assignments. Discarding leaves the database unchanged. Unassigned answers stay pending after approval.

Categorization needs `Groq:ApiKey`. The host can start without that key; a categorization run then fails until the key is set.

### Games

Both games require a signed-in player and an administrator-activated question with five categorized answers. Each player gets one attempt or round per question.

**Ordering Game** (`/OrderingGame`)

- Rank the top five categorized answers from most popular to fifth most popular.
- The score is how many ranks match, from 0 to 5.
- `/OrderingGame/Leaderboard` ranks players by total score.

**Family Feud** (`/FamilyFeud`)

- Guess the top five answers. A match reveals that answer and awards points equal to how many stored responses belong to it.
- Three misses lose the round. Revealing all five answers wins it.
- `/FamilyFeud/Leaderboard` lists finished rounds only.

Administrators activate or deactivate Ordering Game at `/Admin/OrderingGame` and Family Feud at `/FamilyFeud/Manage`.

### Demographics

- Signed-in players view and edit their own demographic record at `/Demographics`. Administrators can open another user's record.
- Administrators use Demographic Insights (`/DemographicInsights`) to filter records and chart them.
- The Demographic Explorer API under `api/v1/demographic-explorer` is admin-only and suppresses groups smaller than five.
- Administrators can import demographic JSON at `/DemographicImport`. Rows match Identity users by email.

### Administration and reference pages

- Database Dashboard (`/Admin/DatabaseDashboard`) lists users and roles. In Development it can recreate and reseed the database.
- Signed-in users can open the Web Encyclopedia pages from the navbar. The CSS and Layout article links to Spin and Spell style examples.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL
- A Google OAuth client ID and secret, because the host requires those keys at startup
- A Groq API key when you want administrators to run categorization
- The ASP.NET Core HTTPS development certificate for local HTTPS (`dotnet dev-certs https`)

## Configuration

Keep secrets in user secrets or the host environment. `SurveySays/appsettings.json` holds logging and `AllowedHosts` only. Do not commit connection strings, API keys, client secrets, or `appsettings.Production.json`.

Name these keys. Supply values yourself.

| Key | Environment variable | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | PostgreSQL connection string. Required at startup. |
| `Authentication:Google:ClientId` | `Authentication__Google__ClientId` | Google OAuth client ID. Required at startup. |
| `Authentication:Google:ClientSecret` | `Authentication__Google__ClientSecret` | Google OAuth client secret. Required at startup. |
| `Groq:ApiKey` | `Groq__ApiKey` | Groq API key for categorization. |
| `AllowedHosts` | `AllowedHosts` | Host filtering. Set the public hostname on a web launch. |
| `ForwardedHeaders:KnownProxies` | `ForwardedHeaders__KnownProxies` | Proxy IP addresses allowed to send forwarded headers. An empty value trusts no proxy. |
| `FirstAdmin:Email` | `FirstAdmin__Email` | Email of the first Production Admin, used when no Admin exists yet. |
| `FirstAdmin:Password` | `FirstAdmin__Password` | Password used only when that email is not already registered. |

Local user secrets, from the repository root:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<postgresql-connection-string>" --project SurveySays
dotnet user-secrets set "Authentication:Google:ClientId" "<google-client-id>" --project SurveySays
dotnet user-secrets set "Authentication:Google:ClientSecret" "<google-client-secret>" --project SurveySays
dotnet user-secrets set "Groq:ApiKey" "<groq-api-key>" --project SurveySays
```

`SurveySays/appsettings.Production.example.json` is a placeholder template. Copy it to a local untracked file only when you need that shape, then replace every placeholder. Do not check in the filled file.

## Launch locally

From the repository root:

```bash
dotnet build SurveySays/SurveySays.csproj
dotnet run --project SurveySays/SurveySays.csproj --launch-profile https
```

The HTTPS profile sets `ASPNETCORE_ENVIRONMENT=Development` and listens on `https://localhost:7070`. Startup applies Entity Framework migrations and creates the `Admin` and `User` roles.

Development also seeds demo users and, when the questions table is empty, seed questions and answers from `SurveySays/Data/StartupSeeding.json`. Leave Development off on a public host.

VS Code tasks `Build SurveySays` and `Watch SurveySays` in `.vscode/tasks.json` wrap the same project. Watch runs `dotnet watch` with the HTTPS profile.

In Development, OpenAPI is mapped and Swagger UI is available for the Charting API.

## Tests

```bash
dotnet test SurveySays.slnx
```

Host tests use in-memory SQLite and do not need PostgreSQL.

## Production host

A web launch must set:

- `ASPNETCORE_ENVIRONMENT=Production`
- `AllowedHosts` to the public hostname
- Secrets in the host environment, using the keys in the table above

Development enables demo user seeding and the admin database-recreate action. Keep those off a public host.

Forwarded headers run before HSTS and trust only addresses listed in `ForwardedHeaders:KnownProxies` (`ForwardedHeaders__KnownProxies`). Set that to the reverse proxy or load balancer address.

When no Admin exists, set `FirstAdmin__Email`. If that email is not already registered, also set `FirstAdmin__Password`. Do not put a production admin password in the repository. Registration and Google sign-in still assign the `User` role.

## Project layout

| Path | Contents |
| --- | --- |
| `SurveySays/Program.cs` | Host setup, Identity, Google authentication, and the request pipeline. |
| `SurveySays/Controllers/` | MVC pages for home, questions, responses, games, demographics, encyclopedia, and admin tools. |
| `SurveySays/Api/` | Admin Demographic Explorer JSON API. |
| `SurveySays/Services/` | Groq categorization, including two-phase sample and batch rules. |
| `SurveySays/Data/` | Database context, Identity user, first-admin bootstrap, and seeding. |
| `SurveySays/Views/` | Razor pages for each controller action. |
| `SurveySays/Areas/Identity/` | ASP.NET Identity UI. |
| `SurveySays.Tests/` | xUnit tests for the host, games, security launch, and categorization. |
| `Agents.md` | Repository layout and coding rules for this project. |

## Authors

Seth Morgan and Kenzie Smith.
