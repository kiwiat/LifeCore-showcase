# ADR 0002 · Blazor Interactive Server con un'API separata

| | |
|---|---|
| Stato | Accettata |
| Data | settembre 2026 |

## Contesto

Serviva un'interfaccia in C# (un solo linguaggio per tutto il progetto) e un backend riusabile anche da altri
client. L'app gira su un computer personale, per un utente alla volta.

## Decisione

La UI è **Blazor Interactive Server** (`LifeCoreUI`) e chiama un'**API REST** separata (`LifeCore`) con un JWT.
In sviluppo le avvia insieme l'**AppHost di .NET Aspire**, che fornisce anche la dashboard con log, metriche e trace.

## Conseguenze

- la logica sta tutta nell'API, testabile e protetta dall'autorizzazione lato server;
- la UI non accede mai al database; i DTO dell'API sono condivisi per riferimento al progetto;
- due processi da avviare (risolto da Aspire) e un salto HTTP in più;
- Blazor Server richiede una connessione SignalR attiva: adatto all'uso locale, meno a reti instabili.

## Alternative considerate

- *Blazor WebAssembly*: niente server per la UI, ma token e logica nel browser;
- *MVC/Razor Pages nello stesso processo dell'API*: più semplice, ma API e UI legate.
