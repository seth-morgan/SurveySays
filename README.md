Project: Survey Says

Authors: Seth Morgan and Ryan Pointer

GitHub Usernames: seth-morgan and point-o

Domains: ryanpointer.org (Ryan Pointer) and seth-orion.org (Seth Morgan)

Description:
Survey Says is a web game where the user is prompted to answer a series of questions. The answers from all users are pooled and the game will then have the user guess what the majority of players answered. 
The game is structured in a ASP.NET Core Model-View-Controller (MVC) application.

Building and Running:
Clone the repository.
Open the project in VS Code, and make sure .NET 10 SDK is installed. 
Build and run the application using `dotnet run` in the terminal.
Open the localhost URL provided by the application in the terminal in a web browser.

Current Features:
- Home Page with a brief introduction
- About Page featuring our team's goals and each member's profile
- Encyclopedia dropdown with informative pages about web development
- Demographics page for student and admin, editing is purely for admin currently.
- Login features with Google autherntication
- Admin, Student, Rando roles integrated into login
- Application is walled off for certain sections for user types

Work Division:
Our work was done in pair programming completely, both in person and virtually.

AI usage:
AI was used as a resource to learn how to properly use html tags to better make use of the language.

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
