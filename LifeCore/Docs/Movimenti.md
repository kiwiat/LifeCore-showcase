# Movimenti (entrate, uscite e saldo)

Registra tutto il denaro che entra ed esce dal conto e ne calcola il saldo.
Pagina UI: **Movimenti** (`/movimenti`), visibile solo al ruolo **Admin**.

---

## 1. Modello dati

| Tabella     | Contenuto |
|-------------|-----------|
| `Movimenti` | Ogni entrata, uscita o trasferimento: tipo, data, importo, descrizione, categoria, conto (e conto di arrivo), note, origine, fattura collegata, round-up e saveback |
| `Categorie` | Categorie dei movimenti; ognuna vale **solo** per un tipo (entrate, uscite o trasferimenti) |
| `Conti`     | Conto liquidità (`Id = 1`, "Conto principale") e deposito ETF (`Id = 2`), ognuno con saldo iniziale e data |

Regole principali:

- l'**importo è sempre positivo** (vincolo `CK_Movimenti_Importo`): il segno lo dà il tipo (`Entrata = 1`, `Uscita = 2`, `Trasferimento = 3`);
- solo i trasferimenti hanno un conto di arrivo, diverso da quello di partenza (vincolo `CK_Movimenti_Trasferimento`);
- la categoria deve essere dello **stesso tipo** del movimento (controllato dal validator);
- una categoria usata da un movimento non può essere cancellata (`Restrict`);
- le categorie di base e il conto principale sono creati dalla migration `AddMovimenti` (`HasData`).

Categorie di base:

| Uscite | Entrate | Trasferimenti |
|--------|---------|---------------|
| Casa, **Bollette** (`Id = 2`), Spesa alimentare, Trasporti, Ristoranti, Abbonamenti, Salute, Svago, Shopping, Altro, **Auto** (`Id = 17`) | Stipendio, Rimborsi, Regali, Altro | **Investimento** (`Id = 15`), Giroconto |

---

## 2. Conti, saldi e patrimonio

| Conto | Tipo | Cosa contiene |
|-------|------|---------------|
| **Conto principale** | Liquidità | stipendio, spese, fatture: deve coincidere con il conto della banca |
| **Deposito ETF** | Investimento | il **capitale versato** negli ETF (PAC, round-up, saveback), **non** il valore di mercato |

Il valore di mercato del deposito oscilla ogni giorno e resta nell'app della banca: LifeCore segue solo
quello che versi tu. Così il "versato" di LifeCore e l'"investito" mostrato dalla banca devono coincidere,
ed è un controllo naturale.

Nessun saldo viene salvato: è calcolato a ogni richiesta (`CalcoloSaldi`).

```text
saldo = saldo iniziale + entrate - uscite + trasferimenti ricevuti - trasferimenti inviati
        - round-up delle spese pagate dal conto
        + round-up e saveback ricevuti            (solo deposito)

patrimonio = somma dei saldi dei conti
```

### Saldo iniziale e data

