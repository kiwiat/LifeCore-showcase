# Decisioni architetturali (ADR)

Ogni **Architecture Decision Record** descrive una scelta importante: il contesto, la decisione, le conseguenze
e le alternative scartate. Gli ADR non si riscrivono: se una decisione cambia, se ne aggiunge uno nuovo che
sostituisce il precedente e si aggiorna lo stato di quello vecchio.

| ADR | Decisione | Stato |
|---|---|---|
| [0001](0001-vertical-slice-e-cqrs.md) | Vertical slice con CQRS e MediatR | Accettata |
| [0002](0002-blazor-server-e-api-separata.md) | Blazor Interactive Server con un'API separata | Accettata |
| [0003](0003-backup-come-sincronizzazione.md) | Backup cifrati come meccanismo di sincronizzazione tra computer | Accettata |
| [0004](0004-cifratura-dei-backup-compatibile-con-openssl.md) | Cifratura dei backup compatibile con OpenSSL | Accettata, completata da 0007 |
| [0005](0005-rclone-su-linux.md) | Sincronizzazione con Drive su Linux tramite rclone e systemd | Accettata |
| [0006](0006-migrations-automatiche.md) | Migrations applicate all'avvio e dopo ogni ripristino | Accettata |
| [0007](0007-mac-dei-backup.md) | MAC dei backup cifrati in un file separato, verificabile con OpenSSL | Accettata |

Per un ADR nuovo: copiare uno esistente, usare il numero successivo e linkarlo qui.
