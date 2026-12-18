# Temi grafici

La UI ha più palette, scelte dal pulsante 🎨 nella barra in alto (accanto a ☀️/🌙).
La scelta è salvata nel browser (`localStorage`, chiave `palette`) e si combina con chiaro/scuro.

| Tema | Stile |
|------|-------|
| **Classico** | quello originale (`app.css`), di default |
| **Vetro** | liquid glass chiaro: superfici traslucide e sfocate su uno sfondo a macchie di colore |
| **Aurora** | vetro più profondo, colori dell'aurora boreale; pensato soprattutto per la dark mode |
| **Sabbia** | toni caldi, quasi niente trasparenze |

## Come funziona

- `App.razor` imposta `data-palette` su `<html>` **prima** che la pagina venga disegnata (niente "lampo" del tema sbagliato),
  come già `data-bs-theme` per chiaro/scuro. Le funzioni JS sono in `window.lifeCorePalette`.
- `wwwroot/temi.css`, caricato dopo gli stili dei componenti:
  1. **palette**: un blocco di variabili per tema, in chiaro e in scuro (`--app-*` già usate da tutta la UI, più le `--tema-*`);
  2. **base**: lo sfondo colorato fisso dietro le pagine, che rende visibile il vetro;
  3. **vetro**: card, pannelli, sidebar, barra in alto e finestre modali con `backdrop-filter`;
  4. **animazioni**: ingresso delle pagine, card che si sollevano, pulsanti e menu con effetto "molla"
     (`cubic-bezier(0.34, 1.56, 0.64, 1)`).
- Il tema **Classico** non ha regole in `temi.css`: tutte partono da `:root[data-palette]:not([data-palette="classico"])`.
- Tabelle e numeri restano su superfici quasi opache: il vetro sotto il testo ne peggiora la leggibilità.
- Chi ha attivato *Riduci movimento* nelle impostazioni del sistema non vede animazioni (`prefers-reduced-motion`).

## Aggiungere un tema

1. In `temi.css`, sezione 1, copiare i due blocchi di un tema esistente (chiaro e scuro) con il nuovo nome.
2. In `Components/Layout/PaletteSelector.razor` aggiungere la voce (nome, descrizione, campione).
3. In `App.razor` aggiungere il nome all'elenco `lifeCorePalette.temi`.

## Icone

Le icone (`<span class="bi bi-...">`) vengono dal font **Bootstrap Icons 1.11.3**, caricato da jsDelivr in `App.razor`.
Prima del 01/11/2026 il font non era incluso e la maggior parte delle icone non si vedeva.
