# Documento di analisi dei requisiti (RAD)

| | |
|---|---|
| Sistema | LifeCore, gestionale personale |
| Versione del documento | dicembre 2026, ricostruito sul sistema in esercizio (*reverse engineering* dei requisiti) |
| Stato | baseline: descrive ciò che è implementato in `develop`; i requisiti futuri sono marcati |
| Documenti collegati | [Architettura](Architettura.md) (System Design) · [Piano di test](PianoDiTest.md) · Sicurezza · [Processo](Processo.md) |

I requisiti di LifeCore sono nati uno alla volta, durante lo sviluppo, dentro le PR. Questo documento li raccoglie
in un'unica *baseline*, nella struttura classica del RAD: sistema corrente, sistema proposto, attori e casi d'uso,
requisiti funzionali e non funzionali, tracciabilità verso componenti e test, glossario.

## 1. Introduzione

### 1.1 Scopo del sistema

Dare a una persona **un solo posto** dove tenere sotto controllo la propria vita amministrativa: soldi (conto,
deposito, ricorrenze, fatture), ricerca di lavoro e manutenzione dell'auto, con dati che restano sul proprio
computer, sopravvivono alla perdita di un computer e si usano indifferentemente da due computer.

### 1.2 Ambito

| Dentro | Fuori |
|---|---|
| movimenti, conti, deposito ETF, round-up, saveback, ricorrenze, statistiche | collegamento diretto con la banca (si registra a mano; import previsto) |
| fatture delle utenze con pagamento | contabilità di un'attività, fiscalità |
| candidature di lavoro con diario, domande e avvisi | invio di email o messaggi |
| auto: chilometri, scadenze, interventi, controlli | più utenti con dati separati (multi-tenant) |
| utenti e ruoli, log, job in background, backup e ripristino | accesso da Internet, app mobile |

### 1.3 Obiettivi e criteri di successo

| Obiettivo | Criterio verificabile |
|---|---|
| I saldi coincidono con la banca | il saldo del conto principale e il versato nel deposito coincidono con le cifre dell'app della banca |
| Nessun dato perso | esiste sempre una copia cifrata fuori casa di meno di 24 ore (avviso se la sincronizzazione è ferma da più di 30 minuti) |
| Ripartire da zero | un computer vuoto torna operativo seguendo il protocollo di ripristino |
| Due computer senza conflitti | l'app riconosce dati divergenti e ferma i job finché non si sceglie la versione |
| Le regole personali sono applicate | le regole delle candidature sono controllate dall'app, non ricordate a memoria |

## 2. Sistema corrente

Prima di LifeCore le stesse informazioni erano **sparse**: l'app della banca per i movimenti, le email e i PDF dei
fornitori per le fatture, annunci, email e telefonate per le candidature, il libretto e le ricevute per l'auto.
I problemi che il sistema proposto risolve:

| Problema | Effetto |
|---|---|
| nessuna visione d'insieme dei soldi | non si sa quanto si risparmia al mese né quanto pesano gli impegni fissi |
| ricorrenze e rate tenute a memoria | scadenze dimenticate, nessuna previsione di fine mese |
| candidature seguite tra email e chat | stesso cliente proposto da due consulenze, RAL dichiarate diverse, aziende non avvisate |
| scadenze dell'auto su carta | revisione o tagliando scoperti tardi |
| dati personali su un solo dispositivo | la perdita del computer è la perdita dei dati |

## 3. Sistema proposto

### 3.1 Attori

| Attore | Tipo | Descrizione |
|---|---|---|
| **Amministratore** | persona (ruolo `Admin`) | il proprietario: usa tutte le funzioni |
| **Ospite** | persona (ruolo `Ospite`) | un familiare: consulta le fatture e cambia la propria password |
| **Tempo** | evento temporale | fa partire i job: ricorrenze ogni ora, backup giornaliero, pulizia dei log |
| **Google Drive** | sistema esterno | conserva le copie cifrate e le sincronizza tra i computer |
| **Secondo computer** | sistema esterno | un'altra installazione di LifeCore che produce e legge gli stessi backup |

### 3.2 Casi d'uso

