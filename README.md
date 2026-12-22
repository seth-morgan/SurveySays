Project: Survey Says

Authors: Seth Morgan and Kenzie Smith

GitHub Usernames: seth-morgan and kenzieS1127

Domains: seth-orion.org (Seth Morgan) and kenzies.org (Kenzie Smith)

Description:
Survey Says is a web game where the user is prompted to answer a series of questions. The answers from all users are pooled and the game will then have the user guess what the majority of players answered. 
Users can create questions for the game, and update their own information.
Users can respond to questions, and play a sorting game to guess the top 5 answers' order for an activated questions.
The game is structured in a ASP.NET Core Model-View-Controller (MVC) application.

Building and Running:
Clone the repository.
Open the project in VS Code, and make sure .NET 10 SDK is installed. 
Build and run the application using `dotnet run` in the terminal.
Open the localhost URL provided by the application in the terminal in a web browser.

Configuration:
Keep connection strings, Google client secrets, and the Groq API key in user secrets or the host environment. Do not commit `appsettings.Production.json`. Copy `SurveySays/appsettings.Production.example.json` to a local untracked file only when you need a template, then replace every placeholder.

A web launch must set `ASPNETCORE_ENVIRONMENT=Production`, a real `AllowedHosts` value for the public hostname, and secrets in the host environment. Development enables demo user seeding and the admin database-recreate action; leave Development off on a public host.

Forwarded headers are honored only from proxy IP addresses listed in `ForwardedHeaders:KnownProxies` (environment variable `ForwardedHeaders__KnownProxies`). Set that to the reverse proxy or load balancer address. An empty value trusts no proxy.

A new Production database has no Admin until an operator sets `FirstAdmin__Email`. If that email is not already registered, also set `FirstAdmin__Password` in the host environment. Do not put a production admin password in the repository. Registration and Google sign-in still assign the User role.

Treat the historical database dump as exposed and rotate every account and secret that appeared in it. Rotate any demo accounts that were already seeded on a deployed database. Git history is not rewritten by this project.

Current Features:
- Home Page with a brief introduction
- About Page featuring our team's goals and each member's profile
- Encyclopedia dropdown with informative pages about web development
- Login features with Google autherntication
- Admin, User roles integrated into login
- Application is walled off for certain sections for user types
- Database stores user data and demographics
- Users can create questions, Admin can moderate questions. (also stored in database)
- Style examples in Encyclopedia
- CSS styled demographics edit page
- Users can answer approved questions
- AI powered categorization of responses with admin verification
- JS powered ordering game for top five categories of a question (Admin activates 1 question at a time)

Work Division:
Our work was done in pair programming completely, both in person and virtually.

AI usage:
AI was used as a resource to learn how to properly use html tags to better make use of the language.
AI was used to generate certain CSS elements
AI was used to assist in JSON parsing, engineering prompts for AI assisted categorization.

Issues:
There are no current issues that we know of.

Explanations
Program.cs:
    The function of Program.cs is to configure and start our dotnet application. It configures the HTTP request pipeline, routing, and starts the application.

The Controllers directory:
    The Controllers directory holds all the controller files for the project. Ours only holds the HomeController right now, which handles switching between pages.

The Views directory:
    The Views directory is where each page's html is stored. The Views directory only holds view involved files. These files directly create what the user sees when they launch the website.

Views/Shared content:
    Our view files are mainly split up among each page. Each page has a cshtml file which holds the main section of the page's display. They also declare a Title which _Layout.cshtml uses for the browser tab. This file covers what is shared between each page. This ensures all pages have the same navbar, footer, and the `<main>` region.

The Models directory:
    The Models directory is where all model files are held. There is currently only a file which holds information which the error page can use.

wwwroot:
    The wwwroot folder is where all local files which the browser can access are held. Images, Javascript, CSS, and favicons are stored here. This allows images or style components to be used directly by pages and sent to the browser.
