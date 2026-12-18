# ADR 0005 · Sincronizzazione con Drive su Linux tramite rclone e systemd

| | |
|---|---|
| Stato | Accettata |
| Data | ottobre 2026 |

## Contesto

Sul Mac Google Drive per desktop sincronizza una cartella locale. Per Linux non esiste un client ufficiale.

## Decisione

Su Linux **rclone bisync** tiene allineata `~/GoogleDrive/LifeCoreBackup` con `Il mio Drive/LifeCoreBackup`,
avviato da un **timer systemd** ogni 5 minuti e subito dall'app quando si preme *Controlla* o *Esegui backup*.
L'app riconosce rclone dal file `.sincronizzazione-rclone` e mostra quando la sincronizzazione è ferma.

## Conseguenze

- app e script leggono e scrivono una cartella locale come sul Mac, senza conoscere rclone;
- la cartella viene usata solo se esiste già, così un backup non finisce in una cartella che nessuno sincronizza;
- serve un client OAuth proprio: in modalità di test il token scade ogni 7 giorni (rilievo S-07);
- `bisync` propaga anche le cancellazioni, con il blocco di sicurezza oltre la metà dei file.

## Alternative considerate

- *`rclone mount`*: se il mount manca, l'app scriverebbe in una cartella vuota credendo di salvare su Drive;
- *client di terze parti a pagamento*: costo e un altro fornitore.
