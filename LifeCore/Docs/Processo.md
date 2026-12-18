# Processo e gestione del progetto

Come si sviluppa LifeCore: ciclo di vita, gestione della configurazione, decisioni, rischi di progetto e
qualità. Il documento descrive **come si lavora davvero**, non un processo ideale: dove la pratica è più
leggera della teoria, lo dice.

| | |
|---|---|
| Versione | 1.0 · 8 dicembre 2026 |
| Riferimenti | [Requisiti.md](Requisiti.md) · [PianoDiTest.md](PianoDiTest.md) · [Pipeline.md](Pipeline.md) · [Decisioni](Decisioni/README.md) |

---

## 1. Contesto

| Aspetto | Situazione |
|---|---|
| Team | una persona (Francesco): cliente, analista, sviluppatore, tester e utente |
| Aiuto | un assistente AI come *pair programmer*, con le regole di [IntelligenzaArtificiale.md](IntelligenzaArtificiale.md) |
| Durata | dal 28 settembre 2026, senza una data di fine: il prodotto cresce con i bisogni |
| Budget | tempo libero; nessun costo di licenze (strumenti gratuiti, Google Drive personale) |
| Ambienti | due computer (Mac "pc-mac" e Linux "pc-linux"), nessun server |

Avere cliente e sviluppatore nella stessa persona elimina il problema più comune dell'ingegneria dei requisiti,
cioè capire cosa vuole il cliente. Ne crea un altro: nessuno contesta le scelte. Gli audit periodici e la
revisione dell'AI servono anche a questo.

---

## 2. Ciclo di vita

### 2.1 Modello

LifeCore segue un modello **iterativo e incrementale** con un flusso tipo **Kanban** leggero:

- ogni funzionalità è un incremento piccolo e utilizzabile, sviluppato su un proprio branch;
- non ci sono sprint a tempo fisso: si lavora su una cosa alla volta (limite di WIP pari a uno o due branch
  aperti) e la si chiude prima di iniziare la successiva;
- l'ordine del lavoro lo decide il bisogno del momento (una bolletta da pagare, una ricerca di lavoro in
  corso), cioè una priorità MoSCoW rivista di continuo;
- ogni incremento passa per analisi, progettazione, codice, test e rilascio, ma in piccolo e nello stesso
  giro di giorni.

Il modello a cascata non avrebbe senso: i requisiti sono emersi usando l'app (le candidature, il deposito ETF,
le auto non erano previsti all'inizio). Un processo agile completo (Scrum) avrebbe troppi ruoli e cerimonie
per una persona sola.

### 2.2 Attività per ogni incremento

| Attività | Prodotto | Dove |
|---|---|---|
| Raccolta del bisogno | una frase: cosa voglio poter fare | descrizione della PR |
| Analisi | requisito con priorità, casi limite | [Requisiti.md](Requisiti.md), documento della funzionalità |
| Progettazione | modello dei dati, comandi e query, eventuale ADR | `Docs/`, `Docs/Decisioni/` |
| Implementazione | codice nella sua *vertical slice* | `Features/<Area>` |
| Test | test di unità e integrazione, prova manuale | `LifeCoreTests`, [PianoDiTest.md](PianoDiTest.md) |
| Revisione | lettura del diff, CI verde | pull request |
| Rilascio | merge su `develop`, poi su `master` | GitHub |
| Uso | qualche giorno di uso reale | l'app |

### 2.3 Cronologia

| Rilascio su `master` | Data (2026) | Contenuto principale |
|---|---|---|
| R1 · PR #2 | 28/09 | prima versione: fatture della luce |
| R2 · PR #11 | 30/09 | interfaccia Blazor, modifica e pagamento delle fatture, log |
| R3 · PR #33 | 01/11 | job in background, candidature, login e ruoli, movimenti, test (94%), backup cifrato su Drive, ripristino dall'app |
| R4 · PR #38 | 01/11 | temi, deposito ETF e saveback, migrations automatiche |
| R5 · PR #44 | 08/12 | auto, importi con la virgola, candidature con diario e avvisi, correzione della CVE di Aspire |