Ogni conto ha un **saldo iniziale** con una **data** (facoltativa), dalla matita sulla sua card in Movimenti.
Il saldo vale **a fine giornata**: i movimenti di quel conto **fino alla data compresa non contano**,
perché sono già nella cifra (per esempio i round-up pagati lo stesso giorno in cui si legge l'investito in banca).

Esempio, per partire con il deposito: si legge oggi la cifra **investita** nell'app della banca
(es. 8.650 € al 1° novembre) e la si inserisce con la data di oggi. I round-up registrati prima di oggi
sono già dentro quella cifra e non vengono contati due volte.

Se poi la banca investe soldi che LifeCore non ha contato (per esempio round-up e saveback di pagamenti
precedenti alla data, ancora in attesa quando si era letta la cifra), il **＋** sulla card del deposito
li **aggiunge al capitale versato**: somma l'importo al saldo iniziale e lascia la data com'è.
Il conto principale non cambia e non serve ricalcolare il versato togliendo il profitto.

### Profitto del deposito

Il valore di mercato degli ETF oscilla: LifeCore non lo segue da solo, ma puoi inserire ogni tanto
il **profitto** (o la perdita, negativa) che vedi nell'app della banca, dal pulsante 📈 sulla card del deposito.

- è **solo informativo**: non crea movimenti e non cambia il versato;
- il **valore** del deposito è `versato + ultimo profitto`, e il **patrimonio** usa il valore;
  la card del patrimonio mostra anche "di cui profitto";
- si inserisce il profitto e non il valore perché resta valido anche dopo un PAC:
  il valore si ricalcola da solo sul versato nuovo;
- la perdita non può superare il versato (un ETF non vale meno di zero);
- risparmio, investimenti e statistiche **restano sul versato**: misurano quanto metti da parte tu, non il mercato;
- ogni aggiornamento è una riga nuova in `ProfittiDeposito` (vale l'ultimo, gli altri sono lo storico);
  se l'ultimo ha più di 30 giorni la data compare evidenziata.

### Trasferimenti

Un **trasferimento** sposta soldi tra due conti propri: non è né un'entrata né una spesa, e non cambia il patrimonio.
Il caso tipico è il **PAC**: dal conto principale al deposito ETF, categoria *Investimento*,
da creare come **ricorrenza** mensile automatica (pagina Ricorrenze, tipo *Trasferimento*).
Un disinvestimento è il trasferimento al contrario.

---

## 3. Round-up

La banca arrotonda ogni pagamento con carta all'euro successivo e investe la differenza in ETF;
se l'importo è già tondo mette da parte un euro intero.
Nell'app basta la spunta **Applica round-up** sulle uscite: il resto è calcolato.

| Pagamento | Round-up |
|-----------|----------|
| 14,20 €   | 0,80 €   |
| 14,95 €   | 0,05 €   |
| 15,00 €   | 1,00 €   |

Regole:

- il round-up **non è una spesa**: le uscite e le categorie restano quelle reali (14,30 €, non 15 €);
- **esce dal conto** ed **entra nel deposito ETF**: il saldo della liquidità coincide con quello della banca
  e il patrimonio non cambia;
- nelle statistiche è **risparmio investito**: è già compreso nel risparmio del mese (entrate − uscite)
  e viene mostrato a parte ("di cui investiti con il round-up", card "Round-up investiti" per mese, anno e da sempre);
- vale solo per le **uscite**: sulle entrate la spunta viene ignorata;
- l'importo è salvato sul movimento (`RoundUp`) e ricalcolato a ogni modifica; un vincolo (`CK_Movimenti_RoundUp`) lo tiene tra 0 e 1 € compreso;
- gli investimenti volontari in ETF **non** si registrano: l'app segue solo il round-up, perché è automatico.

Valori predefiniti della spunta:

| Dove | Default |
|------|---------|
| Nuova uscita inserita a mano | spuntata (di solito è un pagamento con carta) |
| Nuova ricorrenza | non spuntata (affitto e rate vanno spesso con bonifico); passa ai movimenti generati e alle proposte |
| Fattura pagata | mai |
| Movimenti esistenti prima della migration `AddRoundUp` | non spuntata: si può aggiungere a mano modificandoli |

Una proposta da confermare con round-up lo calcola sull'importo **confermato**, non su quello proposto.

La regola di calcolo è tutta in `Features/Movimenti/RoundUp.cs`: se la banca cambia regola
(un minimo, un moltiplicatore), si cambia solo lì, insieme al vincolo se il massimo supera 1 €.

---

## 3b. Saveback

Con il saveback la banca versa nel deposito ETF l'**1%** di ogni pagamento con carta.
Spunta **Applica saveback** sulle uscite (e sulle ricorrenze di uscita), come il round-up.

| Pagamento | Saveback |
|-----------|----------|
| 14,30 €   | 0,14 €   |
| 49,90 €   | 0,50 €   |

- a differenza del round-up **non esce dal conto**: è denaro in più, regalato dalla banca, che entra nel deposito;
- quindi **fa crescere il patrimonio** e nelle statistiche conta come **risparmio**;
- l'importo è salvato sul movimento (`Saveback`) e ricalcolato a ogni modifica;
- spuntato di default per le nuove uscite inserite a mano, come il round-up;
- la percentuale è in `Features/Movimenti/Saveback.cs`. Eventuali tetti mensili della banca non sono gestiti.

---

## 4. Fatture pagate

Premendo **Paga** su una fattura viene creato automaticamente un movimento:

| Campo       | Valore |
|-------------|--------|
| Tipo        | Uscita |
| Data        | giorno del pagamento |
| Importo     | importo della fattura |
| Categoria   | Bollette |
| Descrizione | `Fattura <Tipo> <AAAA/MM>` |
| Origine     | `Fattura` (badge "Fattura" nella tabella) |

Casi particolari:

- le fatture inserite **già pagate** o segnate pagate dalla **modifica** non creano movimenti (sono considerate storiche);
- una fattura ha al massimo **un** movimento (indice univoco su `FatturaId`): se viene rimessa "da pagare" e ripagata, il movimento non si duplica;
- eliminando la fattura il movimento **resta** (i soldi sono comunque usciti), con `FatturaId = NULL`;
- eliminando il movimento la fattura **resta pagata**.

---

## 5. Ricorrenze

Pagina UI: **Ricorrenze** (`/ricorrenze`). Una ricorrenza descrive un movimento che si ripete:
rate, stipendio, affitto, abbonamenti, assicurazione.
Può essere anche un **trasferimento** tra conti (es. il PAC verso il deposito ETF), e per le uscite
può avere round-up e saveback, che passano ai movimenti generati.

| Campo | Significato |
|-------|-------------|
| Frequenza | **Mensile** o **Annuale** |
| Prima scadenza | Da qui si ricavano il giorno (e il mese, se annuale) di tutte le scadenze |
| Fine | Mai, dopo **N** scadenze (es. 10 rate) oppure in una data |
| Modalità | **Automatica**: il movimento viene registrato da solo. **Da confermare**: compare nel riquadro "Da confermare" della pagina Movimenti |

Tabelle: `Ricorrenze` e `MovimentiDaConfermare` (migration `AddRicorrenze`).

### Il job `ricorrenze`

Gira all'avvio dell'API e poi ogni ora. Per ogni ricorrenza attiva:

1. calcola le scadenze arrivate fino a oggi, **anche quelle passate** (recupero dopo giorni di applicazione spenta);
2. per ognuna registra il movimento o crea la proposta, **con la data della scadenza** e non quella di oggi;
3. quando le scadenze sono finite, segna la ricorrenza come conclusa.

Il job gira dentro l'API: se l'API è spenta non registra nulla, ma recupera tutto alla riaccensione.
Lo stesso lavoro viene fatto subito anche quando si crea o si modifica una ricorrenza.

Regole:

- **niente doppioni**: la ricorrenza tiene il conto delle scadenze elaborate (`OccorrenzeGenerate`), che non torna mai indietro;
  in più un indice univoco su (`RicorrenzaId`, `Occorrenza`) lo garantisce a livello di database;
- un movimento generato e poi **eliminato non viene ricreato**; una proposta **saltata** non viene riproposta;
- scadenza il **29, 30 o 31** in un mese più corto: si usa l'ultimo giorno del mese (ogni data è calcolata dalla prima scadenza, quindi a marzo si torna al 31);
- le rate riportano l'avanzamento nella descrizione, ad esempio `Rata lavatrice (3/10)`;
- la **modifica** (importo, descrizione, categoria, fine, modalità) vale solo per le scadenze future;
  tipo, frequenza e prima scadenza non si modificano: per cambiare giorno si elimina la ricorrenza e se ne crea una nuova;
- allungare una ricorrenza conclusa (es. da 10 a 12 rate) la riattiva;
- **eliminando** una ricorrenza i movimenti già registrati restano; le proposte in attesa vengono eliminate.

Per rate già in parte pagate si può inserire come prima scadenza la prossima rata e come numero quelle rimaste;
oppure la prima rata vera nel passato, e il job registra subito anche quelle già pagate.

---

## 6. Statistiche

Pagina UI: **Statistiche** (`/statistiche`), con le frecce per spostarsi tra i mesi.
Saldo e risparmio del mese compaiono anche nella Home.

| Blocco | Contenuto |
|--------|-----------|
| Il mese | Entrate, uscite, risparmio (con la parte messa nel deposito), tasso di risparmio; confronto con il mese scorso e con la media dei 3 mesi precedenti |
| Investimenti | Capitale messo nel deposito nel mese (PAC, round-up, saveback), nell'anno, e capitale nel deposito a fine mese |
| Previsione | Solo per il mese in corso (vedi sotto) |
| Andamento | Ultimi 12 mesi: entrate e uscite, risparmio con media mobile a 3 mesi, **patrimonio** a fine mese (liquidità e deposito impilati) |
| Dove vanno i soldi | Uscite per categoria confrontate con la loro media (avviso se superano la media del 20%), le 5 spese più grandi |
| Impegni fissi | Dalle ricorrenze attive: uscite ed entrate ricorrenti al mese, margine libero, costo annuo delle ricorrenze senza fine, residuo delle rate |

Definizioni:

- **risparmio** = entrate + saveback − uscite del mese, cioè quanto è cresciuto il patrimonio;
  trasferimenti e round-up non c'entrano: spostano soldi tra i propri conti;
- **tasso di risparmio** = risparmio / (entrate + saveback) × 100 (non calcolato se non ci sono entrate);
- **investito** = trasferimenti verso il deposito − trasferimenti dal deposito + round-up + saveback;
- le uscite e le categorie non comprendono mai i trasferimenti (un PAC da 300 € non è una spesa);
- tutti i movimenti contano, anche le spese straordinarie;
- nelle ricorrenze annuali l'importo conta per un dodicesimo al mese.

### Previsione di fine mese

```text
risparmio previsto = entrate finora + entrate ricorrenti attese
                   - uscite finora - uscite ricorrenti attese
                   - media giornaliera delle spese variabili × giorni rimasti
```

- **ricorrenti attese**: scadenze del mese non ancora elaborate dal job, più le proposte non ancora confermate;
- **spese variabili**: uscite inserite a mano (origine `Manuale`) negli ultimi 90 giorni, divise per i giorni;
  se i movimenti registrati coprono meno di 90 giorni, si divide solo per quelli.

I calcoli sono fatti da SQL Server raggruppando per mese (`GetStatisticheHandler`).

### Grafici

I grafici usano **Blazor-ApexCharts** (NuGet `Blazor-ApexCharts`, solo funzioni gratuite: nessuna licenza, nessun watermark).

- Le etichette in euro sono funzioni JavaScript nelle opzioni del grafico: `FormatYAxisLabel` funziona solo in Blazor WebAssembly.
- I colori di testi, griglia e tooltip vengono dal tema di Bootstrap (`app.css`), quindi seguono la dark mode senza ridisegnare i grafici.
- Ogni grafico ha la sua istanza di `ApexChartOptions`: la libreria non permette di condividerle.

---

## 7. API

Tutti gli endpoint richiedono il ruolo `Admin`.

| Metodo | Endpoint | Descrizione |
|--------|----------|-------------|
| GET    | `/api/movimenti` | Pagina di movimenti. Filtri: `Tipo`, `CategoriaId`, `ContoId`, `Dal`, `Al` (AAAA-MM-GG), `Testo`; paginazione: `Pagina`, `DimensionePagina` (max 100) |
| POST   | `/api/movimenti` | Crea un movimento; facoltativi `applicaRoundUp`, `applicaSaveback` (uscite), `contoId` (default 1), `contoDestinazioneId` (solo trasferimenti) |
| PUT    | `/api/movimenti/{id}` | Modifica un movimento e ricalcola il round-up (origine e fattura collegata non cambiano) |
| DELETE | `/api/movimenti/{id}` | Elimina un movimento |
| GET    | `/api/movimenti/saldo` | Saldo di ogni conto con il dettaglio e patrimonio totale |
| PUT    | `/api/movimenti/saldo-iniziale` | Imposta il saldo iniziale di un conto: `{ "saldoIniziale", "contoId", "data" }` |
| PUT    | `/api/movimenti/profitto-deposito` | Registra il profitto attuale del deposito: `{ "profitto", "data" }` (anche negativo) |
| GET    | `/api/categorie` | Categorie, filtrabili per `Tipo` |
| POST   | `/api/categorie` | Crea una categoria (nome univoco per tipo) |
| GET    | `/api/ricorrenze` | Ricorrenze con la prossima scadenza |
| POST   | `/api/ricorrenze` | Crea una ricorrenza ed elabora subito le scadenze arrivate |
| PUT    | `/api/ricorrenze/{id}` | Modifica una ricorrenza (solo scadenze future) |
| DELETE | `/api/ricorrenze/{id}` | Elimina una ricorrenza |
| GET    | `/api/ricorrenze/da-confermare` | Proposte in attesa |
| POST   | `/api/ricorrenze/da-confermare/{id}/conferma` | Registra la proposta; corpo opzionale `{ "importo": ..., "data": ... }` |
| POST   | `/api/ricorrenze/da-confermare/{id}/salta` | Salta la proposta |
| GET    | `/api/statistiche` | Statistiche del mese in corso, oppure di `Anno` e `Mese` indicati insieme |

La risposta di `GET /api/movimenti` contiene, oltre alla pagina, il numero e i totali di entrate e uscite
di **tutti** i movimenti filtrati, non solo di quelli della pagina.

La ricerca per `Testo` su SQL Server non distingue maiuscole e minuscole (collation del database).

---

## 8. Prossime fasi

1. ~~Movimenti, categorie, saldo, collegamento con le fatture~~
2. ~~Ricorrenze (rate, stipendio, affitto, abbonamenti)~~
3. ~~Statistiche: risparmio del mese, tasso di risparmio, andamento del saldo a 12 mesi~~
4. ~~Più conti e trasferimenti (deposito ETF, PAC, saveback)~~
5. Import della busta paga da PDF con modello locale, poi CSV della banca
