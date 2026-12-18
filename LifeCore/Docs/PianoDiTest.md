# Piano di test

Piano di test di LifeCore, scritto seguendo la struttura dello standard **IEEE 829** (*Standard for Software
Test Documentation*). Vale per la versione su `develop` di dicembre 2026. Requisiti e casi d'uso sono in
[Requisiti.md](Requisiti.md), gli strumenti in [Test.md](Test.md) e la pipeline in [Pipeline.md](Pipeline.md).

| | |
|---|---|
| Identificativo | LC-TP-01 |
| Versione | 1.0 · 8 dicembre 2026 |
| Responsabile | Francesco (unico sviluppatore) |
| Riferimenti | [Requisiti.md](Requisiti.md) · [Architettura.md](Architettura.md) · Audit-finale-2026-12.md |

---

## 1. Introduzione

Il piano dice **cosa** si verifica, **come**, **con quali criteri** si decide che una versione è pronta e
**cosa resta fuori**. Lo scopo dei test è trovare difetti, non dimostrare che non ce ne sono: un test che
passa dice solo che *quel* caso funziona.

LifeCore ha un solo sviluppatore, che è anche tester e utente. Per questo il piano è leggero: niente
documenti separati per ogni caso di test, ma regole chiare su cosa deve esserci e dove si trova.

---

## 2. Elementi da testare

| Elemento | Dove | Livello di test |
|---|---|---|
| API: handler MediatR, validator, servizi di dominio | `LifeCore/Features`, `LifeCore/Services` | unità |
| API: controller, autorizzazione, rate limiter, header | `LifeCore/Controllers`, `Program.cs` | unità e integrazione |
| Job in background e worker | `LifeCore/BackgroundJobs`, `LifeCore/Workers` | unità |
| Migrations e vincoli del database | `LifeCore/Migrations` | integrazione su SQL Server |
| Backup, cifratura, MAC, ripristino | `Features/GestioneDb`, `scripts/` | unità, integrazione, prova manuale |
| Interfaccia Blazor | `LifeCoreUI` | sistema (manuale) |

### 2.1 Elementi esclusi

| Escluso | Motivo | Rischio residuo |
|---|---|---|
| Test automatici della UI (RF-19, RF-20, parte di RNF-08) | costo alto (bUnit o Playwright) rispetto al beneficio per un utente solo | accettato: la UI si prova a mano a ogni modifica |
| Prestazioni (RNF-12) | volumi da uso personale, nessun problema osservato | accettato; da misurare se le pagine rallentano |
| `LifeCore.AppHost`, `LifeCore.ServiceDefaults` | solo configurazione di Aspire | basso |
| Codice generato (`Migrations/*.Designer.cs`, `obj/`) | generato da EF Core | nessuno |
| Google Drive e il client di sincronizzazione | servizio esterno | coperto dal protocollo di ripristino, che si prova a mano |

---

## 3. Funzionalità da testare