In poco più di due mesi: 44 pull request, 113 commit, 7 decisioni architetturali registrate, 2 audit.

---

## 3. Gestione della configurazione

### 3.1 Elementi di configurazione

| Elemento | Dove | Versionato |
|---|---|---|
| Codice sorgente (API, UI, AppHost, test) | `LifeCore*/` | git |
| Schema del database | `LifeCore/Migrations` | git, come migrations EF Core |
| Script di backup e ripristino | `scripts/` | git |
| Pipeline di CI | `.github/workflows/` | git |
| Dipendenze | `*.csproj`, `dotnet-tools.json` | git, aggiornate da Dependabot |
| Documentazione e decisioni | `LifeCore/Docs/` | git |
| Configurazione locale e segreti | user-secrets, `rclone.conf`, `.env` | **non** in git, documentati in Sicurezza.md |
| Dati | database SQL Server | backup cifrati, non in git |

### 3.2 Branch e baseline

```mermaid
gitGraph
    commit id: "init"
    branch develop
    checkout develop
    commit id: "fatture"
    checkout main
    merge develop tag: "R1"
    checkout develop
    branch feature/movimenti
    checkout feature/movimenti
    commit id: "movimenti"
    commit id: "test"
    checkout develop
    merge feature/movimenti
    checkout main
    merge develop tag: "R3"
    checkout develop
    branch feature/candidature
    checkout feature/candidature
    commit id: "diario"
    checkout develop
    merge feature/candidature
    checkout main
    merge develop tag: "R5"
```

*Nel diagramma `main` sta per `master`.*

| Branch | Ruolo |
|---|---|
| `master` | **baseline di rilascio**: ogni merge da `develop` è una versione stabile, quella che gira sui due computer |
| `develop` | baseline di integrazione: funzionalità finite e testate, non ancora rilasciate |
| `feature/*`, `docs/*` | un incremento ciascuno; si cancellano dopo il merge |

Non ci sono tag di versione: la baseline è identificata dal merge commit della PR di rilascio. Aggiungere un tag
`vAAAA.MM.GG` a ogni rilascio renderebbe più facile tornare a una versione precisa.

### 3.3 Controllo delle modifiche

| Concetto | In LifeCore |
|---|---|
| Richiesta di modifica | una pull request, con descrizione del perché |
| Valutazione dell'impatto | il diff e la CI (build, test, CodeQL) |
| Change Control Board | il proprietario del repository, che approva unendo la PR |
| Registro delle modifiche | la storia delle PR e dei commit |
| Versionamento del database | una migration per ogni modifica allo schema; si applicano da sole all'avvio dopo un backup ([ADR 0006](Decisioni/0006-migrations-automatiche.md)) |

Un punto debole (Q-03 dell'audit): due PR (#31 e #37) sono state unite mentre arrivavano altri commit, che sono
rimasti fuori da `develop` e hanno richiesto una seconda PR. Dal 9 dicembre 2026, con il repository pubblico, la regola
è imposta da GitHub: `master` e `develop` si aggiornano solo con una PR, e la PR si unisce solo con
`build-and-test` verde (su `master` anche CodeQL); push forzati e cancellazioni sono bloccati.

### 3.4 Integrazione continua

Ogni push e ogni PR avviano su GitHub Actions: restore e build con avvisi come errori (le vulnerabilità note
bloccano il restore), migrations su SQL Server vero, tutti i test con copertura, CodeQL. Le azioni sono fissate
per SHA e l'immagine di SQL Server per digest, così la pipeline è riproducibile. Dettagli in
[Pipeline.md](Pipeline.md).

---

## 4. Gestione delle decisioni (rationale)

Le decisioni architetturali si registrano come **ADR** (*Architecture Decision Record*) in
[Decisioni/](Decisioni/README.md). Ogni ADR ha la struttura di un'analisi QOC (*Questions, Options, Criteria*):

| QOC | Sezione dell'ADR |
|---|---|
| Question | Contesto: il problema e i vincoli |
| Options | Decisione e Alternative considerate |
| Criteria | le ragioni della scelta e delle esclusioni |
| Assessment | Conseguenze, positive e negative |

Un ADR non si cancella: quando una decisione cambia, lo stato diventa *superata* o *completata da* e si scrive un
ADR nuovo. Esempio: l'[ADR 0004](Decisioni/0004-cifratura-dei-backup-compatibile-con-openssl.md) (cifratura
compatibile con OpenSSL) riconosceva la mancanza di autenticazione del contenuto; l'audit di dicembre l'ha resa
urgente e l'[ADR 0007](Decisioni/0007-mac-dei-backup.md) la completa con un MAC, senza riscrivere la storia.

