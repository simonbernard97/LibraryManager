\# LibraryManager — .NET 9 (Blazor Web App + API + SQLite)



Správa knih s \*\*Blazor\*\* UI (Razor Components) a \*\*REST API\*\*.  

Datová vrstva: \*\*EF Core 9 + SQLite\*\*.  

Doplňky: validace ISBN, stránkování, vyhledávání (název/autor/rok/ISBN – vč. normalizace ISBN), konkurence přes `RowVersion`, \*\*rate limiting\*\*, \*\*health check\*\* pro SQLite, \*\*CORS\*\* a \*\*unit testy\*\* nad servisní vrstvou (EF InMemory).



---



\## Požadavky



\- .NET SDK \*\*9\*\*

\- Windows / macOS / Linux

\- (volitelně) `dotnet-ef` CLI pro lokální migrace



---



\## Struktura repozitáře



/LibraryManager ← web + API (Blazor + minimal API)

/tests

/LibraryManager.Tests ← xUnit testy (EF InMemory)

README.md



Podrobněji:

LibraryManager/

Components/

Pages/

Books.razor ← seznam, vyhledávání, půjčit/vrátit (InteractiveServer)

AddBook.razor ← přidání knihy (SSR postback, FormName)

Shared/

MainLayout.razor ← layout + CSS + blazor.web.js

App.razor ← Router + HeadOutlet

\_Imports.razor

Controllers/

BooksController.cs ← REST API

Data/

AppDbContext.cs

Health/

SqliteHealthCheck.cs

Models/

Book.cs, LoanHistory.cs

Services/

IBookService.cs, BookService.cs

wwwroot/

app.css

Program.cs



---



\## Jak spustit



Z adresáře \*\*LibraryManager\*\*:



```bash

\# (volitelně) instalace EF CLI

dotnet tool install -g dotnet-ef



\# varianta A: klasicky přes migrace (pokud je něco k migraci)

dotnet ef migrations add Initial

dotnet ef database update



\# start

dotnet run



Aplikace:



UI: https://localhost:7053/

Swagger: https://localhost:7053/swagger

Health: https://localhost:7053/health



Pozn.: Startup podmíněně volí Migrate pokud migrace existují, jinak EnsureCreated + seeding. Díky tomu jde projekt spustit i bez EF CLI (první run), ale zároveň lze kdykoli přejít na migrace.



Základní endpoints (viz Swagger):



GET /api/books — list + stránkování + filtrování (q, page, pageSize, sort, field)

POST /api/books — vytvoření knihy

POST /api/books/{id}/borrow — půjčení

POST /api/books/{id}/return — vrácení



Testy



Projekt: tests/LibraryManager.Tests



Pokrýváme:

Create (+ detekce duplicitního ISBN)

Borrow / Return (dekrement/increment, zákaz půjčení při nule)

Search (název/autor/rok/ISBN; ISBN i s pomlčkami/mezerami)

Paging (deterministické pořadí, bez duplicit mezi stránkami)



Použito EF Core InMemory pro rychlé unit testy.





Bezpečnost a odolnost



Antiforgery: app.UseAntiforgery() v pipeline; u SSR formulářů Blazor sám vkládá token (stačí mít FormName).

Rate limiting: fixed-window pro API (60 req/min/IP).

Health check: vlastní SqliteHealthCheck (otevření spojení + SELECT 1).

Concurrency: RowVersion – před zápisem nastavujeme OriginalValue, chytáme DbUpdateConcurrencyException.

Serilog: logování na konzoli.

CORS: pro ukázku povoleno pro API.



Důležitá rozhodnutí (a proč)



Blazor (Razor Components) + InteractiveServer

SSR first paint + interaktivní akce přes SignalR; žádné zbytečné REST volání z UI.

.NET 9 požaduje FormName u <EditForm> a antiforgery v pipeline — splněno.



System.Text.Json

Menší overhead, rychlé, vestavěné; přidán JsonStringEnumConverter a camelCase.



EF Core 9 + SQLite



Health check 

Jednoduchý IHealthCheck řeší ověření dostupnosti DB



Vyhledávání

Normalizované ISBN (pomlčky/mezery), rok, autor, název, default „cokoliv“ režim.



Rozumné unit testy (InMemory kvůli rychlosti)

