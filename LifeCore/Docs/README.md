# Documentazione di LifeCore

## Progetto e architettura

| Documento | Contenuto |
|---|---|
| [Requisiti](Requisiti.md) | documento di analisi dei requisiti (RAD): attori, casi d'uso, requisiti funzionali e non funzionali, tracciabilità |
| [Processo e gestione](Processo.md) | ciclo di vita, gestione della configurazione, decisioni, rischi di progetto, qualità, lezioni apprese |
| [Architettura](Architettura.md) | obiettivi di qualità, contesto e container (C4), componenti, flussi, distribuzione sui due computer |
| [Decisioni (ADR)](Decisioni/README.md) | le scelte importanti, con alternative e conseguenze |
| [Database](Database.md) | SQL Server, modello, migrations |
| [Job in background](BackgroundJob.md) | ricorrenze, backup, pulizia dei log; come aggiungere un job |
| [Pipeline](Pipeline.md) | CI su GitHub Actions |
| [Piano di test](PianoDiTest.md) | piano secondo IEEE 829: livelli, tecniche, criteri, incidenti, rapporto riassuntivo |
| [Test](Test.md) | strumenti di test e copertura |

## Sicurezza

I documenti di sicurezza (controlli, modello delle minacce, audit e protocollo di ripristino) descrivono
l'installazione reale e restano nel repository privato: non fanno parte di questa vetrina.
Nei documenti qui sotto i loro nomi compaiono come testo, senza link.
| [Autenticazione](Autenticazione.md) | Identity, JWT, ruoli |
| [Intelligenza artificiale](IntelligenzaArtificiale.md) | regole per le future funzionalità con AI |

## Funzionalità

| Documento | Contenuto |
|---|---|
| [Movimenti](Movimenti.md) | conti, movimenti, round-up, saveback, deposito |
| [Candidature](Candidature.md) | scheda, diario, avvisi, regole |
| [Auto](Auto.md) | veicoli, interventi, controlli |
| [Temi](Temi.md) | temi grafici |

## Operatività

| Documento | Contenuto |
|---|---|

## Manutenzione dei documenti

- La documentazione cambia nella **stessa PR** del codice che descrive.
- Una scelta architetturale nuova ha un **ADR**; un rilievo chiuso si segna nell'audit con la PR che lo corregge.
- Il modello delle minacce si rivede quando cambia un confine di fiducia (nuovo servizio esterno, accesso da fuori casa, nuovo utente).
