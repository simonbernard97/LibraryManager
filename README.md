# LibraryManager - .NET 9 (Blazor Web App + API + SQLite)

Správa knih s **Blazor** UI (Razor Components) a **REST API**.  
Datová vrstva: **EF Core 9 + SQLite**.

Doplňkové funkce: validace ISBN, stránkování, vyhledávání (název/autor/rok/ISBN vč. normalizace ISBN), concurrency přes `RowVersion`, **rate limiting**, **health check** pro SQLite, **CORS** a **unit testy** nad servisní vrstvou (EF InMemory).

Pro generování kódu byl ve velké míře využit ChatGPT 5 (ve Thinking režimu) ve webovém rozhraní (za značného usměrňování z mé strany). Nebyl použit jakýkoliv AI agent. Takže veškerý debugging probíhal manuálně.

---

## 📚 Obsah

- [Požadavky](#požadavky)
- [Rychlý start](#rychlý-start)
- [HTTP API (základní endpoints)](#http-api-základní-endpoints)
- [Testy](#testy)
- [Bezpečnost a odolnost](#bezpečnost-a-odolnost)
- [Důležitá rozhodnutí](#důležitá-rozhodnutí)

---

## Požadavky

- .NET SDK **9**
- Windows / macOS / Linux
- (volitelně) `dotnet-ef` CLI pro lokální migrace

> **Poznámka:** Projekt je spustitelný i bez EF CLI (první run). Jakmile potřebujete verzovat schéma, přepněte na migrace.

---

## Rychlý start

Spusťte z adresáře **`/LibraryManager`**:

```bash
# (volitelně) instalace EF CLI
dotnet tool install -g dotnet-ef

# migrace (pokud je co migrovat)
dotnet ef migrations add Initial
dotnet ef database update

# start aplikace
dotnet run
```

**URL po startu (výchozí dev port 7053):**

- UI: `https://localhost:7053/`
- Swagger: `https://localhost:7053/swagger`
- Health: `https://localhost:7053/health`

> **Startup chování:** Pokud existují migrace → provede se `Migrate`. Jinak `EnsureCreated` + seeding.

---

## HTTP API (základní endpoints)

| Metoda | Cesta                  | Popis                                                                                     |
|------: |----------------------- |-------------------------------------------------------------------------------------------|
| GET    | `/api/books`           | Seznam se stránkováním a filtrováním (`q`, `page`, `pageSize`, `sort`, `field`).         |
| POST   | `/api/books`           | Vytvoření knihy.                                                                          |
| POST   | `/api/books/{id}/borrow` | Půjčení.                                                                                 |
| POST   | `/api/books/{id}/return` | Vrácení.                                                                                  |

> Kompletní specifikace viz Swagger na `https://localhost:7053/swagger`.

---

## Testy

Projekt testů: `tests/LibraryManager.Tests` (xUnit, EF Core InMemory).

**Pokrývané scénáře:**

- **Create** (včetně detekce duplicitního ISBN).
- **Borrow / Return** (dekrement/increment; zákaz půjčení při nule).
- **Search** (název/autor/rok/ISBN; ISBN i s pomlčkami/mezerami — normalizace).
- **Paging** (deterministické pořadí, bez duplicit mezi stránkami).

> Použit EF Core **InMemory** pro rychlé unit testy.

---

## Bezpečnost a odolnost

- **Antiforgery:** `app.UseAntiforgery()` v pipeline; u SSR formulářů Blazor vkládá token automaticky (vyžaduje `FormName`).
- **Rate limiting:** fixed-window pro API (např. 60 req/min/IP).
- **Health check:** vlastní `SqliteHealthCheck` (otevření spojení + `SELECT 1`).
- **Concurrency:** `RowVersion` — před zápisem nastavujeme `OriginalValue`, zachytáváme `DbUpdateConcurrencyException`.
- **Serilog:** logování na konzoli.
- **CORS:** ukázkově povoleno pro API.

---

## Důležitá rozhodnutí

**Blazor (Razor Components) + InteractiveServer**  
SSR first paint, interaktivní akce přes SignalR; žádná zbytečná REST volání z UI. `.NET 9` vyžaduje `FormName` u `<EditForm>` a antiforgery.

**System.Text.Json**  
Nízký overhead, rychlé, vestavěné; přidán `JsonStringEnumConverter` a `camelCase` serializace.

**EF Core 9 + SQLite**  
Jednoduché nasazení, žádný samostatný DB server; vhodné pro demo a menší projekty.

**Health check**  
Jednoduchý `IHealthCheck` ověřující dostupnost DB.

**Vyhledávání**  
Normalizace ISBN (s/bez pomlček a mezer), filtrování dle roku, autora, názvu; implicitní „cokoliv“ režim.

**Unit testy**  
Rozumné pokrytí servisní vrstvy nad InMemory kvůli rychlosti.
