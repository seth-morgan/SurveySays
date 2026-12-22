# Family Feud implementation plan

Add a Family Feud round that reuses the Ordering Game's flow: one admin-activated approved question, a top-five board counted from `ResponseCategoryAssignment`, one round per player per question, and server-side scoring. Players guess in the browser; the server decides matches, duplicates, strikes, and completion.

## What to reuse

`OrderingGameController.Index` and `Submit` already define the player flow to copy. The current user comes from `UserManager<ApplicationUser>.GetUserId`. The active question is the single `Question` with a boolean flag. A missing user returns `Unauthorized()`. A missing or ineligible question renders an unavailable state. One existing row per player and question is enforced by a unique index and checked again before insert. Reads use `AsNoTracking()`.

`GetTopFiveCategoriesAsync` in `OrderingGameController` and `AdminController` is the board query. It groups `ResponseCategoryAssignment` by `CanonicalCategoryId` and `CanonicalCategory.Name` for `Response.QuestionId`, orders by response count descending then category id, and takes five. A question is eligible only when that query returns five rows and `Question.Status` is `Approved`. Family Feud uses that same query. Point value is the response count. Do not add a points column to `CanonicalCategory`.

`OrderingGameAttempt` is the persistence pattern. It stores `int[]` snapshots, a score, a UTC timestamp, and a unique `(PlayerId, QuestionId)` index. `ApplicationDbContext` configures the player foreign key to `ApplicationUser` with cascade delete. The `AddOrderingGame` migration also cascades from `Questions`. Copy that, including `integer[]` columns. `Question` stays in the global namespace; add the new flag in place and do not move the class into `SurveySays.Models.DbModels`.

Admin curation copies `AdminController.OrderingGame`, `ActivateOrderingGame`, and `DeactivateOrderingGame`: list the active round, list eligible questions, clear every other active flag, then set the chosen question. `Views/Admin/OrderingGame.cshtml` and `wwwroot/js/admin-ordering-game.js` are the markup and filter/preview behavior to copy. `Views/OrderingGame/Leaderboard.cshtml` and `LeaderboardEntryViewModel` are the leaderboard. Reuse that view model; do not add another.

`OrderingGameController.Submit` is the guess flow to copy: `[HttpPost]`, `[ValidateAntiForgeryToken]`, `TempData`, and `RedirectToAction(nameof(Index))`. A Family Feud guess is the same kind of action as locking in a ranking. Do not add a Family Feud JSON endpoint or a page script that posts guesses. `fetch` stays on the demographic chart page, where it reads JSON and does not save gameplay.

`Views/OrderingGame/Index.cshtml` is the page structure: `ViewData["Title"]`, Bootstrap cards, and `TempData["Error"]` / `TempData["Success"]` alerts. `wwwroot/js/ordering-game.js` only reorders rows before that page's one submit. The Family Feud play page does not load a guess script. Scoped rules go in a sibling `.cshtml.css` file and use `--bg-color`, `--text-color`, and `--border-color` from `wwwroot/css/site.css`. The navbar in `Views/Shared/_Layout.cshtml` shows Ordering Game to `Admin` or `User`, and admin links only to `Admin`.

Do not extract a shared service from the two existing top-five queries, add a guess table, add a fuzzy matcher, register a new DI service, edit `wwwroot/lib/`, edit Identity, or change Ordering Game, categorization, or seed data. `DbInitializerAndSeeder.RecreateAndSeedAsync` deletes the database and must not be called.

## New files

