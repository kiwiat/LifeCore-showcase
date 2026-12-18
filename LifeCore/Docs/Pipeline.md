# Pipeline CI (GitHub Actions)

La pipeline controlla automaticamente ogni modifica pushata su GitHub.
Non pubblica né installa l'applicazione: verifica soltanto che il codice sia sano.

File: `.github/workflows/ci.yml`

---

## 1. Quando parte

- A ogni **push**, su qualsiasi branch.
- A ogni **Pull Request** verso `master`.

---

## 2. Dove gira

Su una macchina Linux temporanea (`ubuntu-latest`) messa a disposizione da GitHub.
Viene creata da zero a ogni esecuzione e distrutta alla fine.

Non tocca i computer di sviluppo né i loro database.

Insieme alla macchina viene avviato un **SQL Server 2022 usa e getta**.
Le credenziali scritte nel file della pipeline valgono solo per quel database temporaneo.

---

## 3. Cosa fa

| # | Passaggio          | Cosa verifica                                                                 |
|---|--------------------|-------------------------------------------------------------------------------|
| 1 | Checkout + .NET 10 | Scarica il codice del commit e installa l'SDK.                                |
| 2 | Restore            | Scarica i pacchetti NuGet. **Fallisce** se un pacchetto ha una vulnerabilità nota. |
| 3 | Build              | Compila la solution in Release. **Fallisce anche con un solo warning.**       |
| 4 | Attesa SQL Server  | Aspetta che il database temporaneo sia pronto (massimo circa un minuto).      |
| 5 | Migrazioni         | Crea `LifeCoreDb` da zero applicando tutte le migrations EF.                  |
| 6 | Test               | Esegue tutti i test di `LifeCoreTests` raccogliendo la copertura.             |
| 7 | Copertura          | Pubblica `coverage.cobertura.xml` come artefatto **copertura** della run (14 giorni). |

### Sicurezza della catena di fornitura (audit S-11)

- le action sono fissate per **SHA del commit** (il tag è nel commento): un tag spostato non cambia ciò che gira;
- l'immagine di SQL Server è fissata per **digest**; si aggiorna a mano insieme a quella dei due computer;
- il token della pipeline ha solo `contents: read`;
- **Dependabot** (`.github/dependabot.yml`) apre ogni settimana le PR di aggiornamento di NuGet e delle action;
- **CodeQL** (`.github/workflows/codeql.yml`) analizza il C# a ogni push su `master` e `develop`, sulle PR
  e ogni lunedì; gli avvisi sono nella scheda *Security* del repository.

Se tutti i passaggi riescono, il commit è segnato con ✅. Al primo errore la pipeline si ferma e il commit è segnato con ❌.

### Configurazione usata in CI

L'API legge la configurazione da variabili d'ambiente al posto degli user-secrets:

| Variabile                              | Uso                                   |
|----------------------------------------|---------------------------------------|
| `ConnectionStrings__DefaultConnection` | SQL Server temporaneo                 |
| `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience` | Token JWT (valori di test)        |
| `Identity__AdminEmail`, `Identity__AdminPassword` | Admin creato dal seeder (valori di test) |

Le migrations usano `AppDbContextDesignTimeFactory` (vedi `Database.md`), quindi funzionano anche se il database non esiste ancora.

---

## 4. Come vedere il risultato

1. Aprire https://github.com/kiwiat/LifeCore/actions
2. Ogni riga **CI** corrisponde a un push:
   - 🟡 in esecuzione
   - ✅ superata
   - ❌ fallita
3. Aprire la riga, poi il job **build-and-test**, per vedere i passaggi e il log di ognuno.

Lo stesso simbolo compare accanto al commit nella pagina del repository e nella sezione dei controlli delle Pull Request.

Da terminale, con la GitHub CLI:

```bash
gh run watch
```

---

## 5. Cosa fare se fallisce

| Passaggio fallito | Causa probabile                                          | Come verificarlo in locale |
|-------------------|----------------------------------------------------------|----------------------------|
| Restore           | Vulnerabilità nota in un pacchetto (warning `NU190x`)   | `dotnet restore -warnaserror`, poi aggiornare il pacchetto indicato |
| Build             | Un warning o un errore di compilazione                   | `dotnet build -c Release -warnaserror` |
| Migrazioni        | Una migration non si applica su un database vuoto        | `dotnet ef database update` su un database nuovo |
| Test              | Un test non passa                                        | `dotnet test` |

> I warning di vulnerabilità possono comparire anche senza modifiche al codice, quando viene pubblicata una nuova segnalazione su un pacchetto già in uso.
> È voluto: la pipeline segnala il problema finché il pacchetto non viene aggiornato.
