/// <summary>
/// Orchestrazione locale di LifeCore: avvia API e UI insieme
/// e raccoglie log, metriche e trace nella dashboard di Aspire.
/// Il database resta il SQL Server di sviluppo già esistente,
/// configurato nella stringa di connessione dell'API.
/// </summary>
var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddProject<Projects.LifeCore>("api");

builder.AddProject<Projects.LifeCoreUI>("ui")
    .WithEnvironment("ApiBaseUrl", api.GetEndpoint("http"))
    .WaitFor(api);

// Test unitari e copertura del backend (vedi LifeCore/Docs/Test.md).
var radice = Path.GetFullPath(Path.Join(builder.AppHostDirectory, ".."));

// Non parte da sola: si avvia con ▶ dalla dashboard e si può rilanciare quando serve.
builder.AddExecutable("test", "bash", radice, "scripts/test-coverage.sh")
    .WithExplicitStart();

// Sempre attiva: mostra l'ultimo report generato da "test".
builder.AddExecutable("copertura", "bash", radice, "scripts/serve-coverage.sh")
    .WithHttpEndpoint(env: "PORT")
    .WithUrlForEndpoint("http", url => url.DisplayText = "Report di copertura");

builder.Build().Run();
