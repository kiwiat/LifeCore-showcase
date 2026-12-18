# Test unitari

Progetto: `LifeCoreTests` (xUnit, Moq, EF Core InMemory).

```bash
dotnet test LifeCoreTests
```

> `Programs/programBEtests.cs` avvia l'API con `WebApplicationFactory`: serve SQL Server acceso
> e la connection string negli user-secrets (in CI la fornisce la pipeline, vedi `Pipeline.md`).

---

## 1. Copertura

### Dalla dashboard di Aspire

L'AppHost ha due risorse dedicate:

| Risorsa | Cosa fa |
|---------|---------|
| `test` | Esegue i test e genera il report. **Non parte da sola**: si avvia (e si rilancia) con ▶ nella dashboard. Nei log si vedono i test e, alla fine, il riepilogo della copertura |
| `copertura` | Sempre attiva: il link **Report di copertura** apre il report HTML dell'ultima esecuzione (percentuali per classe, righe coperte evidenziate) |

Dopo aver rilanciato `test`, basta ricaricare la pagina del report.

### Da terminale

```bash
scripts/test-coverage.sh
```

Lo script, usato anche dalla risorsa `test`:

1. compila e lancia i test in `TestResults/apphost/build`, una cartella separata, così non sovrascrive
   i file dell'API se è avviata dall'AppHost;
2. raccoglie la copertura con coverlet;
3. crea il report con `reportgenerator` in `TestResults/apphost/report`, escludendo `Migrations/` e `obj/`;
4. stampa il riepilogo (righe e rami coperti) ed esce con l'esito dei test.

Per vedere il report senza Aspire: `PORT=5199 scripts/serve-coverage.sh`, poi `http://localhost:5199`.

`reportgenerator` e `dotnet-serve` sono tool locali (`dotnet-tools.json`): gli script eseguono da soli `dotnet tool restore`.
`TestResults/` è esclusa da Git.

Il numero da guardare è la copertura **senza** `Migrations/` e `obj/`:

- le migrations sono codice generato da EF e da sole sono più della metà delle righe del progetto;
- `obj/` contiene file creati dalla build.

Contarle abbasserebbe molto la percentuale senza dire nulla sulla logica dell'applicazione.

| Data       | Copertura senza migrations | Test |
|------------|----------------------------|------|
| 21/10/2026 | 55%                        | 143  |
| 21/10/2026 | 94% (rami: 84%)            | 250  |
| 08/12/2026 | 88,3% (rami: 73,9%)        | 365  |
| 08/12/2026 | 91,1% (rami: 81,8%)        | 382  |

Restano scoperti soprattutto i rami di `Program.cs` legati all'ambiente (es. il documento OpenAPI, pubblicato solo in sviluppo),
`AppDbContextDesignTimeFactory` (usata solo da `dotnet ef`) e `DatabaseBackupService`, che richiede SQL Server.

---

## 2. Helper per i test

| Helper | Dove | A cosa serve |
|--------|------|--------------|
| `MovimentiTestDb.Crea()` | `Features/Movimenti` | Database in memoria con conto principale e categorie di base (`EnsureCreated` applica i dati di `HasData`) |
| `RicorrenzeServiceTests.Oggi(a, m, g)` | `Features/Ricorrenze` | `FakeTimeProvider` fermo a mezzogiorno UTC del giorno indicato |
| `IdentityTestHost` | `Support` | `UserManager` e `RoleManager` veri di Identity su database in memoria, con i ruoli Admin e Ospite |
| `JobsTestServices` | `BackgroundJobs` | Container di servizi dei background job con database condiviso tra gli scope e orologio finto |

Linee guida:

- per Identity si usa il `UserManager` vero; Moq solo per i rami d'errore difficili da provocare
  (es. ruolo che non si riesce ad assegnare);
- i controller si testano con un `ISender` finto, come in `FattureControllerTests`;
- la data di "oggi" arriva sempre da `TimeProvider`, mai da `DateTime.Now`, così i test non dipendono dal giorno né dal fuso orario.

---

## 3. Cose da sapere

- **InMemory non è SQL Server.** `Contains` distingue le maiuscole (su SQL Server no) e non verifica
  che EF sappia tradurre una query in SQL. Le query nuove con raggruppamenti o espressioni complesse
  vanno provate almeno una volta sul database vero.
- **Worker e .NET 10.** Da .NET 10 tutto `ExecuteAsync` di un `BackgroundService` gira in background:
  quando `StartAsync` ritorna, il timer del worker può non esistere ancora.
  Per questo `WorkersTests` sposta avanti il `FakeTimeProvider` a ogni tentativo finché il job non è stato eseguito,
  invece di spostarlo una volta sola.
