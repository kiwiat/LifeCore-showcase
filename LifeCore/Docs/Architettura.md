# Architettura di LifeCore

Documento di architettura secondo lo schema **arc42** (in forma ridotta) con diagrammi **C4**.
Descrive com'è fatto il sistema e perché; le scelte importanti hanno un **ADR** in [`Decisioni/`](Decisioni/README.md).

| | |
|---|---|
| Versione del documento | dicembre 2026 |
| Stato del codice | `develop` dopo la PR #43 (candidature con diario) |
| Documenti collegati | Modello delle minacce · Sicurezza · Audit 2026-12 · Protocollo di ripristino |

---

## 1. Obiettivi e requisiti di qualità

LifeCore è un gestionale **personale**: un solo utente amministratore, dati di finanza domestica,
auto e ricerca di lavoro, usato ogni giorno da **due computer** (un Mac e un Linux) che non sono mai accesi
insieme come server condiviso.

| Priorità | Attributo di qualità | Cosa significa qui | Come si ottiene |
|---|---|---|---|
| 1 | **Integrità dei dati** | movimenti, saldi e diario non si perdono e non si corrompono | vincoli nel database, validazione di ogni comando, copie di sicurezza prima di ripristini e migrations |
| 2 | **Riservatezza** | dati economici e personali (anche di terzi) non escono dai due computer in chiaro | backup cifrati AES-256, segreti fuori dal repository, API solo autenticata |
| 3 | **Disponibilità e recuperabilità** | si riparte da un PC vuoto in meno di un'ora | backup locali + copia cifrata fuori sede, protocollo di ripristino |
| 4 | **Manutenibilità** | ogni funzionalità si capisce e si cambia da sola | vertical slice + CQRS, oltre 270 test, CI con `-warnaserror` |
| 5 | **Usabilità** | in pubblico si nascondono gli importi, i dettagli non si dimenticano | occhio sugli importi, diario e avvisi nelle candidature |

### Vincoli

- **.NET 10** (SDK 10.0.4xx), **SQL Server 2022** in Docker, **Blazor Interactive Server**.
- Nessun server sempre acceso e nessun servizio cloud a pagamento: la "sincronizzazione" tra computer passa da
  **backup cifrati su Google Drive** ([ADR 0003](Decisioni/0003-backup-come-sincronizzazione.md)).
- Sviluppo individuale con assistenza di AI (Claude Code): ogni modifica passa da una PR verso `develop` con CI.

---

## 2. Contesto (C4 livello 1)

```mermaid
flowchart LR
    utente(["👤 Utente<br/>(amministratore)"])
    lifecore["LifeCore<br/>gestionale personale"]
    drive[("Google Drive<br/>cartella LifeCoreBackup")]
    github["GitHub<br/>repository + CI"]
    nuget["NuGet<br/>pacchetti"]

    utente -- "browser, HTTPS" --> lifecore
    lifecore -- "backup cifrati<br/>(Drive per desktop / rclone)" --> drive
    github -. "codice, PR, CI" .-> lifecore
    nuget -. "dipendenze" .-> lifecore
```

| Sistema esterno | Cosa scambia | Fiducia |
|---|---|---|
| **Google Drive** | solo file `.bak.enc` (cifrati) e manifest (conteggi, nessun dato personale) | non fidato per la riservatezza: vede solo dati cifrati |
| **GitHub** | codice e CI; nessun dato né segreto reale | fidato per il codice, non per i dati |
| **NuGet** | pacchetti delle dipendenze | catena di fornitura: controllata dalla CI (vulnerabilità note = build fallita) |

---

## 3. Container (C4 livello 2)

```mermaid
flowchart TB
    subgraph pc["Un computer (Mac o Linux)"]
        browser["Browser"]
        subgraph aspire["AppHost .NET Aspire (sviluppo)"]
            ui["LifeCoreUI<br/>Blazor Interactive Server"]
            api["LifeCore API<br/>ASP.NET Core + MediatR"]
            dash["Dashboard Aspire<br/>log, metriche, trace"]
        end
        sql[("SQL Server 2022<br/>Docker · LifeCoreDb")]
        dbbackup["DBBackup/<br/>backup locali .bak"]
        cloud["Cartella sincronizzata<br/>LifeCoreBackup/ (.bak.enc)"]
        sync["Sincronizzazione<br/>Drive per desktop (Mac)<br/>rclone + systemd (Linux)"]
    end
    drive[("Google Drive")]

    browser -- "HTTPS + SignalR" --> ui
    ui -- "HTTP REST + JWT" --> api
    api -- "EF Core / SqlClient" --> sql
    sql -- "BACKUP / RESTORE<br/>(bind mount)" --> dbbackup
    api -- "cifra / decifra" --> cloud
    cloud <--> sync <--> drive
    api -. "OpenTelemetry" .-> dash
    ui -. "OpenTelemetry" .-> dash
```