| File | Why it exists |
| --- | --- |
| `SurveySays/Models/FamilyFeudRules.cs` | Pure match, duplicate, strike, and score rules. Not registered in DI. Keeps the controller to load, call, and save, and gives unit tests a seam with no database. Related result types live in this file, as `OrderingGameViewModel.cs` groups its related types. |
| `SurveySays/Models/DbModels/FamilyFeudRound.cs` | The one new table. Holds the snapshotted board and the mutable round. `FamilyFeudRoundStatus` is the enum defined in `FamilyFeudRules.cs`. |
| `SurveySays/Models/ViewModels/FamilyFeudViewModel.cs` | Play-page model. The Ordering Game view model has no strikes, hidden slots, or round id. |
| `SurveySays/Controllers/FamilyFeudController.cs` | Player and admin MVC actions, including `Guess`. Admin actions stay on this controller so `AdminController` does not grow. |
| `SurveySays/Views/FamilyFeud/Index.cshtml` | Play page. The in-progress guess form posts to `Guess`. |
| `SurveySays/Views/FamilyFeud/Index.cshtml.css` | Scoped board, focus, and small-screen layout. |
| `SurveySays/Views/FamilyFeud/Leaderboard.cshtml` | Same leaderboard presentation as Ordering Game. |
| `SurveySays/Views/FamilyFeud/Manage.cshtml` | Admin activate and deactivate page. |
| `SurveySays/wwwroot/js/admin-family-feud.js` | Filter and top-five preview, same behavior as `admin-ordering-game.js`. |
| `SurveySays.Tests/SurveySays.Tests.csproj` | The repo has no test project. `Agents.md` requires one for behavior that can break. |
| `SurveySays.Tests/FamilyFeudRulesTests.cs` | Unit tests for matching and round transitions. |
| `SurveySays.Tests/FamilyFeudAuthorizationTests.cs` | Host tests for role and ownership. |

No new admin view model. `Manage` uses the existing `AdminOrderingGameViewModel`, `ActiveGameStatsViewModel`, `EligibleQuestionOptionViewModel`, and `CategoryCountDto`. Those types already mean "active question stats plus eligible questions with a top-five preview."

## Rules that every slice must keep

Normalize a guess by trimming it and collapsing whitespace to a single space. Compare with `StringComparison.OrdinalIgnoreCase`. Do not stem, substring-match, or score edit distance.

A guess matches an unrevealed board category when the normalized text equals that category's `CanonicalCategory.Name` or the `AnswerText` of a `Response` assigned to that category. Names and aliases are read at guess time for the snapshotted category ids. Point values stay the counts stored on the round. If several unrevealed categories match, choose the higher snapshotted point value, then the lower category id.

A duplicate is a repeated normalized miss, or a guess that matches an already revealed category's name or aliases. Duplicates do not change score or strikes. Any other non-empty guess is a miss. The third miss ends the round as lost. Revealing all five answers ends it as won. A finished round rejects further guesses. Empty input is invalid and is not a strike.

Score is the sum of snapshotted point values for revealed category ids. Maximum strikes is 3. Board size is 5. The play page omits names and point values of hidden answers.

Player ids always come from the signed-in user. A missing round is `NotFound()`. A round owned by someone else is `Forbid()`.

## Slice 1 — Rules and unit tests

Create `SurveySays/Models/FamilyFeudRules.cs` in namespace `SurveySays.Models`.

`FamilyFeudRules.BoardSize` is 5 and `MaxStrikes` is 3. `Normalize` implements the whitespace rule. `Apply` takes the snapshotted board (category id, name, points, aliases), revealed ids, normalized wrong guesses, strike count, current status, and the raw guess. It returns the outcome (`Invalid`, `Match`, `Miss`, `Duplicate`, `AlreadyComplete`), the next revealed ids, wrong guesses, strike count, score, status, matched category id, points awarded, and one announcement sentence a screen reader can read aloud.

`Apply` does not touch EF or the clock. The controller later sets `UpdatedAtUtc`, and sets `CompletedAtUtc` only when status changes to won or lost.

Create `SurveySays.Tests` as an xUnit project that references `SurveySays/SurveySays.csproj`, and add it to `SurveySays.slnx`. `FamilyFeudRulesTests` covers:

- Trim and collapsed whitespace, including blank input.
- A category-name hit with different case and spacing.
- An alias hit that awards that category's points.
- Two matching categories resolved by higher points, then lower id.
- A repeated revealed answer and a repeated miss staying duplicates.
- A miss incrementing the strike count.
- The third miss setting lost.
- The fifth reveal setting won with fewer than three strikes.
- `AlreadyComplete` leaving score and strikes unchanged.
- Score equaling only the revealed point values.

Run `dotnet test SurveySays.Tests/SurveySays.Tests.csproj`.

## Slice 2 — Schema and migration

Add `IsFamilyFeudActive` to `Question`, default false. Do not change `IsOrderingGameActive`.

