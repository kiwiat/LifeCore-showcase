# LifeCore

[![CI](https://github.com/kiwiat/LifeCore-showcase/actions/workflows/ci.yml/badge.svg)](https://github.com/kiwiat/LifeCore-showcase/actions/workflows/ci.yml)

> **Vetrina pubblica.** Il progetto vero è in un repository privato: questa è una copia del codice in un solo
> commit, senza i documenti di sicurezza che descrivono l'installazione reale.
> *Public showcase: a single-commit copy of a private repository, without the security documents about the real setup.*

**🇬🇧 [English summary below](#english)**

Gestionale personale per le finanze di casa e la vita di tutti i giorni: movimenti e saldi, bollette,
spese ricorrenti, statistiche, manutenzione dell'auto e candidature di lavoro.
È nato come semplice registro delle bollette della luce ed è cresciuto un pezzo alla volta.
Lo uso ogni giorno.

## Cosa fa

| Area | Contenuto |
|---|---|
| **Movimenti** | Entrate, uscite e trasferimenti tra conti (liquidità e deposito ETF), categorie, saldo calcolato |
| **Fatture** | Bollette con scadenza, pagamento e collegamento al movimento |
| **Ricorrenze** | Spese che si ripetono: generano da sole le voci quando servono |
| **Statistiche** | Andamento mese per mese, spese per categoria, ricorrenti, investimenti e previsioni (ApexCharts) |
| **Auto** | Chilometraggio, scadenze, interventi, checklist dei controlli |
| **Candidature** | Le candidature di lavoro: stato, diario, cose da chiarire e avvisi automatici |
| **Gestione database** | Backup cifrati (AES-256, chiave derivata con PBKDF2) su Google Drive, ripristino dall'app |
| **Utenti e log** | Login con ruoli, log applicativi consultabili e filtrabili dall'interfaccia |

## Architettura

```
LifeCore.AppHost          orchestrazione .NET Aspire: avvia API e UI, dashboard con log, metriche e trace
LifeCore.ServiceDefaults  OpenTelemetry, health check e resilienza condivisi
LifeCore                  API ASP.NET Core: vertical slice per funzionalità (Features/<Area>/Commands|Queries|Validators)
LifeCoreUI                frontend Blazor (Interactive Server) che parla con l'API
LifeCoreTests             test xUnit su handler, validator, controller e job in background
```

- **CQRS con MediatR**: ogni operazione è un command o una query con il suo handler.
  I *pipeline behaviors* gestiscono in un punto solo la validazione (FluentValidation) e il logging, con la durata di ogni richiesta.
- **EF Core + SQL Server**, con migration; Serilog scrive i log anche su database.
- **Autenticazione** con ASP.NET Core Identity e JWT, autorizzazione per ruolo.
- **Job in background** (backup, pulizia dei log, ricorrenze) configurati da database, con un worker generico.
- **Osservabilità**: OpenTelemetry verso la dashboard di Aspire.
- **Segreti** fuori dal repository: user-secrets in sviluppo, variabili d'ambiente in CI.

## Qualità

- Oltre 380 test (xUnit, Moq, EF Core InMemory, `WebApplicationFactory`), con report di copertura
  avviabile direttamente dalla dashboard di Aspire.
- **CI su GitHub Actions** a ogni push: restore e build con `-warnaserror`, quindi anche le vulnerabilità
  note dei pacchetti fanno fallire la build. I test girano contro un SQL Server 2022 usa e getta.
- Documentazione tecnica in [`LifeCore/Docs`](LifeCore/Docs/README.md): [architettura](LifeCore/Docs/Architettura.md)
  (arc42 e C4), [decisioni architetturali](LifeCore/Docs/Decisioni/README.md), requisiti, piano di test
  IEEE 829 e processo. Sicurezza, modello delle minacce, audit e protocollo di ripristino esistono nel
  repository privato.

## Avvio in locale

Requisiti: [.NET 10 SDK](https://dotnet.microsoft.com/download) e un SQL Server (ad esempio in Docker).

```bash
# SQL Server in Docker
docker run -d --name lifecore-sql -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='<PASSWORD_SA>' \
  -p 127.0.0.1:1433:1433 mcr.microsoft.com/mssql/server:2022-latest

# Segreti dell'API (restano sul tuo computer, non nel repository)
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=LifeCoreDb;User Id=sa;Password=<PASSWORD_SA>;TrustServerCertificate=True" --project LifeCore
dotnet user-secrets set "Jwt:Key"                "<almeno 32 caratteri>" --project LifeCore
dotnet user-secrets set "Jwt:Issuer"             "LifeCore"              --project LifeCore
dotnet user-secrets set "Jwt:Audience"           "LifeCore"              --project LifeCore
dotnet user-secrets set "Identity:AdminEmail"    "admin@esempio.local"   --project LifeCore
dotnet user-secrets set "Identity:AdminPassword" "<PASSWORD_ADMIN>"      --project LifeCore

# Avvio di API e UI con la dashboard di Aspire
dotnet run --project LifeCore.AppHost
```

Test:

```bash
dotnet test LifeCore.sln
```

## Come è stato sviluppato

Il progetto è sviluppato con l'aiuto di **Claude Code**, l'assistente di programmazione di Anthropic.
Architettura, scelte tecniche e revisione del codice sono mie; l'assistente scrive e modifica il codice
sotto la mia guida. La rete di sicurezza sono i test, la CI che non accetta warning e le pull request
da `develop` a `master`.

---

<a id="english"></a>

## English

**LifeCore** is a personal finance and life-admin app I use every day: transactions and balances, bills,
recurring expenses, statistics, car maintenance and job applications. The code and docs are in Italian.

**Stack:** .NET 10 · ASP.NET Core Web API · Blazor (Interactive Server) · EF Core + SQL Server ·
.NET Aspire · OpenTelemetry · Serilog · ASP.NET Core Identity + JWT.

**Highlights**

- Vertical-slice API with **CQRS (MediatR)**; validation and logging handled once, in pipeline behaviors (FluentValidation).
- Background jobs configured from the database: encrypted backups (AES-256, PBKDF2) to Google Drive, log cleanup, recurring entries.
- **380+ tests** (xUnit, Moq, `WebApplicationFactory`) with coverage reports launched from the Aspire dashboard.
- **GitHub Actions CI** on every push: warnings (including known package vulnerabilities) fail the build;
  integration tests run against a throwaway SQL Server 2022.
- Secrets never live in the repository: user-secrets locally, environment variables in CI.
- Security documentation (threat model, audits, disaster-recovery runbook) kept in the private repository.

**How it is built:** developed with **Claude Code** (Anthropic's AI coding assistant). I own the architecture,
the technical decisions and the review; the assistant writes code under my direction, kept honest by tests,
a warnings-as-errors CI and pull requests from `develop` to `master`.

**Run it:** see [Avvio in locale](#avvio-in-locale) above. You need the .NET 10 SDK and a SQL Server instance.

## License

[MIT](LICENSE)
