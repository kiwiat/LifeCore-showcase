# ADR 0001 · Vertical slice con CQRS e MediatR

| | |
|---|---|
| Stato | Accettata |
| Data | settembre 2026 |

## Contesto

L'API doveva crescere un'area alla volta (fatture, poi movimenti, ricorrenze, auto, candidature) senza che ogni
area nuova toccasse le altre. Un'architettura a strati classica (controller → servizi → repository) sparge ogni
funzionalità su più cartelle e tende a far crescere servizi enormi e condivisi.

## Decisione

Ogni funzionalità è una **vertical slice** in `Features/<Area>/`: un record per comando o query, il suo handler,
il suo validatore. I controller sono sottili e inoltrano a **MediatR**. Le regole trasversali stanno in
*pipeline behaviors*: `ValidationBehavior` (FluentValidation prima di ogni handler) e `LoggingBehavior`
(durata, span OpenTelemetry).

## Conseguenze

- una funzionalità si legge in pochi file vicini e si testa da sola (handler con database InMemory);
- validazione e log non si dimenticano: sono applicati a tutte le richieste;
- qualche duplicazione tra slice (accettata: costa meno dell'accoppiamento);
- MediatR aggiunge un'indirezione: per navigare il codice si parte dal record del comando.

## Alternative considerate

- *strati classici con servizi*: più familiare, ma accoppia le aree;
- *minimal API senza MediatR*: meno codice, ma validazione e log da ripetere in ogni endpoint.
