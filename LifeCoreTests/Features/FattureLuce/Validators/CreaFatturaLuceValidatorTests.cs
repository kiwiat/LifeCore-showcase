using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Fatture.Validators.Commands;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using LifeCore.Features.FattureLuce.Validators.Commands;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Validators;

public class CreaFatturaLuceValidatorTests
{
    private static AppDbContext CreateDbContext()
    {
        DbContextOptions<AppDbContext> options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new AppDbContext(options);
    }
    /// <summary>
/// Verifica che una richiesta valida superi tutte le regole.
/// </summary>
[Fact]
public async Task Validate_ComandoValido_RisultaValido()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.True(result.IsValid);
}

/// <summary>
/// Verifica che un importo pari o inferiore a zero venga rifiutato.
/// </summary>
[Theory]
[InlineData(0)]
[InlineData(-10)]
public async Task Validate_ImportoNonValido_RestituisceErrore(decimal importo)
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: importo,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Luce);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "L'importo deve essere maggiore di zero.");
}

/// <summary>
/// Verifica che un importo con più di due decimali venga rifiutato.
/// </summary>
[Fact]
public async Task Validate_ImportoConTroppiDecimali_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.505m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "L'importo può avere al massimo 2 decimali.");
}

/// <summary>
/// Verifica che le date obbligatorie non possano essere il valore predefinito.
/// </summary>
[Fact]
public async Task Validate_DataEmissioneEDataScadenzaNonValide_RestituisceErrori()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: default,
        DataScadenza: default,
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "La data di emissione è obbligatoria.");

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "La data di scadenza è obbligatoria.");
}

/// <summary>
/// Verifica che la data di scadenza non possa precedere
/// la data di emissione.
/// </summary>
[Fact]
public async Task Validate_ScadenzaPrecedenteAEmissione_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 31),
        DataScadenza: new DateOnly(2026, 10, 1),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "La scadenza non può precedere l'emissione.");
}

/// <summary>
/// Verifica che le note non possano superare i 500 caratteri.
/// </summary>
[Fact]
public async Task Validate_NoteTroppoLunghe_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: new string('a', 501),
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Le note non possono superare 500 caratteri.");
}

/// <summary>
/// Verifica che il mese di riferimento sia obbligatorio.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoVuoto_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Il mese di riferimento è obbligatorio.");
}

/// <summary>
/// Verifica che il mese di riferimento rispetti il formato AAAA/MM.
/// </summary>
[Theory]
[InlineData("2026-10")]
[InlineData("2026/00")]
[InlineData("2026/13")]
[InlineData("26/10")]
[InlineData("202610")]
public async Task Validate_MeseRiferimentoConFormatoNonValido_RestituisceErrore(
    string meseRiferimento)
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: meseRiferimento,
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Il mese di riferimento deve avere il formato AAAA/MM (es. 2026/01).");
}

/// <summary>
/// Verifica che non sia possibile creare una seconda fattura
/// per lo stesso mese di riferimento.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoGiaPresente_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    db.Fatture.Add(new Fattura
    {
        Id = 1,
        Tipo = TipoFattura.Altro,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = false,
        MeseRiferimento = "2026/10"
    });

    await db.SaveChangesAsync();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Esiste già una fattura di questo tipo per questo mese.");
}

/// <summary>
/// Verifica che un mese non ancora presente nel database
/// possa essere utilizzato.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoNonPresente_RisultaValido()
{
    await using AppDbContext db = CreateDbContext();

    CreaFatturaValidator validator = new(db);

    CreaFatturaCommand command = new(
        MeseRiferimento: "2026/10",
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.DoesNotContain(
        result.Errors,
        error => error.ErrorMessage ==
                 "Esiste già una fattura di questo tipo per questo mese.");
}
}