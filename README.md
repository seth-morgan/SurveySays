Project: Survey Says
Authors: Seth Morgan and Ryan Pointer
GitHub Usernames: seth-morgan and point-o

Description:
Survey Says is a web game where the user is prompted to answer a series of questions. The answers from all users are pooled and the game will then have the user guess what the majority of players answered. 
The game is structured in a Model-View-Controller style dotnet application. Answers are stored in a database.

Current Features:
- Home Page with a brief introduction
- About Page featuring our teams goals and each members profile
- Request flow page which informs how the browser communicates to the page.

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
    The Controllers directory holds all the controller files for the project. Ours only holds the HomeController right now, which handles switching between pages. The controller is the middle man between the view and model.

The Views directory:
    The Views directory is where each page's html is stored. The Views directory only holds view involved files. These files directly create what the user sees when they launch the website.

Views/Shared content:
    Our view files are mainly split up among each page. Each page has a cshtml file which holds the brunt of the page's display. They also declare a Title which _Layout.cshtml uses for the browser tab. This file covers what is shared between each page. This ensures all pages have the same navbar, footer, and a main.

The Models directory:
    The Models directory is where all model files are held. There is currently only a file which holds information which the error page can use.

wwwroot:
    The wwwroot folder is where all local files which the browser can access are held. Images, Javascript, CSS, and favicons are stored here. This allows images or style components to be used directly by pages and sent to the browser.

