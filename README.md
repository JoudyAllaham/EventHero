# EventHero

AI-powered event safety and incident management platform. A visitor reports a problem in under a minute, the control room sees it live, the nearest free team is sent, and the visitor follows every step on a live timeline and map.

**Stack:** ASP.NET Core 10 (Web API and MVC), SQL Server with EF Core, JWT and roles, SignalR, Leaflet, Google Gemini, Open-Meteo, and xUnit (144 tests).

## Project structure

| Folder | Content |
|---|---|
| `src/EventHero.Domain` | Entities, enums, rules |
| `src/EventHero.Application` | DTOs, service interfaces |
| `src/EventHero.Infrastructure` | EF Core, migrations, services, outside clients |
| `src/EventHero.API` | REST API (86 endpoints), Swagger, SignalR hub |
| `src/EventHero.Web` | MVC website for the four roles (English / Arabic) |
| `tests/EventHero.Tests` | 144 automated tests |
| `postman/` | Postman collection |
| `Submission/` | Technical report (Word + PDF), diagrams, SQL script, slides |

## Run it

1. **Install the tools:** Visual Studio with the ASP.NET and Data storage workloads, the .NET 10 SDK and SQL Server LocalDB.
2. **Create your settings file:** copy `src/EventHero.API/appsettings.Development.example.json` to `appsettings.Development.json`. Then fill in a JWT key of 32 or more characters and the demo passwords.
3. **Add the secret keys:** in User Secrets of EventHero.API, set `Ai:ApiKey` (Gemini). `Email:ApiKey` (Brevo) is optional.
4. **Create the database:** run `Update-Database` in the Package Manager Console. Set the default project to EventHero.Infrastructure and the startup project to EventHero.API. You can also run `Submission/Database/EventHeroDB.sql` instead.
5. **Start both projects together:** EventHero.API runs at https://localhost:7067 (Swagger at `/swagger`). EventHero.Web runs at https://localhost:7199.
6. **Run the tests:** `dotnet test tests/EventHero.Tests`

Secrets are never stored in this repository.

## Demo (5 minutes)

1. **Visitor:** send a report with a live photo. The "Report sent" screen appears.
2. **Admin:** see the pop-up, the trust score and the AI suggestion, then send a check.
3. **Field team:** answer "Yes, it's real", then go through on the way, arrived, and resolved with a photo.
4. **Visitor:** the timeline moves by itself. The team shows on the map. Use the chat, then rate with 5 stars.
5. **Lost child alert:** it reaches every team at once.
6. **Wrap up:** show Analytics, the big screen, the Arabic button and Swagger.
