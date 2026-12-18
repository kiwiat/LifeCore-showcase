# Candidature

Tiene traccia delle candidature di lavoro e, soprattutto, di **tutto quello che succede dopo**:
tra un riscontro e l'altro passano settimane, e i dettagli (chi ha chiamato, che RAL, che tempi) si dimenticano.

## 1. Dati

| Tabella | Contenuto |
|---------|-----------|
| `Candidature` | Azienda, ruolo, data, stato, priorità 1–5, fonte (`Portale`), **tipo di rapporto**, **cliente finale**, agenzia o headhunter, **referente**, sede, modalità, **km da casa**, **range RAL dell'annuncio**, **RAL indicata da te**, RAL proposta, **condizioni**, **da avvisare**, link e testo dell'annuncio, note |
| `EventiCandidatura` | Il **diario**: data e ora, tipo, persona, testo |
| `DomandeCandidatura` | Le **cose da chiarire** ("contratto indeterminato?"), chiarite o no, con la risposta |
| `RegoleCandidature` | **Le mie regole**: un solo testo, scritto da te |

Diario e domande si cancellano con la candidatura.
Il testo dell'annuncio va copiato quando ci si candida: gli annunci online spariscono.
Le RAL sono lorde annue e si nascondono con l'occhio, come gli altri importi.

### Tipo di rapporto e cliente finale

| Tipo | Cosa significa |
|------|----------------|
| Assunzione diretta | ti assume l'azienda |
| Consulenza | ti assume una società di consulenza che ti manda a lavorare da un **cliente finale** |
| Tramite headhunter | un headhunter cerca per conto dell'azienda, che poi assume direttamente |

Per le consulenze il cliente finale va chiesto **prima** che inviino il CV:
due consulenze che propongono lo stesso cliente sono una doppia candidatura.

## 2. Stati

I valori dell'enum `StatoCandidatura` sono salvati nel database: non si cambiano, se ne aggiungono in fondo.
L'ordine in cui si mostrano è `StatiCandidatura.Ordine`:

| Stato | Quando |
|-------|--------|
| Da valutare | trovata, non ancora inviata |
| Inviata | in attesa di risposta |
| In contatto | ti hanno risposto, prima dei colloqui (fino a dicembre 2026 si chiamava "In valutazione") |
| Nel bacino | consulenza: ti tengono e ti propongono su altre posizioni |
| Colloqui | colloqui in corso |
| Offerta | offerta ricevuta |
| Accettata | offerta accettata |
| Rifiutata | hanno detto di no |
| Ritirata | ti sei ritirato tu |
| Chiusa / nessuna risposta | posizione chiusa o silenzio |

Le ultime quattro sono **concluse** (`StatiCandidatura.Conclusa`): non compaiono tra quelle in corso
e non vanno sollecitate.

## 3. Scheda e diario

Ogni candidatura ha una **scheda** (`/candidature/{id}`):

- **diario**, dalla voce più recente: telefonate, email, messaggi, colloqui e note, con data, ora e persona
  (vengono proposte le persone già nel diario e il referente). I **cambi di stato** li registra l'app da sola
  (anche quello iniziale), dal modulo o dal menu dello stato, e non si eliminano;
- **da chiarire**: domande da spuntare quando sono chiarite, con la risposta;
- condizioni, note e testo dell'annuncio;
- l'**ultima novità** è la data della voce più recente (senza diario, la data della candidatura).

## 4. Le tue regole, controllate dall'app

| Regola | Dove la controlla |
|--------|-------------------|
| Non far mandare il CV due volte allo stesso cliente | modulo (mentre scrivi il cliente) e scheda: avviso rosso se un'altra candidatura **in corso** ha lo stesso cliente finale |
| Non ricandidarsi a vuoto | modulo e scheda: "Hai già N candidature con…" |
| RAL coerente con tutti, senza scendere sotto il range dell'annuncio | modulo: mostra le RAL indicate nelle altre candidature e avvisa se quella nuova è diversa o sotto il minimo dell'annuncio |
| Avvisare gli altri quando si sceglie un'offerta | scheda in stato Offerta o Accettata: elenco delle altre candidature in corso, prima quelle segnate "da avvisare", con il referente |
| Sollecitare dopo 2–3 settimane di silenzio | elenco: "Da sollecitare" sono le candidature in corso (non da valutare) senza novità da più di **14 giorni** |

Il riquadro **Le mie regole**, in cima all'elenco, contiene il testo scritto da te: si apre da solo se non è vuoto.

## 5. Elenco

- **Contatori**: in corso, colloqui, offerte e **da sollecitare** (cliccando, l'elenco mostra solo quelle).
- **Ricerca ovunque**, con Invio: azienda, ruolo, cliente, agenzia, referente, sede, condizioni, note,
  testo dell'annuncio e diario (testi e persone). Cercando si guardano anche le concluse.
- Filtri rapidi (in corso, concluse, tutte) e ordinamento per data, ultimo contatto o priorità.
- Per ogni candidatura: priorità, cose ancora da chiarire, rapporto e cliente, sede con modalità e km, RAL in migliaia.
- Un clic sulla riga apre la scheda.

## 6. Impronta e backup

`EventiCandidatura`, `DomandeCandidatura` e `RegoleCandidature` sono nell'impronta del database
(`scripts/sql/impronta.sql`): viaggiano con i backup e contano nel confronto tra computer.