Le decisioni piccole (nomi, formati, dettagli di una funzionalità) stanno nella descrizione della PR e nei
documenti delle funzionalità.

---

## 5. Rischi di progetto

Questi sono i rischi per il **progetto**; quelli di sicurezza del sistema sono nel
modello delle minacce. Probabilità (P) e impatto (I) da 1 a 3; esposizione = P × I.

| Id | Rischio | P | I | P×I | Strategia | Azione |
|---|---|---|---|---|---|---|
| RP-01 | **Bus factor 1**: se lo sviluppatore non può lavorarci, nessun altro sa gestire l'app e i dati | 2 | 3 | 6 | mitigare | protocollo di ripristino eseguibile senza conoscere il codice; backup leggibili con un comando `openssl` |
| RP-02 | Dipendenza da Google: token OAuth che scade, account bloccato, Drive pieno | 2 | 3 | 6 | mitigare | app OAuth in test, rischio accettato (S-07): riconnessione ogni 7 giorni e avviso di sincronizzazione ferma; backup anche locali; l'health check segnala un backup troppo vecchio |
| RP-03 | **Divergenza dei dati** tra i due computer | 2 | 3 | 6 | mitigare | confronto con l'ultimo backup dell'altro computer (RF-16); un solo computer "attivo" alla volta |
| RP-04 | Aggiornamenti di .NET, EF Core o Aspire che rompono la build | 2 | 2 | 4 | mitigare | Dependabot, PR separate per gli aggiornamenti, CI con avvisi come errori |
| RP-05 | Documentazione che invecchia rispetto al codice | 3 | 1 | 3 | mitigare | documenti aggiornati nella stessa PR del codice; audit periodici |
| RP-06 | *Scope creep*: troppe aree nuove, nessuna finita bene | 2 | 2 | 4 | accettare con controllo | priorità MoSCoW; una funzionalità aperta alla volta |
| RP-07 | Codice generato dall'AI non capito fino in fondo | 2 | 2 | 4 | mitigare | revisione di ogni diff; test; regole in [IntelligenzaArtificiale.md](IntelligenzaArtificiale.md) |
| RP-08 | Perdita di un computer (furto, guasto) | 1 | 3 | 3 | trasferire e mitigare | backup cifrati fuori casa |

Il registro si rivede a ogni audit. I tre rischi con esposizione 6 riguardano tutti i dati, non il codice: il
codice è su GitHub, i dati esistono solo nei backup.

---

## 6. Gestione della qualità

### 6.1 Modello di qualità