Add `FamilyFeudRound` in namespace `SurveySays.Models.DbModels`:

- `Id`
- `PlayerId` (required) and `QuestionId` (required)
- `BoardCategoryIds` and `BoardPointValues` as `int[]`, same length, rank order
- `RevealedCategoryIds` as `int[]`
- `WrongGuesses` as `string[]` of normalized misses
- `Score`, the sum of snapshotted response counts, with no fixed maximum
- `StrikeCount` (`Range` 0–3)
- `Status` (`InProgress`, `Won`, `Lost`)
- `StartedAtUtc`, `UpdatedAtUtc`, and nullable `CompletedAtUtc`

Unique index on `(PlayerId, QuestionId)`. In `ApplicationDbContext`, add `DbSet<FamilyFeudRound>` and the same player cascade configuration `OrderingGameAttempt` uses. Question cascade comes from the required relationship, as it did for Ordering Game.

Generate the migration from the repo root. Do not hand-edit the snapshot.

```bash
dotnet ef migrations add AddFamilyFeud --project SurveySays
```

Startup already calls `Database.MigrateAsync()`. Confirm with `dotnet build SurveySays/SurveySays.csproj`.

## Slice 3 — Player pages

Add `SurveySays/Controllers/FamilyFeudController.cs` with `[Authorize]`, `dbContext`, and `userManager`, matching `OrderingGameController`.

`Index` loads the current user, then the question with `IsFamilyFeudActive`. With no user, return `Unauthorized()`. With no active question, render `Unavailable`. With a round for that user and question, render `InProgress` or `Completed` from the stored snapshot and revealed ids. Otherwise render `Ready` with the prompt and a start form. Do not query top five on the ready screen in a way that leaks names into the HTML.

`Start` is `[HttpPost]` with `[ValidateAntiForgeryToken]`. Re-check that the question is approved, active, and still has five categorized answers. Insert one `FamilyFeudRound` with the snapshotted ids and point values, empty reveals and misses, score 0, strikes 0, `InProgress`, and both UTC timestamps set to `DateTime.UtcNow`. On a unique-index race, redirect to `Index`. Failures use `TempData["Error"]` and redirect, as `OrderingGameController.Submit` does.

`Leaderboard` copies the Ordering Game query: group completed rounds (`Won` or `Lost` only) by `PlayerId`, sum `Score`, count rounds, take max `CompletedAtUtc`, join `ApplicationUser`, and fill `LeaderboardEntryViewModel`. In-progress rounds stay off the board.

Add `FamilyFeudViewModel` and `Views/FamilyFeud/Index.cshtml` plus `Leaderboard.cshtml`. The play page shows the prompt, score, "Strikes: N of 3" as text, and five slots. Revealed slots show the category name and points. Hidden slots show only the rank. The completed state shows the final score and `CompletedAtUtc` in UTC. The guess form is present for `InProgress`. It posts to `Guess` with the form tag helper, so the antiforgery token is included. The form has a labeled text input (`maxlength` 200), a submit button, and the round id. `Index` renders `TempData["Announcement"]` in an `aria-live="polite"` region. Strikes stay in their own polite region as text.

In `_Layout.cshtml`, add a Family Feud dropdown beside Ordering Game, visible to `Admin` or `User`, with Play and Leaderboard links.

## Slice 4 — Guess action and styles

Add `Guess` to `SurveySays/Controllers/FamilyFeudController.cs`. It is `[HttpPost]` and `[ValidateAntiForgeryToken]`, and it follows `OrderingGameController.Submit`: validate, save, set `TempData`, and redirect to `Index`. Do not add `SurveySays/Api/FamilyFeudController.cs`, `FamilyFeudDtos.cs`, or `wwwroot/js/family-feud.js`. Remove those files if an earlier pass added them.

`FamilyFeudGuessForm` lives in `FamilyFeudViewModel.cs`. `RoundId` is required. `Guess` has `[Required]` and `[StringLength(200)]`. Invalid `ModelState` sets `TempData["Error"]` and redirects. That input is not a strike.