```mermaid
flowchart LR
    admin(["👤 Amministratore"])
    ospite(["👤 Ospite"])
    tempo(["⏱ Tempo"])
    drive[("Google Drive")]

    subgraph lc["LifeCore"]
        uc11["UC-11 Gestire utenti e job"]
        uc2["UC-02 Registrare un movimento"]
        uc3["UC-03 Gestire una ricorrenza"]
        uc4["UC-04 Pagare una fattura"]
        uc5["UC-05 Consultare le statistiche"]
        uc6["UC-06 Seguire una candidatura"]
        uc7["UC-07 Gestire l'auto"]
        uc1["UC-01 Accedere"]
        uc12["UC-12 Consultare le fatture"]
        uc9["UC-09 Ripristinare un backup"]
        uc8["UC-08 Fare un backup"]
        uc10["UC-10 Generare i movimenti ricorrenti"]
    end

    admin --- uc1 & uc2 & uc3 & uc4 & uc5 & uc6 & uc7 & uc8 & uc9 & uc11
    uc1 & uc12 --- ospite
    uc9 & uc8 --- drive
    uc10 --- tempo
```

Mermaid non ha il diagramma dei casi d'uso di UML: quello sopra ne riproduce gli elementi (attori,
confine del sistema, casi d'uso, associazioni). Per leggibilità manca una linea: anche il Tempo avvia UC-08, con il backup giornaliero
(vedi la [scheda di UC-08](#uc-08--fare-un-backup)).

#### UC-04 · Pagare una fattura

| | |
|---|---|
| Attore | Amministratore |
| Pre-condizione | la fattura esiste ed è "da pagare" |
| Trigger | l'utente preme **Paga** sulla fattura |
| Scenario principale | 1. l'utente indica la data di pagamento · 2. il sistema segna la fattura pagata · 3. il sistema crea un movimento di uscita in categoria Bollette, con l'importo della fattura e descrizione `Fattura <Tipo> <AAAA/MM>` · 4. il saldo del conto si aggiorna |
| Estensioni | 2a. la fattura era già stata pagata e rimessa da pagare: il movimento esistente non si duplica · 3a. la fattura viene eliminata in seguito: il movimento resta, senza collegamento |
| Garanzia | al massimo un movimento per fattura (indice univoco) |

#### UC-06 · Seguire una candidatura

| | |
|---|---|
| Attore | Amministratore |
| Pre-condizione | utente autenticato |
| Scenario principale | 1. l'utente crea la candidatura (azienda, ruolo, fonte, tipo di rapporto, cliente finale, RAL) · 2. il sistema registra nel diario lo stato iniziale · 3. l'utente annota telefonate, colloqui e domande da chiarire · 4. a ogni cambio di stato il sistema scrive una voce nel diario |
| Estensioni | 1a. un'altra candidatura in corso ha lo stesso cliente finale: avviso di doppia candidatura · 1b. la RAL indicata è diversa dalle altre o sotto il minimo dell'annuncio: avviso · 4a. lo stato diventa Offerta o Accettata: elenco delle candidature da avvisare · 4b. nessuna novità da più di 14 giorni: la candidatura compare tra quelle da sollecitare |
| Garanzia | i cambi di stato non si possono cancellare dal diario |

#### UC-08 · Fare un backup

| | |
|---|---|
| Attori | Amministratore, Tempo |
| Pre-condizione | SQL Server raggiungibile; per la copia fuori casa: cartella di Drive e password di cifratura configurate |
| Scenario principale | 1. il sistema esegue `BACKUP DATABASE` con `CHECKSUM` · 2. scrive il manifest con l'impronta dei dati · 3. cifra la copia (AES-256), la decifra per verificarla e le dà il nome definitivo · 4. scrive il MAC · 5. tiene gli ultimi 10 locali e 30 cifrati · 6. salva lo stato di allineamento |
| Estensioni | 3a. Drive non trovato o password mancante: backup solo locale, con avviso · 1a. dati divergenti dall'altro computer: il job automatico resta in pausa |
| Garanzia | su Drive non arriva mai una copia illeggibile o a metà |

#### UC-09 · Ripristinare un backup

| | |
|---|---|
| Attore | Amministratore |
| Pre-condizione | il backup è nella cartella cloud, con il suo `.mac` |
| Scenario principale | 1. l'utente sceglie il backup e conferma · 2. il sistema ferma i job · 3. verifica il MAC · 4. salva una copia `_pre-restore` del database attuale · 5. decifra e ripristina · 6. applica le migrations mancanti · 7. salva il nuovo allineamento e riavvia i job |
| Estensioni | 2a. un job è in esecuzione: rifiuto, "riprova tra poco" · 3a. MAC assente o non valido: rifiuto senza toccare il database · 5a. password sbagliata: rifiuto senza toccare il database |
| Garanzia | il database torna sempre utilizzabile (`MULTI_USER`) e la copia `_pre-restore` permette di tornare indietro |

Gli altri casi d'uso sono descritti dai documenti di area: [Movimenti](Movimenti.md) (UC-02, UC-03, UC-05, UC-10),
[Auto](Auto.md) (UC-07), [Autenticazione](Autenticazione.md) (UC-01, UC-11), [Job in background](BackgroundJob.md).

### 3.3 Requisiti funzionali

Priorità **MoSCoW**: M = *must*, S = *should*, C = *could*, W = *won't* (non in questa versione).

| ID | Requisito | Priorità | Stato |
|---|---|---|---|
| RF-01 | L'utente accede con email e password e riceve una sessione di 15 minuti | M | ✅ |
| RF-02 | Il sistema distingue Amministratore e Ospite e limita l'Ospite alle fatture e al proprio account | M | ✅ |
| RF-03 | L'amministratore crea utenti e ne assegna il ruolo; ogni utente cambia la propria password | S | ✅ |
| RF-04 | L'utente registra entrate, uscite e trasferimenti con categoria del tipo giusto | M | ✅ |
| RF-05 | Il sistema calcola i saldi del conto e del deposito a ogni richiesta, a partire da un saldo iniziale datato | M | ✅ |
| RF-06 | Il sistema calcola round-up e saveback delle spese con carta e li versa nel deposito | S | ✅ |
| RF-07 | L'utente definisce ricorrenze mensili o annuali, automatiche o da confermare, con fine opzionale | M | ✅ |
| RF-08 | Il sistema registra le scadenze arrivate, anche quelle maturate ad applicazione spenta, senza doppioni | M | ✅ |
| RF-09 | L'utente gestisce le fatture delle utenze e le paga creando il movimento corrispondente | M | ✅ |
| RF-10 | Il sistema mostra statistiche mensili e annuali: risparmio, investimenti, previsione, categorie, impegni fissi | S | ✅ |
| RF-11 | L'utente gestisce le candidature con diario, domande da chiarire e regole personali | S | ✅ |
| RF-12 | Il sistema avvisa di doppie candidature, RAL incoerenti, candidature da sollecitare e da avvisare | S | ✅ |
| RF-13 | L'utente gestisce più auto con chilometri, interventi, controlli, oggetti a bordo e scadenze calcolate | C | ✅ |
| RF-14 | Il sistema fa un backup giornaliero automatico, locale e cifrato fuori casa, e su richiesta | M | ✅ |
| RF-15 | L'utente ripristina un backup dall'app, con copia di sicurezza e verifica d'integrità | M | ✅ |
| RF-16 | Il sistema confronta i dati con l'ultimo backup dell'altro computer e segnala le divergenze | M | ✅ |
| RF-17 | L'amministratore vede lo stato dei job, il loro storico e li lancia a mano | S | ✅ |
| RF-18 | L'amministratore consulta i log applicativi con filtri; i log vecchi si cancellano da soli | C | ✅ |
| RF-19 | L'utente nasconde gli importi sullo schermo con un clic | C | ✅ |
| RF-20 | L'utente sceglie il tema grafico | C | ✅ |
| RF-21 | Import della busta paga da PDF e dei movimenti dal CSV della banca | C | ⏳ previsto |
| RF-22 | Valutazione di un annuncio rispetto al CV con l'AI ([linee guida](IntelligenzaArtificiale.md)) | C | ⏳ previsto |
| RF-23 | Accesso da fuori casa | W | — |

### 3.4 Requisiti non funzionali

Classificati secondo le caratteristiche di qualità della norma ISO/IEC 25010.

| ID | Caratteristica | Requisito | Verifica |
|---|---|---|---|
| RNF-01 | Sicurezza · riservatezza | ogni endpoint dell'API, tranne il login, richiede un token valido; il ruolo si controlla sul server | `SicurezzaEndpointTests`, test dei controller |
| RNF-02 | Sicurezza · autenticità | dopo 5 password errate l'account si blocca per 15 minuti; massimo 10 tentativi di login al minuto | `LoginHandlerTests` |
| RNF-03 | Sicurezza · riservatezza | i dati escono dal computer solo cifrati (AES-256, PBKDF2 600.000 iterazioni) | `CifraturaBackupTests` |
| RNF-04 | Sicurezza · integrità | un backup alterato non si ripristina (HMAC-SHA256) | `CifraturaBackupTests`, `GestioneDbTests` |
| RNF-05 | Affidabilità · recuperabilità | RPO: al massimo 24 ore di dati persi; prima di ogni ripristino e migration c'è una copia del database | job di backup, `MigrazioniAllAvvioTests` |
| RNF-06 | Affidabilità · tolleranza ai guasti | con l'API spenta nessuna ricorrenza va persa: si recupera alla riaccensione | `RicorrenzeServiceTests` |
| RNF-07 | Integrità dei dati | importi positivi con due decimali, vincoli `CHECK` nel database oltre alla validazione | validator e `DatabaseMigrationTests` |
| RNF-08 | Usabilità | importi con la virgola o con il punto; messaggi d'errore in italiano sul campo sbagliato | `LetturaImportiTests`, validator |
| RNF-09 | Manutenibilità · modularità | una funzionalità sta in una sola cartella (*vertical slice*); nessun handler dipende da un altro | revisione delle PR, [ADR 0001](Decisioni/0001-vertical-slice-e-cqrs.md) |
| RNF-10 | Manutenibilità · testabilità | copertura delle righe dell'API ≥ 90% senza le migrations; la data di oggi arriva sempre da `TimeProvider` | report di copertura in CI; all'8/12 91,1% ([piano di test](PianoDiTest.md#43-tecniche-white-box)) |
| RNF-11 | Portabilità | funziona su macOS e Linux con le stesse istruzioni; backup e script identici sui due sistemi | protocollo di ripristino, `CompatibileConOpenSsl` |
| RNF-12 | Efficienza | le pagine principali rispondono in meno di un secondo con i dati di un uso personale (migliaia di movimenti) | **non misurato**: obiettivo, verificato solo nell'uso |
| RNF-13 | Riservatezza dei log | i log non contengono i campi delle richieste | `LoggingBehaviorTests` |

### 3.5 Vincoli

- .NET 10, SQL Server 2022 in Docker, Blazor Interactive Server ([Architettura](Architettura.md#vincoli)).
- Nessun servizio a pagamento; Google Drive come unico spazio fuori casa.
- Un solo sviluppatore, con assistenza di un'AI; ogni modifica passa da una PR verso `develop`.
- Dati personali di terzi trattati secondo i principi del GDPR (Sicurezza).

## 4. Modello di analisi

### 4.1 Oggetti del dominio (modello ECB)

| Tipo | Oggetti |
|---|---|
| **Entity** (persistono) | Movimento, Conto, Categoria, Ricorrenza, MovimentoDaConfermare, ProfittoDeposito, Fattura, Candidatura, EventoCandidatura, DomandaCandidatura, Veicolo, LetturaKm, InterventoVeicolo, ControlloVeicolo, OggettoABordo, BackgroundJob, Log, ApplicationUser |
| **Boundary** (confine con l'esterno) | pagine Blazor, client HTTP della UI, controller dell'API, cartella cloud, container SQL Server |
| **Control** (coordinano un caso d'uso) | handler MediatR (un comando o una query ciascuno), `RicorrenzeService`, `DatabaseBackupService`, `RipristinoService`, `CalcoloSaldi`, `CalcoloScadenze` |

### 4.2 Ciclo di vita di una candidatura

```mermaid
stateDiagram-v2
    [*] --> DaValutare
    DaValutare --> Inviata
    Inviata --> InContatto
    InContatto --> NelBacino
    InContatto --> Colloquio
    NelBacino --> Colloquio
    Colloquio --> Offerta
    Offerta --> Accettata
    Inviata --> Rifiutata
    InContatto --> Rifiutata
    Colloquio --> Rifiutata
    Offerta --> Rifiutata
    DaValutare --> Ritirata
    InContatto --> Ritirata
    Colloquio --> Ritirata
    Offerta --> Ritirata
    Inviata --> Chiusa
    InContatto --> Chiusa
    Accettata --> [*]
    Rifiutata --> [*]
    Ritirata --> [*]
    Chiusa --> [*]
```

Il diagramma mostra il percorso tipico; l'app non vieta le transizioni (l'utente può correggere uno stato
sbagliato), ma registra ognuna nel diario. Gli stati finali sono quelli *conclusi* (`StatiCandidatura.Conclusa`).

## 5. Tracciabilità

Matrice bidirezionale: da ogni requisito ai componenti che lo realizzano e ai test che lo verificano.
I percorsi sono relativi a `LifeCore/` e `LifeCoreTests/`.

| Requisito | Componenti | Test |
|---|---|---|
| RF-01, RNF-02 | `Features/Login`, `AuthController`, `Program.cs` (Identity, rate limiter) | `Features/Login/LoginHandlerTests` |
| RF-02, RNF-01 | `[Authorize]` sui controller, *fallback policy* | `Controllers/*Tests`, `Programs/SicurezzaEndpointTests` |
| RF-03 | `Features/Users`, `UsersController`, `AccountController` | `Features/Users/UsersHandlerTests`, `Controllers/AccountAuthUsersControllerTests` |
| RF-04, RF-05 | `Features/Movimenti`, `CalcoloSaldi` | `Features/Movimenti/MovimentiHandlerTests`, `MovimentiQueryTests`, `ContiDepositoTests`, `MovimentiValidatorTests` |
| RF-06 | `Features/Movimenti` (round-up, saveback) | `Features/Movimenti/RoundUpTests`, `ContiDepositoTests` |
| RF-07, RF-08, RNF-06 | `Features/Ricorrenze`, `RicorrenzeWorker` | `Features/Ricorrenze/*Tests`, `Workers/WorkersTests` |
| RF-09 | `Features/Fatture`, `FattureController` | `Features/FattureLuce/**`, `Controllers/FattureControllerTests` |
| RF-10 | `Features/Statistiche` | `Features/Statistiche/GetStatisticheTests` |
| RF-11, RF-12 | `Features/Candidature` | `Features/Candidature/CandidatureTests`, `StatiCandidaturaTests` |
| RF-13 | `Features/Auto`, `CalcoloScadenze`, `VeicoliController` | `Features/Auto/AutoTests`, `Controllers/VeicoliControllerTests` |
| RF-14, RNF-03, RNF-05 | `DatabaseBackupService`, `CifraturaBackup`, `scripts/db-backup.sh` | `Features/GestioneDb/CifraturaBackupTests`, `BackgroundJobs/*` |
| RF-15, RNF-04 | `RipristinoService`, `scripts/db-restore.sh` | `Features/GestioneDb/GestioneDbTests` |
| RF-16 | `CartelleBackup`, `ImprontaDatabase`, `CalcoloSincronizzazione` | `Features/GestioneDb/CalcoloSincronizzazioneTests` |
| RF-17 | `BackgroundJobs`, `BackgroundJobsController` | `BackgroundJobs/BackgroundJobInfrastructureTests`, `Workers/WorkersTests` |
| RF-18, RNF-13 | `Features/Logs`, `LogCleanupService`, `LoggingBehavior` | `Features/Logs/**`, `Services/LogCleanupServiceTests`, `Behaviors/LoggingBehaviorTests` |
| RF-19, RF-20, RNF-08 | UI (`LifeCoreUI`) | verifica manuale (la UI non ha test automatici) |
| RNF-07 | validator, configurazione EF, migrations | `Migrations/DatabaseMigrationTests`, test dei validator |

Lettura all'indietro: un test che non compare nella matrice verifica l'infrastruttura (`Health`, `Seeders`,
`Behaviors/Validation*`) e non un requisito utente; un requisito senza test (RF-19, RF-20, RNF-12) è segnalato
nel [piano di test](PianoDiTest.md#2-elementi-da-testare) come rischio accettato.

## 6. Gestione dei requisiti

- Un requisito nuovo nasce in una PR che aggiorna **insieme** il documento di area, questa matrice e i test.
- Un requisito cambiato dopo la baseline si valuta per impatto (quali componenti e test tocca) prima di scrivere codice.
- I requisiti futuri restano qui marcati ⏳ finché non c'è una PR che li implementa.

## 7. Glossario

| Termine | Significato |
|---|---|
| **Allineamento** | stato che dice se il database di questo computer contiene gli stessi dati dell'ultimo backup sul cloud |
| **Baseline** | versione approvata di un documento o del codice da cui partono le modifiche successive |
| **Conto principale** | il conto di liquidità, che deve coincidere con quello della banca |
| **Deposito ETF** | il conto che contiene il capitale versato negli ETF, non il loro valore di mercato |
| **Impronta** | righe e checksum di ogni tabella, per confrontare due database senza leggerne i dati |
| **Manifest** | file in chiaro accanto a un backup: computer, data e impronta |
| **PAC** | piano di accumulo: versamento periodico nel deposito, registrato come trasferimento ricorrente |
| **Ricorrenza** | movimento che si ripete (mensile o annuale), automatico o da confermare |
| **Round-up** | arrotondamento all'euro di una spesa con carta, versato nel deposito |
| **Saveback** | 1% di una spesa con carta versato dalla banca nel deposito |
| **RAL** | retribuzione annua lorda |
| **Cliente finale** | l'azienda presso cui lavora un consulente assunto da una società di consulenza |
