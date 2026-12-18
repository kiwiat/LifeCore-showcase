# ADR 0007 · MAC dei backup cifrati, verificabile con OpenSSL

| | |
|---|---|
| Stato | Accettata |
| Data | dicembre 2026 |
| Rilievo | S-04 (Audit-2026-12.md) |

## Contesto

I backup su Drive sono cifrati con AES-256-CBC nel formato di `openssl enc` ([ADR 0004](0004-cifratura-dei-backup-compatibile-con-openssl.md)).
CBC protegge la riservatezza ma non l'integrità: chi può scrivere su Drive può alterare un file in modo
controllato, e al ripristino se ne accorgerebbero solo il padding o i checksum di SQL Server, che non sono
pensati contro modifiche intenzionali. Il vincolo resta lo stesso: un backup deve potersi verificare e
decifrare con i soli strumenti standard, anche senza LifeCore.

## Decisione

*Encrypt-then-MAC* con un file separato:

- accanto a `X.bak.enc` c'è `X.bak.enc.mac`, una riga `v1 <salt> <hmac>`;
- `salt`: 8 byte casuali, diversi da quelli della cifratura;
- chiave del MAC: i primi 32 byte di PBKDF2-HMAC-SHA256(password, salt, 600.000), cioè la chiave AES che
  `openssl enc -aes-256-cbc -md sha256 -pbkdf2 -iter 600000 -S <salt> -P` stampa, scritta in esadecimale
  maiuscolo e usata come testo;
- `hmac`: HMAC-SHA256 dell'intero file cifrato, in esadecimale minuscolo (`openssl dgst -sha256 -hmac <chiave>`);
- l'app (`CifraturaBackup`) e gli script (`mac_of`, `write_mac`, `verify_mac` in `scripts/_common.sh`)
  producono e verificano lo stesso file; il ripristino verifica **prima** di decifrare;
- un backup senza `.mac` si rifiuta, salvo `Backup:AccettaSenzaMac=true` (app) o
  `LIFECORE_ACCETTA_SENZA_MAC=1` (script): serve solo per i backup creati prima di questa decisione.

## Conseguenze

- un file alterato, o cifrato con un'altra password, si riconosce prima che arrivi a SQL Server;
- il formato del `.bak.enc` non cambia: i backup vecchi si decifrano come prima;
- un file in più per ogni backup, ruotato insieme al `.bak.enc` e al manifest;
- un altro PBKDF2 da 600.000 iterazioni per backup e ripristino (meno di un secondo);
- negli script la chiave del MAC compare per un istante tra gli argomenti di `openssl dgst`: non è la password,
  vale solo per quel file, ed è visibile solo all'utente stesso su un computer personale;
- chi ha la password può ancora creare un backup falso con un MAC valido: il MAC protegge da chi ha accesso
  a Drive, non da chi conosce la password (vedi S-03).

## Alternative considerate

- *AES-GCM con un formato proprio*: autentica nativamente, ma `openssl enc` non lo supporta e il ripristino
  senza LifeCore richiederebbe uno strumento in più;
- *MAC nel manifest JSON*: un file in meno, ma gli script dovrebbero leggere JSON senza `jq`;
- *firma digitale (GPG, minisign)*: distingue anche chi ha creato il file, ma aggiunge chiavi da gestire sui due computer.