| Container | Tecnologia | Responsabilità |
|---|---|---|
| **LifeCoreUI** | Blazor Interactive Server | interfaccia; tiene il token JWT nella sessione cifrata del browser (`ProtectedSessionStorage`) e chiama l'API |
| **LifeCore API** | ASP.NET Core, MediatR, FluentValidation, EF Core, Identity | tutta la logica: autenticazione, regole, job in background, backup e ripristino |
| **SQL Server** | 2022 in Docker | unico archivio dei dati; volume `sqlserver-data`, cartella di backup montata su `DBBackup/` |
| **AppHost** | .NET Aspire | avvio coordinato in sviluppo, dashboard di osservabilità ([ADR 0002](Decisioni/0002-blazor-server-e-api-separata.md)) |
| **Sincronizzazione** | Google Drive per desktop / rclone bisync | porta i backup cifrati da e verso Drive ([ADR 0005](Decisioni/0005-rclone-su-linux.md)) |

---

## 4. Componenti dell'API (C4 livello 3)

L'API è organizzata a **vertical slice**: ogni area ha i suoi comandi, query e validatori
([ADR 0001](Decisioni/0001-vertical-slice-e-cqrs.md)).

```text
LifeCore/
├── Controllers/            un controller sottile per area: autorizza, inoltra a MediatR, traduce l'esito in HTTP
├── Features/<Area>/
│   ├── Commands/           scritture: record del comando + handler
│   ├── Queries/            letture: record della query + DTO + handler
│   ├── Validators/         regole FluentValidation, eseguite prima dell'handler
│   └── Services/           logica condivisa nell'area (es. CalcoloSaldi, RipristinoService)
├── Behaviors/              pipeline MediatR: ValidationBehavior, LoggingBehavior (durata, tracing)
├── Domain/Entities/        entità EF Core ed enum (valori salvati nel database: non si rinumerano)
├── Data/                   AppDbContext, configurazione del modello, MigrazioniAllAvvio
├── BackgroundJobs/, Workers/  job configurati da database: ricorrenze, backup, pulizia log
└── Health/                 health check (database, backup, job, fatture, candidature)
```

### Flusso di una richiesta

```mermaid
sequenceDiagram
    participant UI as LifeCoreUI
    participant C as Controller
    participant V as ValidationBehavior
    participant L as LoggingBehavior
    participant H as Handler
    participant DB as SQL Server

    UI->>C: HTTP + Bearer JWT
    Note over C: [Authorize(Roles = "Admin")]<br/>firma, issuer, audience, scadenza
    C->>V: sender.Send(comando)
    V-->>C: 400 + errori (se non valido)
    V->>L: comando valido
    L->>H: span OpenTelemetry + durata
    H->>DB: EF Core (query parametrizzate)
    DB-->>H: dati
    H-->>C: esito / DTO
    C-->>UI: 200 / 201 / 204 / 404
```

Regole trasversali:

- **Validazione in un punto solo**: nessun handler riceve un comando non valido.
- **Query parametrizzate**: EF Core, `ExecuteSqlAsync` interpolato (diventa parametri) e `SqlCommand` con
  parametri tipizzati; i nomi degli oggetti in SQL dinamico passano da `QUOTENAME`.
- **Log senza contenuto**: `LoggingBehavior` registra nome della richiesta e durata, mai i campi
  (niente password né dati personali nei log).
- **Tempo iniettato** (`TimeProvider`): i test controllano date e scadenze.

---

## 5. Flussi principali

### 5.1 Autenticazione

1. La UI manda email e password a `POST /api/auth/login`. È l'unico endpoint anonimo dell'API
   (con il documento OpenAPI, solo in sviluppo): una *fallback policy* chiede il login a tutto il resto,
   `/health` compreso, e un test elenca gli anonimi ammessi. Dopo 5 password sbagliate l'account resta
   bloccato 15 minuti; oltre 10 tentativi al minuto l'API risponde 429.
2. L'API verifica con ASP.NET Core Identity (hash PBKDF2) e restituisce un **JWT HS256 di 15 minuti**
   con i ruoli (`Admin`, `Ospite`).
