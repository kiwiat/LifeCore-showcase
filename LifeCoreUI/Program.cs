using ApexCharts;
using LifeCoreUI.Authorization;
using LifeCoreUI.Components;
using LifeCoreUI.Providers;
using LifeCoreUI.Services;
using LifeCore.Security;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry (log, metriche, trace) per la dashboard di Aspire.
builder.AddServiceDefaults();

// Componenti Blazor.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Autenticazione e autorizzazione Blazor.
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<CustomAuthStateProvider>();

builder.Services.AddScoped<AuthenticationStateProvider>(
    services => services.GetRequiredService<CustomAuthStateProvider>());

// Token e client API autenticato.
// TokenService rimane scoped per il circuito Blazor corrente.
builder.Services.AddScoped<TokenService>();

builder.Services.AddHttpClient("LifeCoreApi", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException(
            "ApiBaseUrl non configurato."));
});

builder.Services.AddScoped<AuthorizedApiClient>(services =>
    new AuthorizedApiClient(
        services.GetRequiredService<IHttpClientFactory>()
            .CreateClient("LifeCoreApi"),
        services.GetRequiredService<TokenService>()));

// Client che utilizzano AuthorizedApiClient.
builder.Services.AddScoped<FatturaApiClient>();
builder.Services.AddScoped<LogApiClient>();
builder.Services.AddScoped<BackgroundJobApiClient>();
builder.Services.AddScoped<CandidaturaApiClient>();
builder.Services.AddScoped<HealthApiClient>();
builder.Services.AddScoped<ActivityApiClient>();
builder.Services.AddScoped<UserApiClient>();
builder.Services.AddScoped<MovimentoApiClient>();
builder.Services.AddScoped<StatisticheApiClient>();
builder.Services.AddScoped<GestioneDbApiClient>();
builder.Services.AddScoped<VeicoloApiClient>();

// Grafici delle statistiche (solo funzioni gratuite: nessuna licenza).
builder.Services.AddApexCharts();
builder.Services.AddScoped<ProtectedSessionStorage>();

// Client per il login: deve poter chiamare l'endpoint pubblico
// senza richiedere un token già presente.
builder.Services.AddHttpClient<AuthApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiBaseUrl"]
        ?? throw new InvalidOperationException(
            "ApiBaseUrl non configurato."));
});

var app = builder.Build();

// Pipeline HTTP.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute(
    "/not-found",
    createScopeForStatusCodePages: true);

app.UseHttpsRedirection();

// Intestazioni di sicurezza (audit S-12). La CSP non limita gli script, che Blazor Server
// e le librerie dei grafici caricano: blocca frame, plugin, <base> e form verso altri siti.
app.UseSecurityHeaders(
    "frame-ancestors 'none'; base-uri 'self'; object-src 'none'; form-action 'self'");

app.UseAntiforgery();

app.MapStaticAssets();

app.MapGet("/", () => Results.Redirect("/login"))
    .AllowAnonymous();

app.MapRazorComponents<App>()
    .AllowAnonymous()
    .AddInteractiveServerRenderMode();

app.Run();