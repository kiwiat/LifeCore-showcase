# Linee guida per l'intelligenza artificiale

Regole di progetto per le funzionalità con AI previste in LifeCore (fase 2 delle candidature: valutazione di un
annuncio rispetto al CV, riassunto del diario, bozza di un sollecito). Nessuna è ancora implementata:
questo documento fissa i vincoli **prima** di scrivere codice, così entrano nel modello delle minacce e nei test.

## 1. Tipo di sistema

Non si addestra nessun modello: si usa un **modello linguistico generale** (Claude) tramite API, con il
*prompt* come unico punto di controllo. Molti concetti del machine learning classico cambiano forma, ma restano:

| Concetto | Nel ML classico | In LifeCore |
|---|---|---|
| Pipeline | raccolta, pulizia, addestramento, valutazione, rilascio | selezione dei dati da mandare, prompt, risposta strutturata, verifica, salvataggio |
| Dati di addestramento | dataset etichettato | nessuno: il comportamento dipende dal prompt e dagli esempi nel prompt |
| Valutazione | accuratezza, precisione, richiamo su un test set | un piccolo **insieme di casi di prova** (annunci finti e valutazioni attese) rieseguito a ogni cambio di prompt o di modello |
| Deriva (*drift*) | i dati cambiano nel tempo | il modello del fornitore cambia: si fissa la versione e si ripetono i casi di prova prima di aggiornarla |
| Monitoraggio | metriche in produzione | log di durata, costo in token ed errori; **mai** il contenuto inviato |

## 2. Principi

1. **Un umano decide.** L'AI suggerisce (un punteggio, una bozza); la candidatura la invia l'utente, il
   messaggio lo spedisce l'utente. Nessuna azione automatica verso l'esterno.
2. **Spiegabilità.** Ogni punteggio arriva con le ragioni (punti di forza, cose mancanti, citazioni
   dall'annuncio). Un numero senza motivazione non si mostra.
3. **Minimizzazione dei dati.** Si manda solo ciò che serve: il testo dell'annuncio e il CV. Mai i dati
   economici, i nomi e i contatti dei recruiter, le note del diario non pertinenti.
4. **Consenso esplicito.** La funzione è disattivata di default; la prima volta la UI dice quali dati escono e verso chi.
5. **Bias e correttezza.** Il modello può sovrastimare profili simili agli esempi o penalizzare percorsi
   non lineari. Il prompt non usa età, genere, provenienza o altri dati personali non pertinenti; i casi di
   prova includono profili diversi per accorgersi di distorsioni.
6. **Limiti dichiarati.** La UI dice che la valutazione può sbagliare e non sostituisce il giudizio di chi legge.
7. **Robustezza al contenuto ostile.** Un annuncio è testo di terzi: può contenere istruzioni che cercano di
   cambiare il comportamento del modello (*prompt injection*). Il testo dell'annuncio va trattato come dato,
   la risposta va validata contro uno schema (JSON con campi e intervalli attesi) e mai eseguita o resa come HTML.

## 3. Sicurezza e architettura

| Aspetto | Regola |
|---|---|
| Chiave API | negli user-secrets come gli altri segreti (Sicurezza.md), mai nella UI |
| Chiamate | solo dall'API, in un servizio dedicato dietro un'interfaccia (sostituibile nei test con un finto) |
| Confine di fiducia nuovo | il fornitore AI diventa un sistema esterno che vede dati personali: aggiornare ModelloMinacce.md |
| Dati salvati | il risultato (punteggio, ragioni, versione del modello, data), non il prompt completo |
| Costi | limite di chiamate al giorno; durata e token nei log |
| Errori | fallire in modo sicuro: senza AI la candidatura funziona esattamente come prima |

## 4. Governance

Prima di attivare una funzione AI:

- [ ] scheda della funzione: scopo, dati inviati, fornitore, versione del modello;
- [ ] casi di prova scritti e superati;
- [ ] modello delle minacce aggiornato (nuovo confine, prompt injection);
- [ ] interruttore per disattivarla e testo di consenso nella UI;
- [ ] ADR che motiva la scelta del fornitore e del modello.
