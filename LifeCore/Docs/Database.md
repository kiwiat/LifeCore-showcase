# Database

## 1. Panoramica

L'applicazione utilizza **SQL Server** come database relazionale.

Il database applicativo è:

`LifeCoreDb`

L'accesso al database avviene tramite:

- **Entity Framework Core** per la persistenza e l'accesso ai dati;
- **AppDbContext** come DbContext principale;
- **SQL Server 2022** come database engine;
- **Docker** per l'esecuzione locale dell'istanza SQL Server.

L'architettura locale prevede quindi:

```text
LifeCore API
       │
       │ Entity Framework Core
       ▼
   AppDbContext
       │
       │ SQL Server
       ▼
   SQL Server 2022
       │
       ├── Database files
       │
       └── Backup files
```

---

## 2. SQL Server tramite Docker

In ambiente locale SQL Server viene eseguito all'interno di un container Docker.

Il container utilizzato dal progetto è:

```text
Nome: sqlserver
Immagine: mcr.microsoft.com/mssql/server:2022-latest
Porta: 1433
```

La porta `1433` del container viene esposta sulla porta `1433` dell'host.

Questo permette all'applicazione ASP.NET Core, eseguita direttamente sulla macchina host, di collegarsi a SQL Server tramite la relativa connection string.

### Verifica del container

Per verificare che SQL Server sia in esecuzione:

```bash
docker ps
```

Per visualizzare i log del container:

```bash
docker logs sqlserver
```

---

## 3. Persistenza dei dati

Il container SQL Server non deve essere considerato come il luogo in cui conservare permanentemente i dati.

Se il container viene eliminato, il filesystem interno del container può essere perso.

Per questo motivo i dati di SQL Server sono stati separati dal ciclo di vita del container tramite un **Docker volume**.

Il volume utilizzato è:

```text
sqlserver-data
```

ed è montato nel container in:

```text
/var/opt/mssql/data
```

La struttura è quindi:

```text
Docker host
    │
    ▼
sqlserver-data
    │
    ▼
/var/opt/mssql/data
    │
    ├── master.mdf
    ├── ...
    └── LifeCoreDb.mdf
```

Il volume permette di ricreare o sostituire il container mantenendo i database presenti.

### Verifica del volume

```bash
docker volume ls
```

Per visualizzare i dettagli:

```bash
docker volume inspect sqlserver-data
```

---

## 4. Database backup

Il progetto utilizza un secondo tipo di persistenza per i backup.

La directory:

```text
DBBackup/
```

presente nella root della solution viene montata nel container SQL Server come:

```text
/var/opt/mssql/backup
```

La configurazione è quindi:

```text
Host
└── <repository>
    └── DBBackup
        └── LifeCoreDb.bak
                ▲
                │ bind mount
                ▼
Container
└── /var/opt/mssql/backup
    └── LifeCoreDb.bak
```

A differenza del database principale, il backup viene mantenuto direttamente sul filesystem dell'host.

Questo permette di accedere al file `.bak` senza entrare nel container.

---

## 5. Differenza tra database e backup

Il database e il backup hanno scopi differenti.

### Database

Il database operativo è costituito dai file utilizzati direttamente da SQL Server.

Questi file sono persistiti tramite:

```text
sqlserver-data
```

### Backup

Il backup è un file `.bak` prodotto da SQL Server tramite il comando:

```sql
BACKUP DATABASE
```

Il backup viene salvato in:

```text
DBBackup/LifeCoreDb.bak
```

Il backup **non è una semplice copia del file `.mdf`**.

È un backup SQL Server che può essere verificato e utilizzato per un eventuale ripristino del database.

---

## 6. Entity Framework Core

L'applicazione utilizza **Entity Framework Core** per interagire con SQL Server.

Il punto centrale dell'accesso ai dati è:

```text
AppDbContext
```

Le entity del dominio vengono mappate sulle relative tabelle SQL Server tramite la configurazione di Entity Framework Core.

Le modifiche allo schema del database vengono gestite tramite **migration**.

Esempio:

```bash
dotnet ef migrations add NomeMigration
```

Per applicare le migration:

```bash
dotnet ef database update
```

Le migration permettono di mantenere sincronizzati il modello applicativo e lo schema del database.

Alcune migration inseriscono anche dati di base tramite `HasData`:
ad esempio `AddMovimenti` crea il conto principale e le categorie predefinite (vedi `Movimenti.md`).

### Come `dotnet ef` si collega al database

Gli strumenti EF Core non avviano l'API: creano l'`AppDbContext` tramite `AppDbContextDesignTimeFactory` (in `LifeCore/Data/`).

La factory legge la connection string `ConnectionStrings:DefaultConnection`, in ordine:

1. user-secrets del progetto `LifeCore` (sviluppo su Mac e Linux);
2. variabile d'ambiente `ConnectionStrings__DefaultConnection` (pipeline CI).

In questo modo le migration funzionano anche quando il database non esiste ancora: `database update` lo crea da zero.
Avviando l'API, invece, Serilog cercherebbe subito di creare la tabella `Logs` e fallirebbe, perché il database non c'è.

---

## 7. Configurazione degli intervalli dei Background Job

Gli intervalli dei background job sono rappresentati nell'applicazione tramite:

```csharp
TimeSpan
```

SQL Server non utilizza direttamente il tipo `time` per questa proprietà, perché `time` rappresenta un orario e non un intervallo superiore alle 24 ore.

La proprietà `Interval` viene quindi convertita in **ticks** e salvata nel database come:

