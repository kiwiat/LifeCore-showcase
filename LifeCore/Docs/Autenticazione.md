# LifeCore — Autenticazione e persistenza della sessione

## 1. Obiettivo

Questa documentazione descrive il sistema di autenticazione implementato in LifeCore, con particolare attenzione alla persistenza della sessione utente durante il refresh della pagina.

L'obiettivo è consentire all'utente autenticato di ricaricare la pagina senza dover effettuare nuovamente il login, mantenendo il comportamento delle autorizzazioni basate sui ruoli.

La soluzione coinvolge:

- **LifeCore:** backend ASP.NET Core Web API.
- **LifeCoreUI:** frontend Blazor Web App con modalità Interactive Server.
- **JWT:** token utilizzato per autenticare le richieste verso le API.
- **ProtectedSessionStorage:** storage protetto utilizzato per conservare il token nella sessione del browser.
- **CustomAuthStateProvider:** componente responsabile dello stato di autenticazione in Blazor.

## 2. Architettura

I principali componenti coinvolti sono:

| Componente | Responsabilità |
|---|---|
| `LoginHandler` | Valida le credenziali e genera il JWT. |
| `TokenService` | Gestisce il token, la scadenza e la persistenza nella sessione del browser. |
| `CustomAuthStateProvider` | Gestisce l'identità autenticata e ricostruisce i claim durante il ripristino. |
| `Login.razor` | Gestisce il login e il salvataggio del token. |
| `Routes.razor` | Attende il ripristino della sessione prima di visualizzare le rotte. |
| `AuthorizedApiClient` | Aggiunge il JWT alle richieste HTTP verso il backend. |
| `LogoutButton` / `NavMenu.razor` | Gestisce il logout dell'utente. |

## 3. Generazione del JWT nel backend

La generazione del token è implementata nel componente:

`LifeCore.Features.Login.Handlers.LoginHandler`

### 3.1 Validazione delle credenziali

Il backend recupera l'utente tramite `UserManager<ApplicationUser>` e verifica la password.

Se l'utente non esiste, la password non è corretta o l'account è bloccato, viene generato un errore di
autenticazione, sempre con lo stesso messaggio ("Email o password non valide."), per non rivelare quale dei tre casi si è verificato.

Protezione dai tentativi ripetuti (audit S-05):

- ogni password sbagliata incrementa il conteggio dei tentativi falliti dell'utente (`AccessFailedAsync`);
  al quinto l'account resta **bloccato per 15 minuti** (`Lockout` nelle opzioni di Identity in `Program.cs`);
  un login riuscito azzera il conteggio;
