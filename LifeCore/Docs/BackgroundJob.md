# ⚙️ Come creare un nuovo Background Job

> **Scopo:** guida pratica per aggiungere un nuovo Background Job all'applicazione `LifeCore`.

---

## 📋 Indice

- [1. Panoramica](#1-panoramica)
- [2. Architettura attuale](#2-architettura-attuale)
- [3. Step 1 — Definire il Job](#3-step-1--definire-il-job)
- [4. Step 2 — Creare il Service](#4-step-2--creare-il-service)
- [5. Step 3 — Registrare il Service nella DI](#5-step-3--registrare-il-service-nella-di)
- [6. Step 4 — Configurare il Job nel database](#6-step-4--configurare-il-job-nel-database)
- [7. Step 5 — Registrare il Job nell'Initializer](#7-step-5--registrare-il-job-nellinitializer)
- [8. Step 6 — Collegare l'esecuzione automatica](#8-step-6--collegare-lesecuzione-automatica)
- [9. Step 7 — Collegare l'esecuzione manuale](#9-step-7--collegare-lesecuzione-manuale)
- [10. Step 8 — Verificare API e UI](#10-step-8--verificare-api-e-ui)
- [11. Step 9 — Verificare storico e metriche](#11-step-9--verificare-storico-e-metriche)
- [12. Checklist finale](#12-checklist-finale)
- [13. Evoluzione futura](#13-evoluzione-futura)

---

# 1. Panoramica

Il sistema di Background Jobs di `LifeCore` permette di eseguire attività applicative in modo:

- ⏱️ **automatico**, secondo un intervallo configurato;
- ▶️ **manuale**, tramite la UI;
- 🔒 **controllato**, impedendo esecuzioni concorrenti dello stesso Job;
- 📊 **monitorato**, attraverso stato, storico e metriche;
- 💾 **persistente**, salvando configurazione ed esecuzioni nel database.

Job attualmente registrati:

| Id                | Intervallo | Abilitato di default | Cosa fa |
|-------------------|------------|----------------------|---------|
| `log-cleanup`     | 1 minuto   | no | Elimina i log più vecchi di sette giorni |
| `database-backup` | 24 ore     | no | Backup completo (locale + copia cifrata su Drive), vedi Gestione Database in `LifeCore/Docs/Database.md` |
| `ricorrenze`      | 1 ora      | **sì** | Registra i movimenti delle ricorrenze arrivati a scadenza (vedi `Movimenti.md`) |

`ricorrenze` e `database-backup` partono **subito all'avvio** invece di aspettare il primo intervallo:
il lavoro rimasto indietro ad applicazione spenta viene recuperato appena si riaccende.
Derivano entrambi da `JobWorker` (in `Workers/`), che gestisce timer, storico e stato:
un nuovo job di questo tipo deve solo implementare `EseguiLavoroAsync`
(ed eventualmente `DeveEseguireAsync`, per esempio `DatabaseBackupWorker` controlla ogni ora
ma esegue solo se l'ultimo backup riuscito ha più di 24 ore).
Entrambi restano fermi se il database non è allineato con l'ultimo backup su Drive di un altro computer
(`ControlloSincronizzazione.ModificheSospeseAsync`, vedi Gestione Database in `LifeCore/Docs/Database.md`).
Il parametro `abilitatoDiDefault` di `RegistraJobAsync` vale solo alla prima registrazione; dopo conta lo stato salvato nel database.

L'obiettivo di questa guida è spiegare come aggiungere un secondo Job senza dover reinventare il sistema.

---

# 2. Architettura attuale

Un Background Job è composto da due parti principali:

```text
┌──────────────────────────────┐
│       INFRASTRUTTURA         │
│                              │
│ Registry                     │
│ Worker                       │
│ Runner                       │
│ Execution Service            │
│ Metrics                      │
│ API                          │
│ UI                           │
└──────────────┬───────────────┘
               │
               ▼
┌──────────────────────────────┐
│       LOGICA DEL JOB         │
│                              │
│ DatabaseBackupService        │
│                              │
│ oppure                       │
│                              │
│ EmailNotificationService     │
│                              │
│ oppure                       │
│                              │
│ Qualsiasi altra logica       │
└──────────────────────────────┘
```

> 💡 **Principio importante**
>
> Il servizio specifico del Job deve occuparsi della **logica applicativa**.
>
> L'infrastruttura dei Background Jobs deve occuparsi di **esecuzione, stato, storico, metriche e controllo**.

---

# 3. Step 1 — Definire il Job

Prima di scrivere codice, definiamo il nuovo Job.

### Esempio

Supponiamo di voler creare un Job che esegua periodicamente un backup:

| Proprietà | Valore |
|---|---|
| **Id** | `database-backup` |
| **Nome** | `Database Backup` |
| **Descrizione** | `Esegue il backup del database applicativo.` |
| **Intervallo** | `01:00:00` |
| **Abilitato** | `false` |

L'`Id` deve essere:

- univoco;
- stabile;
- facilmente riconoscibile.

Esempio:

```text
database-backup
```

> ⚠️ **Attenzione**
>
> Il `JobId` viene utilizzato in più parti del sistema.
> Evitare di cambiarlo dopo aver iniziato a produrre storico.

---

# 4. Step 2 — Creare il Service

La logica del nuovo Job deve essere contenuta in un Service dedicato.

Ad esempio:

```text
BackgroundJobs/
└── Services/
    ├── LogCleanupService.cs
    └── DatabaseBackupService.cs
```

Il Service potrebbe essere:

```csharp
public class DatabaseBackupService
{
    /// <summary>
    /// Esegue il backup del database.
    /// </summary>
    /// <param name="ct">Token di cancellazione.</param>
    public async Task EseguiBackupAsync(
        CancellationToken ct)
    {
        // Logica del backup.
    }
}
```

## 🎯 Responsabilità del Service

Il Service deve occuparsi **solamente del lavoro da eseguire**.

### Deve occuparsi di:

- eseguire l'operazione;
- utilizzare eventuali repository o servizi;
- gestire la logica applicativa;
- rispettare il `CancellationToken`.

### Non deve occuparsi di:

- `BackgroundJobRegistry`;
- `BackgroundJobExecution`;
- `IsRunning`;
- metriche;
- API;
- UI;
- scheduling.

Queste responsabilità appartengono all'infrastruttura.

---

# 5. Step 3 — Registrare il Service nella DI

Nel `Program.cs` registriamo il Service:

```csharp
builder.Services.AddScoped<DatabaseBackupService>();
```

A questo punto il Service potrà essere recuperato tramite Dependency Injection.

> 💡 Se il Service utilizza `AppDbContext`, la lifetime `Scoped` è generalmente quella appropriata.

---

# 6. Step 4 — Configurare il Job nel database

La configurazione persistente viene salvata nella tabella:

```text
BackgroundJobs
```

Il record del nuovo Job sarà:

```text
┌─────────────────────────────────────────────┐
│ BackgroundJobs                              │
├─────────────────────────────────────────────┤
│ Id          = database-backup               │
│ Name        = Database Backup               │
│ Description = Esegue il backup...           │
│ Interval    = 01:00:00                      │
│ IsEnabled   = false                         │
└─────────────────────────────────────────────┘
```

La proprietà:

```text
IsEnabled
```

determina se il Job deve essere eseguito automaticamente.

### `false`

```text
⏸️ Job disabilitato
```

### `true`

```text
▶️ Job abilitato
```

> 💡 L'esecuzione manuale tramite **Run Now** è indipendente da `IsEnabled`.

È quindi possibile eseguire manualmente un Job anche quando è disabilitato.

---

# 7. Step 5 — Registrare il Job nell'Initializer

L'`BackgroundJobInitializer` viene eseguito all'avvio dell'applicazione.

Attualmente inizializza il Job `log-cleanup`.

Per aggiungere il nuovo Job:

```csharp
await RegistraLogCleanupAsync(ct);
await RegistraDatabaseBackupAsync(ct);
```

Il metodo dedicato deve:

1. recuperare la configurazione dal database;
2. crearla se non esiste;
3. registrare il Job nel Registry;
4. recuperare l'ultima esecuzione;
5. ricostruire lo stato runtime;
6. impostare la prossima esecuzione.

Schema:

```text
                 Application Start
                        │
                        ▼
             BackgroundJobInitializer
                        │
              ┌─────────┴─────────┐
              ▼                   ▼
        Log Cleanup        Database Backup
              │                   │
              └─────────┬─────────┘
                        ▼
                BackgroundJobRegistry
```

---

# 8. Step 6 — Collegare l'esecuzione automatica

> ⚠️ **Stato attuale dell'architettura**
>
> Attualmente il `LogCleanupWorker` conosce direttamente il Job che deve eseguire.
> Per aggiungere un nuovo Job è quindi necessario aggiungere la relativa logica.

Ad esempio:

```csharp
case "database-backup":
{
    var backupService = scope.ServiceProvider
        .GetRequiredService<DatabaseBackupService>();

    await backupService.EseguiBackupAsync(
        stoppingToken);

    break;
}
```

Il Worker continua comunque a gestire:

```text
TryStart()
     ↓
MarkStarted()
     ↓
Esecuzione
     ↓
Complete / Fail
     ↓
MarkCompleted / MarkFailed
     ↓
Release()
```

Il nuovo Service, invece, si limita a svolgere il proprio lavoro.

---

# 9. Step 7 — Collegare l'esecuzione manuale

Il `BackgroundJobRunner` permette di eseguire manualmente un Job tramite:

```text
POST /api/background-jobs/{jobId}/run
```

Anche qui, nell'architettura attuale, il Runner deve conoscere il nuovo Job.

Esempio:

```csharp
case "database-backup":
{
    var backupService = scope.ServiceProvider
        .GetRequiredService<DatabaseBackupService>();

    await backupService.EseguiBackupAsync(ct);

    break;
}
```

Il Runner si occupa automaticamente di:

- impedire doppie esecuzioni;
- creare lo storico;
- impostare `Manual = true`;
- misurare la durata;
- registrare il successo;
- registrare eventuali errori;
- aggiornare il Registry;
- rilasciare il Job.

---

# 10. Step 8 — Verificare API e UI

Non è necessario creare un nuovo Controller per ogni Job.

Il Controller esistente:

```text
BackgroundJobsController
```

è generico e utilizza il `jobId`.

Per il nostro esempio saranno quindi disponibili:

```http
GET  /api/background-jobs
GET  /api/background-jobs/database-backup/executions
GET  /api/background-jobs/database-backup/metrics

POST /api/background-jobs/database-backup/start
POST /api/background-jobs/database-backup/stop
POST /api/background-jobs/database-backup/run
```

## UI

La pagina:

```text
/background-jobs
```

dovrebbe mostrare automaticamente:

```text
Database Backup
────────────────────────────────────
Status
Enabled / Disabled
Running / Idle

[ Start ] [ Stop ] [ Run Now ] [ Storico ]
```

Non è necessario creare una pagina separata per ogni Job.

---

# 11. Step 9 — Verificare storico e metriche

Ogni esecuzione viene salvata nella tabella:

```text
BackgroundJobExecutions
```

Non viene creata una tabella specifica per ogni Job.

Il Job viene identificato tramite:

```text
JobId
```

Esempio:

```text
┌──────┬─────────────────┬──────────┬─────────┐
│ Id   │ JobId           │ Success  │ Manual  │
├──────┼─────────────────┼──────────┼─────────┤
│ 1001 │ log-cleanup     │ true     │ false   │
│ 1002 │ database-backup │ true     │ false   │
│ 1003 │ database-backup │ true     │ true    │
└──────┴─────────────────┴──────────┴─────────┘
```

Le metriche vengono calcolate automaticamente sullo storico del Job:

```text
📊 Total Executions
✅ Successful Executions
❌ Failed Executions
📈 Success Rate
⏱️ Average Duration
⚡ Minimum Duration
🐌 Maximum Duration
🕐 Last Execution
```

---

# 12. Checklist finale

Prima di considerare completato il nuovo Job, verificare:

### ⚙️ Implementazione

- [ ] Definito il `JobId`
- [ ] Definiti nome e descrizione
- [ ] Creato il Service
- [ ] Registrato il Service nella DI
- [ ] Configurato il Job nel database
- [ ] Registrato il Job nell'Initializer

### ▶️ Esecuzione

- [ ] Funziona l'esecuzione automatica
- [ ] Funziona `Run Now`
- [ ] `TryStart()` impedisce esecuzioni concorrenti
- [ ] `Release()` viene sempre eseguito
- [ ] `CancellationToken` viene propagato

### 💾 Persistenza

- [ ] Viene creata la `BackgroundJobExecution`
- [ ] `Manual` viene valorizzato correttamente
- [ ] `Success` viene aggiornato
- [ ] `DurationMs` viene salvato
- [ ] Gli errori vengono persistiti

### 📊 Monitoring

- [ ] Il Job compare nella UI
- [ ] `Start` funziona
- [ ] `Stop` funziona
- [ ] `Run Now` funziona
- [ ] Lo storico viene visualizzato
- [ ] Le metriche vengono visualizzate
- [ ] L'ultima esecuzione viene aggiornata

---

# 13. Evoluzione futura

L'architettura attuale funziona, ma presenta una limitazione:

```text
BackgroundJobRunner
        │
        └── switch(jobId)
                │
                ├── log-cleanup
                ├── database-backup
                └── ...
```

Lo stesso concetto è presente nel Worker.

Questo significa che ogni nuovo Job richiede una modifica al codice dell'infrastruttura.

## 🎯 Obiettivo futuro

Introdurre un'astrazione comune:

```csharp
public interface IBackgroundJob
{
    string Id { get; }

    Task ExecuteAsync(
        CancellationToken ct);
}
```

A quel punto avremo:

```text
                     IBackgroundJob
                           │
          ┌────────────────┼────────────────┐
          │                │                │
          ▼                ▼                ▼
   LogCleanupJob    DatabaseBackupJob    OtherJob
```

Il Runner non dovrà più conoscere i singoli Job.

Potrà semplicemente chiedere:

```text
"Dammi il Job con questo Id"
            │
            ▼
      IBackgroundJob
            │
            ▼
      ExecuteAsync()
```

### Risultato

L'aggiunta di un nuovo Job diventerebbe molto più semplice:

```text
┌───────────────────────────────┐
│     NUOVO BACKGROUND JOB      │
├───────────────────────────────┤
│                               │
│  1. Service                   │
│  2. IBackgroundJob            │
│  3. Configurazione            │
│  4. Registrazione DI          │
│                               │
└───────────────────────────────┘
```

Mentre tutta l'infrastruttura esistente continuerebbe a occuparsi di:

```text
         ┌───────────────────┐
         │    INFRASTRUTTURA │
         ├───────────────────┤
         │ Scheduling         │
         │ Concorrenza       │
         │ Stato             │
         │ Storico           │
         │ Metriche          │
         │ API               │
         │ Monitoring        │
         └───────────────────┘
```

---

# 🏁 In sintesi

Con l'architettura attuale, per aggiungere un Job:

```text
1. Definisci il Job
       ↓
2. Crea il Service
       ↓
3. Registralo nella DI
       ↓
4. Configuralo nel DB
       ↓
5. Registralo nell'Initializer
       ↓
6. Collegalo al Worker
       ↓
7. Collegalo al Runner
       ↓
8. Testa Start / Stop / Run Now
       ↓
9. Verifica Storico e Metriche
       ↓
10. Verifica la Dashboard
```

> 🚀 **Obiettivo architetturale**
>
> Il sistema dovrebbe evolvere verso un modello nel quale aggiungere un nuovo Background Job richieda principalmente la definizione del nuovo Job e della sua logica, mentre tutto ciò che riguarda esecuzione, monitoring, storico e metriche rimane responsabilità dell'infrastruttura comune.