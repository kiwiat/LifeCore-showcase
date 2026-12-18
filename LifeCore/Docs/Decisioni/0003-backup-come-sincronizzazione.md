# ADR 0003 · Backup cifrati come meccanismo di sincronizzazione tra computer

| | |
|---|---|
| Stato | Accettata |
| Data | ottobre 2026 |

## Contesto

LifeCore si usa da due computer (Mac e Linux) che non sono un server sempre acceso. Un database condiviso in
cloud avrebbe un costo e porterebbe i dati personali fuori casa in chiaro; una replica tra i due SQL Server
richiederebbe che siano accesi insieme.

## Decisione

Ogni computer ha il **suo** SQL Server. I dati passano da un computer all'altro con **backup completi cifrati**
in una cartella sincronizzata con Google Drive. Ogni backup ha un **manifest** (in chiaro: solo conteggi e
checksum per tabella). Confrontando l'**impronta** del database con il manifest più recente e con l'ultimo
allineamento locale, la pagina Gestione Database dice se i dati sono allineati, se l'altro computer è più
avanti o se sono divergenti; in questi casi ricorrenze e backup automatico si fermano.

## Conseguenze

- nessun costo e nessun dato in chiaro fuori dai computer;
- un solo computer alla volta deve essere "quello attivo": lavorare su entrambi crea divergenze da risolvere a mano;
- il ripristino sostituisce tutto il database (niente fusione automatica);
- un backup fatto con una versione più vecchia del codice va completato con le migrations (ADR 0006).

## Alternative considerate

- *database in cloud* (Azure SQL o simili): costo e riservatezza;
- *replica o sincronizzazione per riga*: complessa per due macchine spente a turno.
