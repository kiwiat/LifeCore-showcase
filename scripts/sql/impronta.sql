-- Impronta del contenuto del database LifeCore: righe e checksum di ogni tabella con dati dell'utente.
-- Unica fonte usata sia dall'app (Gestione Database) sia da scripts/db-backup.sh e db-restore.sh:
-- se l'impronta di due database coincide, contengono gli stessi dati.
--
-- Escluse le tabelle che cambiano da sole (Logs, storico e stato dei background job),
-- altrimenti due database con gli stessi dati risulterebbero sempre diversi.
-- Una tabella nuova con dati dell'utente va aggiunta qui.
--
-- Risultato: Tabella | Righe | Impronta
SELECT 'Fatture' AS Tabella, COUNT_BIG(*) AS Righe, ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) AS Impronta FROM Fatture
UNION ALL SELECT 'Movimenti', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Movimenti
UNION ALL SELECT 'Categorie', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Categorie
UNION ALL SELECT 'Conti', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Conti
UNION ALL SELECT 'ProfittiDeposito', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM ProfittiDeposito
UNION ALL SELECT 'Ricorrenze', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Ricorrenze
UNION ALL SELECT 'MovimentiDaConfermare', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM MovimentiDaConfermare
UNION ALL SELECT 'Candidature', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Candidature
UNION ALL SELECT 'EventiCandidatura', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM EventiCandidatura
UNION ALL SELECT 'DomandeCandidatura', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM DomandeCandidatura
UNION ALL SELECT 'RegoleCandidature', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM RegoleCandidature
UNION ALL SELECT 'Veicoli', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM Veicoli
UNION ALL SELECT 'LettureKm', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM LettureKm
UNION ALL SELECT 'InterventiVeicolo', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM InterventiVeicolo
UNION ALL SELECT 'VociControllo', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM VociControllo
UNION ALL SELECT 'ControlliVeicolo', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM ControlliVeicolo
UNION ALL SELECT 'EsitiControllo', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM EsitiControllo
UNION ALL SELECT 'OggettiABordo', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM OggettiABordo
UNION ALL SELECT 'Utenti', COUNT_BIG(*), ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0) FROM AspNetUsers
ORDER BY Tabella;