```text
BIGINT
```

La conversione è configurata tramite Entity Framework Core:

```csharp
entity.Property(e => e.Interval)
    .HasConversion(
        interval => interval.Ticks,
        ticks => TimeSpan.FromTicks(ticks))
    .HasColumnType("bigint")
    .IsRequired();
```

In questo modo l'applicazione continua a utilizzare:

```csharp
TimeSpan
```

mentre SQL Server memorizza il relativo numero di ticks.

Questo permette di rappresentare intervalli come:

```text
1 minuto
24 ore
48 ore
7 giorni
```

senza essere vincolati al limite di `23:59:59` del tipo SQL Server `time`.

---

## 8. Backup automatico

Il backup del database è integrato nel sistema di **Background Jobs** dell'applicazione.

Il job è identificato da:

```text
database-backup
```

e utilizza:

```text
DatabaseBackupService
```

Il servizio esegue direttamente su SQL Server:

```sql
BACKUP DATABASE [LifeCoreDb]
TO DISK = N'/var/opt/mssql/backup/LifeCoreDb.bak'
WITH INIT;
```

L'opzione:

```text
WITH INIT
```

permette di sovrascrivere il precedente backup nello stesso file.

Il flusso è:

```text
BackgroundJobRunner
        │
        ▼
DatabaseBackupService
        │
        ▼
SQL Server
        │
        │ BACKUP DATABASE
        ▼
/var/opt/mssql/backup/LifeCoreDb.bak
        │
        │ bind mount
        ▼
DBBackup/LifeCoreDb.bak
```

L'esecuzione del job viene inoltre registrata nella tabella:

```text
BackgroundJobExecutions
```

permettendo di mantenere lo storico di:

- data e ora di avvio;
- data e ora di completamento;
- durata;
- esito;
- eventuale errore;
- esecuzione manuale o automatica.

---

## 9. Permessi del backup

SQL Server all'interno del container viene eseguito con l'utente:

```text
UID: 10001
GID: 10001
```

La directory utilizzata per i backup deve quindi essere scrivibile dal processo SQL Server.

In caso di errore:

```text
Operating system error 5 (Access is denied.)
```

è necessario verificare i permessi della directory `DBBackup`.

Esempio:

```bash
sudo chown -R 10001:10001 DBBackup
```

e:

```bash
sudo chmod 755 DBBackup
```

Dopo la modifica è possibile verificare i permessi con:

```bash
ls -ld DBBackup
```

---

## 10. Verifica del backup

È possibile verificare che il file di backup sia stato aggiornato direttamente dall'host:

```bash
ls -lh DBBackup/LifeCoreDb.bak
```

Per visualizzare anche timestamp e permessi:

```bash
stat DBBackup/LifeCoreDb.bak
```

Una verifica più approfondita può essere eseguita direttamente da SQL Server tramite:

```sql
RESTORE VERIFYONLY
FROM DISK = '/var/opt/mssql/backup/LifeCoreDb.bak';
```

Questo permette di verificare che il file contenga un backup SQL Server valido.

---

## 11. Comandi Docker utili

### Verificare i container

```bash
docker ps
```

### Visualizzare i container, inclusi quelli terminati

```bash
docker ps -a
```

### Visualizzare i log di SQL Server

```bash
docker logs sqlserver
```

### Accedere al container

```bash
docker exec -it sqlserver bash
```

### Verificare la directory dei backup

```bash
docker exec sqlserver ls -lh /var/opt/mssql/backup
```

### Verificare i volumi

```bash
docker volume ls
```

### Ispezionare il volume del database

```bash
docker volume inspect sqlserver-data
```

---

## 12. Troubleshooting

### SQL Server non si avvia

Controllare:

```bash
docker ps -a
```

e:

```bash
docker logs sqlserver
```

---

### Il database non è disponibile

Verificare che il container sia in esecuzione:

```bash
docker ps
```

e che SQL Server abbia completato l'avvio nei log:

```bash
docker logs sqlserver
```

---

### Backup fallisce con `Access is denied`

Verificare i permessi:

```bash
ls -ld DBBackup
```

Il processo SQL Server deve poter scrivere nella directory.

---

### Il backup non viene aggiornato

Controllare:

```bash
ls -lh DBBackup/LifeCoreDb.bak
```

e:

```bash
stat DBBackup/LifeCoreDb.bak
```

Controllare inoltre lo storico del job:

```text
GET /api/background-jobs/database-backup/executions
```

---

## 13. Considerazioni sulla sicurezza

Le credenziali di SQL Server e gli altri secret **non devono essere inseriti nella documentazione o nel repository**.

La documentazione deve utilizzare placeholder, ad esempio:

```text
MSSQL_SA_PASSWORD=<password>
```

I secret devono essere forniti tramite configurazione locale o variabili d'ambiente.

Il file `.bak` contiene una copia del database e deve quindi essere trattato come un dato sensibile.

1. Password configurata nel container Docker:

   docker inspect sqlserver --format '{{range .Config.Env}}{{println .}}{{end}}' | grep -Ei 'PASSWORD|PWD|MSSQL'

Questo ti mostra le variabili d'ambiente del container, inclusa eventualmente MSSQL_SA_PASSWORD.

2. Connection string/configurazione del progetto
   Dalla root della solution:


grep -nEi 'Password=|Pwd=|MSSQL_SA_PASSWORD' appsettings*.json docker-compose*.yml docker-compose*.yaml 2>/dev/null

Questo cerca nelle configurazioni del progetto eventuali connection string e credenziali.