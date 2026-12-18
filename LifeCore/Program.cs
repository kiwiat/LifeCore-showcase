using System.Data;
using System.Text;
using FluentValidation;
using LifeCore.BackgroundJobs.DatabaseBackup.Services;
using LifeCore.BackgroundJobs.Interfaces;
using LifeCore.BackgroundJobs.Services;
using LifeCore.Behaviors;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Health;
using LifeCore.Seeders;
using LifeCore.Services;
using LifeCore.Features.GestioneDb.Services;
using LifeCore.Features.Ricorrenze.Services;
using LifeCore.Workers;
using System.Threading.RateLimiting;
using LifeCore.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;

/// <summary>
/// Punto di ingresso dell'API LifeCore.
/// Configura i servizi applicativi, il logging e la pipeline HTTP.
/// </summary>

var builder = WebApplication.CreateBuilder(args);

#region Logging e telemetria

// OpenTelemetry (log, metriche, trace) per la dashboard di Aspire.
// I provider di default vengono rimossi: Serilog scrive già in console
// e inoltra gli eventi al provider OpenTelemetry tramite writeToProviders.
builder.Logging.ClearProviders();
builder.AddServiceDefaults();

SelfLog.Enable(Console.Error); // Mostra in console gli errori del sink.

builder.Host.UseSerilog((context, services, config) =>
{
    var columnOptions = new ColumnOptions();

    // Evita di salvare le proprietà come XML nella colonna Properties.
    columnOptions.Store.Remove(StandardColumn.Properties);

    // Salva l'evento completo in formato JSON.
    columnOptions.Store.Add(StandardColumn.LogEvent);

    // Colonne aggiuntive utilizzate dai log applicativi.
    columnOptions.AdditionalColumns =
    [
        new SqlColumn
        {
            ColumnName = "Richiesta",
            PropertyName = "Richiesta",
            DataType = SqlDbType.NVarChar,
            DataLength = 100
        },
        new SqlColumn
        {
            ColumnName = "DurataMs",
            PropertyName = "DurataMs",
            DataType = SqlDbType.BigInt
        }
    ];

    config
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.MSSqlServer(
            context.Configuration.GetConnectionString("DefaultConnection"),
            new MSSqlServerSinkOptions
            {
                TableName = "Logs",
                AutoCreateSqlTable = true
            },
            columnOptions: columnOptions);
}, writeToProviders: true);

#endregion

#region Servizi API

builder.Services.AddControllers();

builder.Services.AddProblemDetails();

builder.Services.AddValidatorsFromAssembly(
    typeof(Program).Assembly);

builder.Services.AddExceptionHandler<ValidationExceptionHandler>();

builder.Services.AddHostedService<LogCleanupWorker>();

builder.Services.AddHostedService<RicorrenzeWorker>();

builder.Services.AddHostedService<DatabaseBackupWorker>();

builder.Services.Configure<OpzioniBackup>(builder.Configuration.GetSection(OpzioniBackup.Sezione));
builder.Services.AddSingleton<CartelleBackup>();
builder.Services.AddSingleton<SincronizzazioneDrive>();
builder.Services.AddScoped<ImprontaDatabase>();
builder.Services.AddScoped<LifeCore.Features.Movimenti.Services.CalcoloSaldi>();
builder.Services.AddScoped<ControlloSincronizzazione>();
builder.Services.AddScoped<SqlServerRipristino>();
builder.Services.AddScoped<MigrazioniAllAvvio>();
builder.Services.AddScoped<RipristinoService>();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddSingleton<IBackgroundJobRegistry, BackgroundJobRegistry>();

builder.Services.AddScoped<LogCleanupService>();

builder.Services.AddScoped<
    IBackgroundJobExecutionService,
    BackgroundJobExecutionService>();

builder.Services.AddScoped<IBackgroundJobRunner, BackgroundJobRunner>();

builder.Services.AddScoped<BackgroundJobInitializer>();

builder.Services.AddScoped<BackgroundJobConfigurationService>();

builder.Services.AddScoped<DatabaseBackupService>();

builder.Services.AddScoped<RicorrenzeService>();

builder.Services
    .AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database")
    .AddCheck<BackgroundJobsHealthCheck>("backgroundJobs")
    .AddCheck<BackupHealthCheck>("backup")
    .AddCheck<CandidatureHealthCheck>("candidature")
    .AddCheck<FattureHealthCheck>("fatture");

builder.Services.AddScoped<IdentitySeeder>();
#endregion

#region MediatR

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly);

    // Behavior esterno: registra il logging dell'intera richiesta MediatR.
    cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));

    // Behavior interno: esegue la validazione prima dell'handler.
    cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});

#endregion

#region Database

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        // Dopo 5 password sbagliate l'account resta bloccato 15 minuti (audit S-05).
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();

#endregion

#region Authentication

var jwtKey = builder.Configuration["Jwt:Key"]
             ?? throw new InvalidOperationException(
                 "La configurazione Jwt:Key non è presente.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException(
                    "La configurazione Jwt:Issuer non è presente.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
                  ?? throw new InvalidOperationException(
                      "La configurazione Jwt:Audience non è presente.");

var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "La chiave JWT deve contenere almeno 32 byte.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Fallback policy: un endpoint senza [Authorize] o [AllowAnonymous] richiede comunque
// un utente autenticato, così un controller nuovo non nasce pubblico (audit Q-02, S-08).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

// Limite ai tentativi di login per indirizzo: 10 al minuto (audit S-05).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy(RateLimitPolicies.Login, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "sconosciuto",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

#endregion

#region OpenAPI

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Components ??= new Microsoft.OpenApi.OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, Microsoft.OpenApi.IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new Microsoft.OpenApi.OpenApiSecurityScheme
            {
                Type = Microsoft.OpenApi.SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Inserisci il token JWT ricevuto dal login."
            };

        document.Security ??= new List<Microsoft.OpenApi.OpenApiSecurityRequirement>();

        document.Security.Add(
            new Microsoft.OpenApi.OpenApiSecurityRequirement
            {
                [new Microsoft.OpenApi.OpenApiSecuritySchemeReference(
                    "Bearer", document)] = new List<string>()
            });

        return Task.CompletedTask;
    });
});

#endregion

var app = builder.Build();

#region Migrations

// Prima di job e seeder, che usano già lo schema nuovo.
if (app.Configuration.GetValue(MigrazioniAllAvvio.Impostazione, true))
{
    using var scope = app.Services.CreateScope();

    await scope.ServiceProvider
        .GetRequiredService<MigrazioniAllAvvio>()
        .ApplicaAsync(CancellationToken.None);
}

#endregion

#region Inizializzazione Background Jobs

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider
        .GetRequiredService<BackgroundJobInitializer>();

    await initializer.InitializeAsync();
}

using (var scope = app.Services.CreateScope())
{
    var identitySeeder = scope.ServiceProvider
        .GetRequiredService<IdentitySeeder>();

    await identitySeeder.SeedAsync();
}
#endregion

#region Middleware e pipeline HTTP

app.UseExceptionHandler();

app.UseSecurityHeaders();

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/openapi/v1.json",
            "LifeCore API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();

#endregion

#region Health Checks
app.MapHealthChecks(
    "/health",
    new HealthCheckOptions
    {
        ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
    });
#endregion

app.Run();

public partial class Program;