- `POST /api/auth/login` ha un *rate limiter* a finestra fissa: **10 richieste al minuto** per indirizzo
  (in pratica per la UI, che chiama l'API da `localhost`); oltre risponde `429` e la pagina di login lo spiega.

### 3.2 Claim del token

Il JWT contiene informazioni relative all'identità dell'utente, tra cui:

- identificativo utente;
- email;
- nome;
- ruoli assegnati.

I ruoli vengono recuperati tramite `UserManager.GetRolesAsync(user)` e aggiunti ai claim del token.

Questo permette al frontend di ricostruire l'identità dell'utente dopo un refresh.

### 3.3 Durata del token

La durata attualmente configurata è di **15 minuti**:

```csharp
private static readonly TimeSpan TokenLifetime =
    TimeSpan.FromMinutes(15);
```

La scadenza viene calcolata in UTC:

```csharp
var expiresAt =
    DateTimeOffset.UtcNow.Add(TokenLifetime);
```

Il token viene generato utilizzando una chiave simmetrica e l'algoritmo `HmacSha256`.

La risposta del login contiene il JWT e la relativa scadenza.

**Nota:** la persistenza del token non ne prolunga la validità. Dopo 15 minuti il token scade e deve essere ottenuto un nuovo token tramite autenticazione o un eventuale meccanismo di rinnovo.

## 4. Persistenza del token

La persistenza è implementata nel servizio:

`LifeCoreUI.Services.TokenService`

Il servizio mantiene le informazioni del token sia in memoria sia nello storage protetto della sessione del browser.

### 4.1 Informazioni gestite

- `AccessToken`: token JWT corrente.
- `ExpiresAt`: data e ora di scadenza.
- `HasValidToken`: indica se il token è presente e non scaduto.

### 4.2 Metodi principali

| Metodo | Descrizione |
|---|---|
| `SetTokenAsync` | Memorizza il token e la sua scadenza. |
| `RestoreAsync` | Recupera il token dallo storage e verifica la scadenza. |
| `GetValidToken` | Restituisce il token solo se valido. |
| `ClearAsync` | Elimina il token e la scadenza dalla memoria e dallo storage. |

Le chiavi utilizzate nello storage sono:

- `lifecore_access_token`
- `lifecore_token_expiration`

### 4.3 Registrazione del servizio

In `LifeCoreUI/Program.cs` viene registrato `ProtectedSessionStorage`:

```csharp
builder.Services.AddScoped<ProtectedSessionStorage>();
```

Il relativo namespace è:

```csharp
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
```

`ProtectedSessionStorage` permette di salvare dati protetti nella sessione del browser. I dati rimangono disponibili tra i refresh della pagina, ma non sono destinati a sopravvivere alla chiusura della sessione del browser.

## 5. Ripristino dell'identità

Il componente responsabile è:

`LifeCoreUI.Providers.CustomAuthStateProvider`

Il provider conserva l'identità corrente in un `ClaimsPrincipal`.

### 5.1 Metodo `RestoreAuthenticationAsync`

Durante il ripristino vengono eseguiti i seguenti passaggi:

1. Il token viene recuperato tramite `TokenService.RestoreAsync()`.
2. Viene verificato che il token sia presente e non scaduto.
3. Il token viene controllato per verificare che sia leggibile come JWT.
4. I claim vengono letti dal token.
5. I claim relativi ai ruoli vengono normalizzati in `ClaimTypes.Role`.
6. Viene ricostruito il `ClaimsPrincipal`.
7. Viene notificato a Blazor il cambiamento dello stato di autenticazione.

Questo permette ai componenti che utilizzano `AuthorizeView` e agli endpoint UI protetti tramite `[Authorize]` di disporre nuovamente dell'identità utente.

### 5.2 Utente autenticato

Durante il login, il metodo `SetAuthenticatedUser(CurrentUserDto user)` crea i claim relativi a:

- identificativo utente;
- email;
- nome;
- ruoli.

L'identità viene creata con authentication type `LifeCore`.

### 5.3 Logout

Il metodo `ClearAuthenticationAsync()`:

1. imposta l'utente corrente come anonimo;
2. elimina il token e la scadenza;
3. notifica a Blazor il cambiamento dello stato di autenticazione.

## 6. Login

Il login è gestito da:

`LifeCoreUI/Components/Pages/Login.razor`

Dopo aver ricevuto una risposta valida dall'API, il frontend salva il token:

```csharp
await TokenService.SetTokenAsync(
    response.AccessToken,
    response.ExpiresAt);
```

Successivamente recupera il profilo dell'utente tramite `AuthApi.GetCurrentUserAsync(...)`.

Se il profilo non può essere recuperato, il token viene eliminato:

```csharp
await TokenService.ClearAsync();
```

Se il recupero del profilo ha successo, il provider viene aggiornato:

```csharp
AuthState.SetAuthenticatedUser(user);
```

### 6.1 Reindirizzamento in base al ruolo

La destinazione viene scelta in base ai ruoli dell'utente:

- `Ospite` → `/fatture`
- `Admin` → `/dashboard`

Le pagine amministrative rimangono accessibili esclusivamente agli utenti autorizzati.

## 7. Ripristino durante il refresh

Il ripristino viene avviato da `Routes.razor`.

Poiché l'applicazione utilizza Blazor Interactive Server, `ProtectedSessionStorage` richiede JavaScript interop. Per questo motivo, il recupero dello storage deve avvenire dopo che il componente è diventato interattivo.

Il metodo `OnAfterRenderAsync` avvia il ripristino soltanto al primo rendering interattivo.

Durante l'operazione viene mostrata una schermata di caricamento. Quando il ripristino termina, viene visualizzato il router con `AuthorizeRouteView`.

Questo evita che una pagina protetta venga valutata come anonima mentre il token è ancora in fase di recupero.

### Flusso del refresh

```text
Refresh della pagina
        |
        v
Avvio di Blazor Interactive Server
        |
        v
Routes.razor attende il rendering interattivo
        |
        v
CustomAuthStateProvider
        |
        v
TokenService.RestoreAsync()
        |
        v
Verifica presenza e scadenza del token
        |
        +----------------------+
        |                      |
        v                      v
 Token valido             Token scaduto
        |                      |
        v                      v
 Ricostruzione             Cancellazione
 dei claim                 della sessione
        |                      |
        v                      v
 Utente autenticato       Utente anonimo
```

## 8. Logout

Il logout deve eliminare sia lo stato in memoria sia quello persistito.

Esempio di implementazione:

```csharp
private async Task LogoutAsync()
{
    await AuthState.ClearAuthenticationAsync();

    Navigation.NavigateTo(
        "/login",
        forceLoad: true);
}
```

Il pulsante di logout può essere inserito nel `NavMenu.razor` oppure in un componente dedicato.

Dopo il logout, un refresh non deve ripristinare la sessione precedente.

## 9. Comportamento alla scadenza

Il JWT ha una durata di 15 minuti dalla sua emissione.

| Situazione | Comportamento previsto |
|---|---|
| Refresh prima della scadenza | La sessione viene ripristinata. |
| Refresh dopo la scadenza | Il token viene rifiutato e la sessione torna anonima. |
| Logout manuale | Token e stato di autenticazione vengono cancellati. |
| Chiusura della sessione del browser | I dati in `sessionStorage` non sono più disponibili nella nuova sessione. |
| Scadenza mentre la pagina è aperta | Il token non viene rinnovato automaticamente. Le richieste successive devono essere gestite in base alla risposta dell'API. |

La scadenza viene controllata dal frontend, ma il backend deve sempre verificare la validità del JWT per ogni richiesta protetta.

## 10. Sicurezza

### 10.1 Validazione lato backend

La ricostruzione dei claim nel frontend serve a ripristinare l'esperienza utente, ma **non costituisce una verifica crittografica del JWT**.

Il backend deve continuare a validare almeno:

- firma del token;
- issuer;
- audience;
- scadenza.

L'autorizzazione effettiva deve essere applicata dalle API. I claim letti dal frontend non devono essere considerati una prova sufficiente per concedere accesso a dati o operazioni protette.

### 10.2 Protezione dei token

`ProtectedSessionStorage` protegge i dati attraverso le funzionalità di protezione di ASP.NET Core, ma non elimina ogni rischio legato alla gestione delle credenziali sul client.

Per un'applicazione destinata alla produzione è opportuno valutare un'architettura basata su cookie `HttpOnly`, `Secure` e `SameSite` adeguato oppure un flusso di refresh token progettato in modo sicuro.

## 11. Miglioramenti futuri

### 11.1 Refresh token

Attualmente il token JWT scade dopo 15 minuti e non viene rinnovato automaticamente.

Un possibile miglioramento consiste nell'introdurre un refresh token che consenta di ottenere un nuovo access token senza chiedere nuovamente le credenziali.

Il meccanismo dovrebbe prevedere:

- scadenza separata del refresh token;
- revoca al logout;
- rotazione e protezione contro il riutilizzo;
- gestione delle sessioni invalidate;
- conservazione sicura del refresh token.

### 11.2 Recupero del profilo corrente

Durante il ripristino, è possibile recuperare nuovamente il profilo dell'utente tramite l'API, anziché basarsi esclusivamente sui claim letti dal JWT.

Questo permette di gestire meglio modifiche ai ruoli, utenti disabilitati e sessioni non più valide.

### 11.3 Gestione centralizzata degli errori HTTP

Un ulteriore miglioramento consiste nel gestire centralmente le risposte `401 Unauthorized`, evitando che le pagine debbano gestire individualmente la scadenza del token.

### 11.4 Test automatici

È opportuno aggiungere test per:

- token valido;
- token scaduto;
- storage vuoto;
- JWT non leggibile;
- logout;
- ripristino dell'identità;
- ruoli `Admin` e `Ospite`;
- richieste API con token scaduto o non valido.

## 12. Checklist di verifica

- [x] Il refresh della pagina mantiene la sessione mentre il JWT è valido.
- [x] Il token viene persistito nella sessione del browser.
- [x] Il ripristino avviene dopo l'avvio interattivo di Blazor.
- [x] La durata del JWT è configurata a 15 minuti nel backend.
- [ ] Verificare che il logout elimini completamente la sessione persistita.
- [ ] Verificare il comportamento dopo la scadenza del JWT.
- [ ] Verificare il ripristino per entrambi i ruoli `Admin` e `Ospite`.
- [ ] Verificare che le API rifiutino token scaduti o non validi.
- [ ] Valutare l'introduzione di un refresh token o di cookie `HttpOnly`.

---

## Riepilogo

LifeCore conserva il JWT nella sessione del browser e ricostruisce l'identità utente dopo un refresh della pagina. Il ripristino è integrato nel ciclo di vita di Blazor Interactive Server per evitare che le rotte protette vengano valutate prima del recupero della sessione.

La durata del JWT rimane di 15 minuti. Il rinnovo automatico del token non fa parte dell'implementazione attuale.