Load the round with its question. Missing round: `NotFound()`. `PlayerId` other than the current user: `Forbid()`. Question no longer `IsFamilyFeudActive`: `TempData["Error"]`, redirect, and do not write. Load names for `BoardCategoryIds` from `CanonicalCategory`, and alias texts from `Response` rows assigned to those ids. Call `FamilyFeudRules.Apply`. `Invalid` and `AlreadyComplete` redirect without writing. Otherwise save the returned arrays, score, strikes, and status, set `UpdatedAtUtc`, and set `CompletedAtUtc` when the round just finished. Put `Announcement` in `TempData["Announcement"]`.

`Index` shows that announcement in the polite live region. The reloaded page shows the new score, strike text, and revealed slots. Hidden names, aliases, and wrong-guess text stay off the HTML. Keyboard use is the native input and button.

`Index.cshtml.css` uses the existing color variables, a visible `:focus-visible` outline on the input and button, and a single column below `768px` (the breakpoint already used in `site.css`). Strike state is not conveyed by color alone. The play page does not load a guess script.

## Slice 5 — Admin curation

On `FamilyFeudController`, add `[Authorize(Roles = "Admin")]` to:

- `Manage` (`GET`), the Ordering Game admin query with `IsFamilyFeudActive` and `FamilyFeudRounds`. Attempt count and average score include every round for the active question. Preview data is the same top five.
- `Activate` (`POST`, antiforgery). The question must be approved and still have five categories. Clear every `IsFamilyFeudActive` flag, then set the target. This does not change `IsOrderingGameActive`.
- `Deactivate` (`POST`, antiforgery) clears the flag on that question.

Add `Views/FamilyFeud/Manage.cshtml` by copying `Views/Admin/OrderingGame.cshtml`, and `wwwroot/js/admin-family-feud.js` by copying the filter and preview behavior. Show the average as a point total. Do not copy the Ordering Game “/ 5” label; Family Feud scores are response counts, not a count of correct ranks. The preview is admin-only and may show category names and counts. Add one Admin Controls link in `_Layout.cshtml` to `FamilyFeud/Manage`.

An in-progress round stays in the database when the question is deactivated. `Index` shows unavailable until a question is active again. `Guess` redirects with `TempData["Error"]` and does not write while it is inactive. Reactivating that question resumes the stored round.

## Slice 6 — Role and ownership tests

Add `public partial class Program { }` at the bottom of `SurveySays/Program.cs` so `WebApplicationFactory<Program>` can host the app.

Add `Microsoft.AspNetCore.Mvc.Testing` and `Microsoft.EntityFrameworkCore.Sqlite` to the test project. The host factory must not use the production PostgreSQL database:

- Set `SURVEYSAYS_TESTING=1` only inside the test host process, and clear it when the factory is disposed.
- Remove the Npgsql `ApplicationDbContext` registration and replace it with an in-memory SQLite connection owned by the factory.
- Override `ConnectionStrings:DefaultConnection` in the test host so leftover configuration cannot point at PostgreSQL.
- When `SURVEYSAYS_TESTING=1`, `DbInitializerAndSeeder.SeedAsync` uses `EnsureCreated` on that SQLite database, creates the `Admin` and `User` roles, and skips `StartupSeeding.json`. If that flag is set while the provider is still PostgreSQL, the seeder throws instead of migrating or seeding.
- Normal `dotnet run` never sets the flag, so production still runs `MigrateAsync` and the JSON seed against PostgreSQL only.

The factory then seeds an `Admin` user and a `User` user in SQLite. `FamilyFeudAuthorizationTests` covers:

- Anonymous `POST` to `FamilyFeud/Guess` is rejected.
- The round owner receives a match or miss and the saved score or strike count changes.
- A different signed-in user receives `Forbid()` and the row is unchanged.
- An unknown round id returns `NotFound()`.
- A non-admin `GET` of `FamilyFeud/Manage` is forbidden.
- An admin can activate an eligible question, and that action clears the previous `IsFamilyFeudActive` flag.

Run `dotnet test SurveySays.Tests/SurveySays.Tests.csproj` after this slice. The main PostgreSQL database must remain unchanged.

## Review boundaries

Implement one slice per change. Do not start the next slice's files early. After slice 2, review only the entity, the context configuration, and the generated migration. After slice 4, review that a finished or foreign round cannot change score or strikes and that hidden answers are absent from the HTML. Guesses are form posts, so there is no guess JSON to review.