3. La UI conserva il token cifrato nella sessione del browser e lo allega a ogni chiamata.
4. Ogni controller richiede un ruolo; alla scadenza si rifà il login (nessun refresh token).

Dettagli in [Autenticazione.md](Autenticazione.md); rilievi in Sicurezza.md.

### 5.2 Backup e passaggio tra computer

```mermaid
sequenceDiagram
    participant J as Job / pulsante
    participant API as API
    participant SQL as SQL Server
    participant L as DBBackup/
    participant C as LifeCoreBackup/
    participant D as Google Drive

    J->>API: backup
    API->>SQL: BACKUP ... WITH CHECKSUM + RESTORE VERIFYONLY
    SQL->>L: LifeCoreDb_<data>_<ora>_<computer>.bak
    API->>C: cifra (AES-256-CBC, PBKDF2-SHA256 600k) → .partial
    API->>C: decifra e confronta SHA-256 → rinomina in .bak.enc + manifest
    C->>D: sincronizzazione (subito su Linux, Drive per desktop sul Mac)
```

Sull'altro computer la pagina **Gestione Database** confronta l'**impronta** del database (righe e checksum
per tabella) con l'ultimo manifest su Drive e con l'ultimo allineamento locale: da qui lo stato
*Allineato / Su Drive ci sono dati più recenti / Divergenti / Da verificare*. Nei tre stati "a rischio"
le ricorrenze e il backup automatico si fermano finché non si sceglie quale versione tenere
([ADR 0003](Decisioni/0003-backup-come-sincronizzazione.md)).

### 5.3 Ripristino

Copia di sicurezza `_pre-restore` → decifratura nella cartella montata → `RESTORE` da `master`
(utente singolo, poi multiplo anche se fallisce) → **migrations mancanti** → nuova impronta e allineamento.
I job che scrivono nel database restano fermi per tutta la durata.

### 5.4 Avvio e migrations

All'avvio l'API applica le migrations mancanti dopo una copia `_pre-migrations`; se la copia non riesce l'API
non parte ([ADR 0006](Decisioni/0006-migrations-automatiche.md)).

---

## 6. Distribuzione

| Elemento | Mac | Linux (CachyOS) |
|---|---|---|
| SQL Server | Docker Desktop | Docker Engine, riavvio `unless-stopped` |
| Backup locali | `DBBackup/` nel repository (esclusa da Git) | idem, gruppo dell'utente con setgid |
| Cloud | Google Drive per desktop | rclone bisync + timer systemd ogni 5 min, e subito da *Controlla* / *Esegui backup* |
| SDK | .NET 10.0.4xx | .NET 10.0.4xx in `~/.dotnet` (il pacchetto di sistema è più vecchio) |
| Nome del computer | `scutil --get LocalHostName` | hostname |

Non c'è un ambiente di produzione separato: l'app gira in **Development** su ciascun computer.
Questa scelta pesa sulla sicurezza ed è discussa nel modello delle minacce.

---

## 7. Concetti trasversali

| Tema | Scelta |
|---|---|
| Errori | ProblemDetails dall'API; la UI mostra il motivo senza bloccare il componente (`ErroriApi`) |
| Date | `DateOnly` per i giorni contabili, ora locale per il diario, `TimeProvider` iniettato |
| Importi | `decimal(18,2)`, input con virgola o punto (`LetturaImporti`), oscurabili con l'occhio |
| Osservabilità | Serilog (console + tabella `Logs`), OpenTelemetry verso la dashboard di Aspire |
| Configurazione | `appsettings` senza segreti; segreti negli user-secrets; variabili d'ambiente in CI |
| Evoluzione del database | migrations EF Core, applicate all'avvio e dopo ogni ripristino |

---

## 8. Rischi e debito tecnico

I rilievi dell'audit di dicembre 2026, con priorità e piano, sono in Audit-2026-12.md;
il loro stato dopo gli interventi in Audit-finale-2026-12.md.
Restano aperti, per l'architettura:

- SQL Server usato con l'account `sa` (S-02); la porta è ormai solo su `localhost` su entrambi i computer (S-01);
- nessuna politica di conservazione per i dati personali di terzi (S-13).

Corretti a dicembre 2026: MAC dei backup ([ADR 0007](Decisioni/0007-mac-dei-backup.md)), blocco dei tentativi di
login, *fallback policy* di autorizzazione, intestazioni di sicurezza, catena di fornitura della CI.
