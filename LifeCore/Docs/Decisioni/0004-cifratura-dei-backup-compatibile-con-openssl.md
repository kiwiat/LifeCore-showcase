# ADR 0004 · Cifratura dei backup compatibile con OpenSSL

| | |
|---|---|
| Stato | Accettata, completata da [ADR 0007](0007-mac-dei-backup.md) |
| Data | ottobre 2026 |

## Contesto

I backup vanno su Google Drive, che non è fidato per la riservatezza. Devono restare leggibili anche senza
LifeCore (disaster recovery da un PC vuoto) e uguali tra app e script.

## Decisione

AES-256-CBC con chiave e IV derivati dalla password con **PBKDF2-HMAC-SHA256, 600.000 iterazioni** e salt
casuale, nel formato di `openssl enc` (`Salted__` + salt). Prima di dare il nome definitivo, la copia cifrata
viene decifrata e confrontata (SHA-256) con l'originale.

## Conseguenze

- un backup si decifra con un solo comando `openssl` su qualsiasi sistema;
- app e script producono e leggono gli stessi file;
- **manca l'autenticazione del contenuto**: CBC senza MAC non rileva alterazioni mirate. Risolto in
  dicembre 2026 con un MAC separato (*encrypt-then-MAC*), vedi [ADR 0007](0007-mac-dei-backup.md).

## Alternative considerate

- *AES-GCM*: autentica il contenuto, ma `openssl enc` non lo supporta;
- *age* o *GPG*: formati robusti, ma uno strumento in più da installare sui due computer.
