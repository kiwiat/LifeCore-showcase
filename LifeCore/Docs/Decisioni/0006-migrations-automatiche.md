# ADR 0006 · Migrations applicate all'avvio e dopo ogni ripristino

| | |
|---|---|
| Stato | Accettata |
| Data | novembre 2026 |

## Contesto

Con due computer è facile fare un pull con migrations nuove e dimenticare `dotnet ef database update`, oppure
ripristinare un backup fatto con una versione più vecchia: in entrambi i casi il codice cerca tabelle che non esistono.

## Decisione

All'avvio l'API applica le migrations mancanti **dopo** una copia `_pre-migrations`; se la copia non riesce
l'API non parte. Dopo un ripristino dalla pagina le applica subito, senza altra copia (i dati sono nel backup
appena ripristinato). Si disattivano con `Migrazioni:AllAvvio = false`, come fanno i test che avviano l'API.

## Conseguenze

- dopo un pull basta avviare l'app;
- una migration distruttiva sarebbe applicata senza conferma: la copia di sicurezza è il paracadute,
  e le migrations vanno riviste in PR;
- l'avvio è più lento solo quando ci sono migrations da applicare.

## Alternative considerate

- *migrations solo a mano*: più controllo, ma l'errore di oggi si ripete;
- *bundle di migrations in CI*: utile con un ambiente di produzione, che qui non c'è.