Ogni requisito *Must* e *Should* di [Requisiti.md](Requisiti.md) ha almeno un test automatico, tranne quelli
della sola UI. La matrice di tracciabilità è nella [sezione 5 dei requisiti](Requisiti.md#5-tracciabilità);
qui le aree con la priorità di test:

| Priorità | Aree | Perché |
|---|---|---|
| Alta | login e ruoli, saldi, ricorrenze, backup e ripristino | un errore qui fa perdere dati o soldi, o espone i dati |
| Media | fatture, candidature, statistiche, job | errore visibile, ma si corregge a mano |
| Bassa | log, auto, temi | errore poco grave |

---

## 4. Approccio

### 4.1 Livelli

| Livello | Cosa verifica | Come, in LifeCore |
|---|---|---|
| **Unità** | un handler, un validator o un servizio, isolato | xUnit; database EF Core **InMemory**; dipendenze finte con Moq; data di oggi da un `TimeProvider` finto |
| **Integrazione** | componenti insieme, con le dipendenze vere | `WebApplicationFactory` (pipeline HTTP vera: autenticazione, policy, header); migrations e vincoli su **SQL Server** vero, locale o in CI |
| **Sistema** | l'applicazione intera, come la usa l'utente | prova manuale dalla UI dopo ogni funzionalità; prova di ripristino da zero seguendo il protocollo |
| **Accettazione** | che il sistema serva davvero | uso quotidiano da parte dell'utente; ogni funzionalità nuova si usa per qualche giorno prima del rilascio su `master` |

### 4.2 Tecniche black-box

I validator si progettano per **classi di equivalenza** e **valori limite**: per ogni regola si prende un valore
per classe valida e non valida, più i valori sul bordo.

| Regola | Classi di equivalenza | Valori limite provati |
|---|---|---|
| Importo di un movimento: > 0, al massimo 2 decimali | valido (> 0, ≤ 2 decimali); non valido (≤ 0); non valido (3+ decimali) | 0 · 0,01 · 0,001 · −1 |
| Descrizione di un movimento: obbligatoria, ≤ 200 caratteri | vuota o spazi; 1–200; > 200 | `""` · `"   "` · 200 · 201 caratteri |
| Priorità di una candidatura: 1–5 o assente | assente; 1–5; < 1; > 5 | 0 · 1 · 5 · 6 |
| Distanza in km: 0–2000 | 0–2000; < 0; > 2000 | −1 · 0 · 2000 · 2001 |
| Link dell'offerta: ≤ 2000 caratteri, solo `http`/`https` | vuoto; `http(s)` assoluto; altro schema (`javascript:`, `data:`, `ftp:`); relativo | 2000 · 2001 caratteri; `HTTPS://` maiuscolo |
| RAL dell'annuncio: minimo ≤ massimo | min < max; min = max; min > max | uguali; massimo più piccolo di un centesimo |
| Login: 5 errori bloccano | 0–4 errori; 5+ errori | 4° errore (ancora libero) · 5° errore (bloccato) |

Per i calcoli (saldi, scadenze, ricorrenze, round-up) si usano anche **tabelle di decisione**: per esempio le
ricorrenze combinano frequenza (mensile, annuale), modalità (automatica, da confermare), data di fine (sì, no)
e giorno del mese (normale, 29–31 in un mese più corto).

### 4.3 Tecniche white-box

La copertura si misura con coverlet a ogni esecuzione (in CI è un artefatto scaricabile della run):

| Data | Test | Righe | Rami |
|---|---|---|---|
| 21/10/2026 | 143 | 55% | — |
| 21/10/2026 | 250 | 94% | 84% |
| 8/12/2026 | 365 casi (286 metodi) | 88,3% | 73,9% |
| 8/12/2026, dopo i test delle auto | 382 casi (303 metodi) | 91,1% | 81,8% |

L'obiettivo (RNF-10) è **almeno il 90% delle righe** dell'API, migrations escluse. A dicembre la copertura era scesa all'88,3% perché le funzionalità Auto erano arrivate con pochi test; i test
del controller dei veicoli (con MediatR e handler veri) e degli stati delle candidature l'hanno riportata al 91,1%.
Restano scoperti soprattutto i servizi che parlano con SQL Server (`SqlServerRipristino`,
`DatabaseBackupService`, `ImprontaDatabase`), che i test di unità non eseguono: si provano con il ripristino
manuale. La copertura dei rami è più
bassa perché molti rami sono controlli difensivi (argomenti nulli, enum fuori intervallo). Una percentuale alta
non dimostra che i test siano buoni: dice solo quali righe non sono mai state eseguite, ed è lì che si guarda.

### 4.4 Regressione

A ogni push e a ogni pull request la CI rilancia **tutti** i test (*retest all*): con circa 300 test che durano
pochi secondi non serve scegliere un sottoinsieme. Una PR non si unisce se la CI è rossa.

Ogni difetto corretto lascia un test che lo riproduce (sezione 9), così non torna.

### 4.5 Principi per scrivere i test (FIRST)

| Principio | Come si applica |
|---|---|
| **Fast** | database InMemory nei test di unità; nessuna attesa reale (i worker usano tempi brevi o un `TimeProvider` finto) |
| **Independent** | ogni test crea il proprio database InMemory con un nome unico; nessun ordine richiesto |
| **Repeatable** | la data di oggi viene sempre da `TimeProvider`, mai da `DateTime.Now`; niente fusi orari della macchina (vedi l'incidente TI-03) |
| **Self-validating** | asserzioni esplicite, nessun controllo a occhio dell'output |
| **Timely** | i test si scrivono insieme alla funzionalità, nella stessa PR |

Nota onesta: il progetto è nato **test-after**. Il primo blocco di test è stato scritto a ottobre, dopo le
prime funzionalità, ed è per questo che la copertura è passata dal 55% al 94% in un giorno. Da allora i test
arrivano nella stessa PR della funzionalità; il TDD vero (prima il test rosso, poi il codice) si usa per i
calcoli e le correzioni di difetti, non per tutto.

---

## 5. Criteri di superamento e di sospensione

**Una versione supera i test** (e si può unire in `develop` o rilasciare su `master`) se:

1. la build passa con **0 avvisi** (`-warnaserror`), compreso il restore, che blocca le vulnerabilità note;
2. **tutti** i test automatici passano, in CI su SQL Server vero;
3. la copertura delle righe non scende sotto il 90%;
4. CodeQL non segnala problemi nuovi di gravità alta;
5. la funzionalità nuova è stata provata a mano dalla UI.

**I test si sospendono** se la CI non riesce a preparare l'ambiente (SQL Server non parte, restore fallito per
una vulnerabilità): prima si ripara l'ambiente, poi si riprendono i test. Un test instabile (*flaky*) non si
salta: si corregge o si toglie, dicendolo nella PR.

---

## 6. Ambiente di test

| Ambiente | Composizione | Uso |
|---|---|---|
| Locale | .NET 10, SQL Server 2022 in Docker, macOS (pc-mac) o Linux (pc-linux); risorsa `test` della dashboard di Aspire o `scripts/test-coverage.sh` | sviluppo, copertura con report HTML |
| CI | GitHub Actions `ubuntu-latest`, SQL Server 2022 come servizio (immagine fissata per digest), migrations applicate prima dei test | verifica di ogni push e PR |
| Manuale | l'app vera sul computer di sviluppo, con una copia dei dati | test di sistema e di accettazione |

I test non toccano mai il database reale: quelli di unità usano InMemory, quelli di integrazione un database
di test.

---

## 7. Ruoli e responsabilità

| Ruolo | Chi |
|---|---|
| Progettazione ed esecuzione dei test | Francesco |
| Generazione di test e revisione | assistente AI, sotto revisione di Francesco (vedi [IntelligenzaArtificiale.md](IntelligenzaArtificiale.md)) |
| Esecuzione automatica e blocco delle PR | GitHub Actions |
| Analisi statica | CodeQL, Dependabot |

---

## 8. Rischi del piano

| Rischio | Effetto | Mitigazione |
|---|---|---|
| InMemory non è SQL Server: niente vincoli `CHECK`, transazioni, traduzione delle query | un test passa ma la query fallisce sul database vero | migrations e vincoli provati su SQL Server (`DatabaseMigrationTests`); query complesse provate a mano |
| Nessun test automatico della UI | regressioni visibili solo all'uso (incidente TI-02) | prova manuale; gestione centralizzata degli errori nelle pagine (`ErroriApi`) |
| Worker e tempi reali in .NET 10 | test lenti o instabili | tempi configurabili e `TimeProvider` finto |
| Test scritti con l'AI che verificano l'implementazione invece del requisito | test che passano sempre | revisione di ogni test; partire dal requisito, non dal codice |
| Sviluppatore e tester sono la stessa persona | punti ciechi | casi limite scelti in modo sistematico (sezione 4.2); audit periodici |

---

## 9. Specifica dei casi di test (esempio)

Ogni test xUnit è un caso di test; il nome dice cosa verifica. Per i casi importanti la specifica completa
ha questa forma:

| Campo | TC-LOGIN-02 |
|---|---|
| Requisito | RNF-02 |
| Obiettivo | dopo 5 password errate l'account si blocca, anche se la sesta è giusta |
| Precondizioni | utente esistente, contatore degli errori a zero, lockout di 15 minuti |
| Input | 5 login con password sbagliata, poi uno con la password giusta |
| Risultato atteso | i primi 5 rispondono "credenziali non valide"; il sesto è rifiutato con lo stesso messaggio (non dice che l'account è bloccato) |
| Test automatico | `LoginHandlerTests` |

| Campo | TC-BACKUP-03 |
|---|---|
| Requisito | RNF-04 |
| Obiettivo | un backup alterato non si ripristina |
| Precondizioni | backup cifrato con il suo file `.mac` |
| Input | backup con un byte cambiato; backup senza `.mac` |
| Risultato atteso | il primo è rifiutato; il secondo è rifiutato salvo `AccettaSenzaMac`; un backup integro passa |
| Test automatico | `CifraturaBackupTests.Mac_RiconosceFileIntegroAlteratoEMancante`, `GestioneDbTests` |

| Campo | TC-RIC-05 |
|---|---|
| Requisito | RF-08, RNF-06 |
| Obiettivo | le scadenze maturate ad app spenta si registrano una volta sola |
| Precondizioni | ricorrenza mensile automatica, ultima esecuzione tre mesi fa |
| Input | avvio del servizio, poi un secondo avvio |
| Risultato atteso | tre movimenti al primo avvio, nessuno al secondo |
| Test automatico | `RicorrenzeServiceTests.Genera_RecuperaScadenzeArretrateConLaLoroData`, `Genera_EseguitoDueVolte_NonCreaDoppioni` |

---

## 10. Rapporti di incidente (Test Incident Report)

Un difetto trovato si registra nella PR che lo corregge (titolo e descrizione del commit), con: cosa si è
visto, la causa, la correzione e il test che lo riproduce. Esempi reali:

| Id | Data (2026) | Osservato | Causa | Correzione | Test aggiunto |
|---|---|---|---|---|---|
| TI-01 | 21/10 | `db-backup.sh` cancellava il backup appena creato | con la cartella collegata al container (*bind mount*) lo script copiava il file su se stesso e poi lo eliminava | `fetch_backup` non tocca un file già in `DBBackup/` | prova manuale degli script |
| TI-02 | 07/12 | la pagina Candidature restava su "Caricamento..." | l'API mandava le regole come testo semplice; la UI lo leggeva come JSON e l'eccezione bloccava il componente | regole come oggetto JSON; errori di lettura gestiti nelle pagine | `OtherControllersTests` (regole come JSON); prova manuale |
| TI-03 | 21/10 | un test di `LogCleanupService` passava in locale e falliva in CI | il test usava il fuso del computer (UTC+2), il servizio quello del `TimeProvider` (UTC in CI) | il test usa il `TimeProvider` | `LogCleanupServiceTests` |
| TI-04 | 25/10 | il ripristino dall'app falliva con "Incorrect syntax near 'QUOTENAME'" | `EXEC` non accetta funzioni negli argomenti | comando composto in una variabile | prova manuale del ripristino (lo SQL vero non gira su InMemory) |
| TI-05 | 07/12 | la CI si fermava al restore | Aspire 13.6.2 con una vulnerabilità nota (CVE-2026-120006); `-warnaserror` la tratta come errore | aggiornamento ad Aspire 13.6.5 | nessuno: il controllo è la CI stessa |
| TI-06 | 08/12 | in CI `Program_RegistraIServiziPrincipali` falliva a volte con una violazione di `PK_BackgroundJobs` | due test avviavano l'API in parallelo sullo stesso database e registravano insieme il job `log-cleanup` | i test che avviano l'API girano uno alla volta (`ApplicazioneAvviataCollection`) | nessuno: la correzione è nel modo di eseguire i test |

TI-02 è l'esempio di cosa manca: un test della UI l'avrebbe preso prima del rilascio.

---

## 11. Rapporto riassuntivo (Test Summary Report)

| Voce | Valore all'8 dicembre 2026 |
|---|---|
| Test automatici | 303 metodi (`[Fact]` e `[Theory]`), 382 casi eseguiti |
| Distribuzione | Movimenti 35, Controller 48, Fatture 39, GestioneDb 28, Ricorrenze 18, Migrations 18, Candidature 18, Logs 13, Users 12, BackgroundJobs 11, altri 63 |
| Ultima copertura misurata | 91,1% righe, 81,8% rami (8 dicembre); era 94% e 84% a ottobre, 88,3% prima dei test delle auto |
| Esecuzione corrente | 8 dicembre, dopo gli interventi dell'audit: **382 casi eseguiti, 382 superati, 0 falliti** |
| Incidenti aperti | nessuno |
| Rischi accettati | UI senza test automatici; prestazioni non misurate |
| Valutazione | i requisiti *Must* sono coperti da test automatici; punti deboli: la UI e i servizi su SQL Server; copertura sopra l'obiettivo del 90% |

Il rapporto si aggiorna a ogni rilascio su `master`, con i numeri dell'ultima run della CI.
