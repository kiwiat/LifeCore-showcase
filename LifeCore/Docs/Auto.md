# Auto (manutenzione del veicolo)

Pagina `/auto` (solo Admin): una dashboard per ogni auto con chilometraggio, scadenze, storico degli interventi,
controlli con checklist e oggetti a bordo. È pensata per una sola auto ma ne gestisce quante si vuole
(un selettore compare dalla seconda in poi).

**Niente di automatico verso i soldi:** gli interventi registrano il costo solo qui. Per vederlo anche in
Statistiche si registra il pagamento in Movimenti con la categoria **Auto** (`Categoria.IdAuto = 17`, uscita);
la dashboard mostra a parte quanto è stato speso in quella categoria nell'anno.

---

## 1. Modello dati

| Tabella | Contenuto |
|---------|-----------|
| `Veicoli` | Nome, marca, modello, targa, anno, alimentazione, prima immatricolazione, dati della carta di circolazione, intervallo del tagliando (km e mesi, default 30.000 / 12), note, attivo |
| `LettureKm` | Letture del contachilometri (data, km) |
| `InterventiVeicolo` | Tagliandi, revisioni, assicurazione, bollo, gomme, riparazioni, altro: data, km, luogo, costo, descrizione, esito, valido fino al, note |
| `VociControllo` | La checklist dell'auto (nome, ordine) |
| `ControlliVeicolo` | Un giro di controlli: data, km, note |
| `EsitiControllo` | Esito di una voce in un controllo: Ok, Da tenere d'occhio, Da sistemare (+ nota) |
| `OggettiABordo` | Cosa c'è in macchina: presente sì/no, scadenza facoltativa (kit di pronto soccorso, estintore…) |

Tutto si cancella a cascata con l'auto. Gli esiti puntano alla voce con `Restrict` (SQL Server non accetta due
percorsi di cascata): eliminando una voce i suoi esiti vengono tolti prima dal comando.

Una nuova auto riceve una **checklist predefinita** (pneumatici, battistrada, olio, refrigerante, lavavetri,
luci, tergicristalli, freni, batteria) e degli **oggetti predefiniti** (triangolo, giubbotto, kit di pronto
soccorso, ruotino o kit di gonfiaggio, libretto): poi si modificano dalla pagina.

### Carta di circolazione

La dashboard ha una card con i dati del documento, ognuno col codice del campo per ritrovarlo sul libretto:
targa (A), prima immatricolazione (B), marca (D.1), modello (D.3), telaio (E), cilindrata (P.1),
potenza in kW con i CV calcolati (P.2), alimentazione (P.3), posti (S.1), classe ambientale (V.9), colore (R)
e la misura degli pneumatici. Si modificano da **Modifica auto**. Il telaio (VIN, al massimo 17 caratteri)
è salvato in maiuscolo; nella UI viaggiano nel `LibrettoDto` (comando `SalvaVeicoloCommand` e `VeicoloDto`).

## 2. Chilometraggio

Il chilometraggio attuale è il valore **più alto** tra letture, interventi e controlli (chi registra un tagliando
con i km non deve inserirli due volte). I km all'anno si stimano dalla prima all'ultima lettura, solo se distano
almeno 30 giorni.

## 3. Scadenze (`CalcoloScadenze`)

| Scadenza | Regola |
|----------|--------|
| Revisione | 4 anni dalla prima immatricolazione, poi 2 anni dall'ultima revisione (o il suo «valido fino al») |
| Tagliando | Ultimo tagliando + intervallo in mesi **oppure** + intervallo in km, il primo dei due |
| Assicurazione, bollo | Il «valido fino al» dell'ultimo pagamento registrato |

Stato: **Scaduta** se la data è passata o i km sono raggiunti; **In arrivo** entro 30 giorni o 1.000 km;
**In regola** altrimenti; **Da registrare** se manca il dato da cui partire.

## 4. Controlli

Un controllo segna l'esito solo delle voci guardate; lo stato della checklist mostra per ogni voce l'ultimo esito
(con data e nota). Il validator rifiuta controlli senza voci, con voci ripetute o di un'altra auto.

## 4b. Statistiche

Scheda **Statistiche** della dashboard (`GetStatisticheVeicoloQuery`, caricata solo quando si apre la scheda):

- **km percorsi**: dal chilometraggio più basso al più alto tra letture, interventi e controlli;
- **costo al km**, in due numeri separati che **non vanno sommati**: interventi e movimenti in categoria «Auto».
  Chi registra il pagamento di un intervento anche in Movimenti lo conterebbe due volte. I movimenti contano dal
  primo dato dell'auto (prima l'auto poteva non esserci);
- **interventi per anno**, divisi per tipo (grafico a barre impilate), e **chilometraggio** nel tempo;
- **tabella per anno**: km percorsi (il più alto dell'anno meno l'ultimo noto prima dell'anno; nel primo anno,
  meno il più basso dell'anno), interventi e movimenti «Auto».

## 5. API (`api/veicoli`)

| Metodo | Percorso | Cosa fa |
|--------|----------|---------|
| GET | `/` · `/{id}/dashboard` · `/{id}/statistiche` | Elenco auto · dashboard completa · statistiche |
| POST/PUT/DELETE | `/` · `/{id}` | Auto |
| POST · DELETE | `/{id}/km` · `/km/{letturaId}` | Letture km |
| POST/PUT · DELETE | `/{id}/interventi[/{iid}]` · `/interventi/{iid}` | Interventi |
| POST/PUT · DELETE | `/{id}/voci-controllo[/{vid}]` · `/voci-controllo/{vid}` | Voci della checklist |
| POST · DELETE | `/{id}/controlli` · `/controlli/{cid}` | Controlli |
| POST/PUT · DELETE | `/{id}/oggetti[/{oid}]` · `/oggetti/{oid}` | Oggetti a bordo |

La UI usa `VeicoloApiClient`, che invia direttamente i comandi dell'API.

Le sette tabelle sono nell'impronta del database (`scripts/sql/impronta.sql`).