Le caratteristiche di **ISO/IEC 25010** che contano per LifeCore e come si misurano sono nei requisiti non
funzionali ([Requisiti.md, sezione 3.4](Requisiti.md#34-requisiti-non-funzionali)). In ordine di importanza: sicurezza, affidabilità
(recuperabilità dei dati), manutenibilità, usabilità. Efficienza e compatibilità contano poco per un'app
personale su `localhost`.

### 6.2 Metriche

| Metrica | Obiettivo | Valore all'8/12/2026 | Fonte |
|---|---|---|---|
| Avvisi di compilazione | 0 | 0 | CI (`-warnaserror`) |
| Test che falliscono | 0 | 0 su 382 | `dotnet test` |
| Copertura delle righe dell'API | ≥ 90% | 91,1% (rami 81,8%) | coverlet |
| Vulnerabilità note nelle dipendenze | 0 | 0 | restore, Dependabot |
| Problemi CodeQL di gravità alta | 0 | da leggere dopo la prima analisi | CodeQL |
| Problemi di sicurezza aperti (audit) | 0 alti | nessuno in corso; S-07 accettato, S-03 fatto il 9/12 e i rinvii (S-02, S-13) | Audit-finale-2026-12.md |
| Età dell'ultimo backup | < 24 ore | controllata dall'health check | `BackupHealthCheck` |

### 6.3 Revisioni

- **revisione del codice**: ogni modifica passa da una PR; con una persona sola la revisione è rileggere il
  diff a mente fresca e farlo rileggere all'AI;
- **audit**: revisione completa di sicurezza, qualità e processo. Il primo è di dicembre 2026
  (Audit-2026-12.md), con verifica degli interventi nell'audit finale.
  Cadenza proposta: uno ogni sei mesi e uno prima di ogni cambiamento grande (accesso da fuori casa, nuovi utenti).

### 6.4 ISO 9001, in piccolo

Il principio del miglioramento continuo (*Plan, Do, Check, Act*) si applica così: si pianifica una funzionalità
(PR), la si realizza, la si verifica (CI e uso), e i difetti trovati diventano regole (un test, una riga in
[Test.md](Test.md), un rischio nel registro). Non c'è una certificazione e non serve.

---

## 7. WBS

Scomposizione del lavoro per aree, ciascuna con il suo documento.

| 1. Finanze | 2. Organizzazione personale | 3. Piattaforma | 4. Gestione del progetto |
|---|---|---|---|
| 1.1 Movimenti e conti ([Movimenti.md](Movimenti.md)) | 2.1 Candidature ([Candidature.md](Candidature.md)) | 3.1 Autenticazione ([Autenticazione.md](Autenticazione.md)) | 4.1 Requisiti ([Requisiti.md](Requisiti.md)) |
| 1.2 Ricorrenze | 2.2 Auto ([Auto.md](Auto.md)) | 3.2 Database e migrations ([Database.md](Database.md)) | 4.2 Test ([PianoDiTest.md](PianoDiTest.md)) |
| 1.3 Fatture delle utenze | 2.3 Temi ([Temi.md](Temi.md)) | 3.3 Backup, ripristino, sincronizzazione | 4.3 CI ([Pipeline.md](Pipeline.md)) |
| 1.4 Deposito, round-up, saveback | | 3.4 Job in background ([BackgroundJob.md](BackgroundJob.md)) | 4.4 Sicurezza e audit |
| 1.5 Statistiche | | 3.5 Log e health check | 4.5 Documentazione |

---

## 8. Lezioni apprese

| Cosa è successo | Lezione | Cosa è cambiato |
|---|---|---|
| PR unite mentre arrivavano altri commit (#31, #37) | il merge va fatto sull'ultimo commit verde | regola esplicita; protezione dei branch quando il piano di GitHub lo permetterà |
| Il token OAuth di rclone è scaduto due volte (1/11 e 22/11) e la sincronizzazione è rimasta ferma per settimane senza che nessuno se ne accorgesse | un errore silenzioso in un job automatico è peggio di un errore rumoroso | stato dei job e health check del backup visibili nell'app; app OAuth da pubblicare |
| Uno script di backup cancellava il file appena creato (21/10) | gli script che toccano i dati vanno provati con la configurazione reale (*bind mount*) | prova degli script dopo ogni modifica |
| Un test passava in Italia e falliva in CI (21/10) | il tempo è una dipendenza esterna | la data di oggi viene sempre da `TimeProvider` |
| La pagina Candidature restava in caricamento (7/12) | senza test della UI gli errori di contratto tra API e UI arrivano all'utente | gestione centralizzata degli errori nelle pagine; test della UI da valutare |
| La copertura è passata dal 55% al 94% in un giorno (21/10) | i test scritti dopo costano di più e trovano meno difetti | test nella stessa PR della funzionalità |
