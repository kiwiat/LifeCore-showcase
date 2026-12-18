using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using LifeCore.Features.FattureLuce.Validators.Commands;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.FattureLuce.Validators;

public class ModificaFatturaLuceValidatorTests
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

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 150.50m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: "Nota di test",
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.True(result.IsValid);
}

/// <summary>
/// Verifica che un identificativo pari o inferiore a zero venga rifiutato.
/// </summary>
[Theory]
[InlineData(0)]
[InlineData(-1)]
public async Task Validate_IdNonValido_RestituisceErrore(int id)
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: id,
        Importo: 100m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage == "L'id non è valido.");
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

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: importo,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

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

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 100.123m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "L'importo può avere al massimo 2 decimali.");
}

/// <summary>
/// Verifica che una data di emissione non valorizzata venga rifiutata.
/// </summary>
[Fact]
public async Task Validate_DataEmissioneNonValida_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 100m,
        DataEmissione: default,
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "La data di emissione è obbligatoria.");
}

/// <summary>
/// Verifica che una data di scadenza non valorizzata venga rifiutata.
/// </summary>
[Fact]
public async Task Validate_DataScadenzaNonValida_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 100m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: default,
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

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

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 100m,
        DataEmissione: new DateOnly(2026, 10, 20),
        DataScadenza: new DateOnly(2026, 10, 10),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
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

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 100m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: new string('a', 501),
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Le note non possono superare 500 caratteri.");
}

/// <summary>
/// Verifica che il mese di riferimento già utilizzato da un'altra
/// fattura venga rifiutato.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoUsatoDaAltraFattura_RestituisceErrore()
{
    await using AppDbContext db = CreateDbContext();

    db.Fatture.Add(new Fattura
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 9, 1),
        DataScadenza = new DateOnly(2026, 9, 30),
        Pagata = false,
        MeseRiferimento = "2026/09"
    });

    db.Fatture.Add(new Fattura
    {
        Id = 2,
        Importo = 200m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = false,
        MeseRiferimento = "2026/10"
    });

    await db.SaveChangesAsync();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 2,
        Importo: 200m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/09",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.Contains(
        result.Errors,
        error => error.ErrorMessage ==
                 "Esiste già un'altra fattura per questo mese.");
}

/// <summary>
/// Verifica che una fattura possa mantenere il proprio mese di riferimento.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoDellaStessaFattura_RisultaValido()
{
    await using AppDbContext db = CreateDbContext();

    db.Fatture.Add(new Fattura
    {
        Id = 1,
        Importo = 100m,
        DataEmissione = new DateOnly(2026, 10, 1),
        DataScadenza = new DateOnly(2026, 10, 31),
        Pagata = false,
        MeseRiferimento = "2026/10"
    });

    await db.SaveChangesAsync();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 150m,
        DataEmissione: new DateOnly(2026, 10, 5),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.DoesNotContain(
        result.Errors,
        error => error.ErrorMessage ==
                 "Esiste già un'altra fattura per questo mese.");
}

/// <summary>
/// Verifica che un mese non presente nel database possa essere utilizzato.
/// </summary>
[Fact]
public async Task Validate_MeseRiferimentoNonPresente_RisultaValido()
{
    await using AppDbContext db = CreateDbContext();

    ModificaFatturaLuceValidator validator = new(db);

    ModificaFatturaCommand command = new(
        Id: 1,
        Importo: 150m,
        DataEmissione: new DateOnly(2026, 10, 1),
        DataScadenza: new DateOnly(2026, 10, 31),
        Pagata: false,
        Note: null,
        MeseRiferimento: "2026/10",
        TipoFattura.Altro);

    FluentValidation.Results.ValidationResult result =
        await validator.ValidateAsync(command);

    Assert.DoesNotContain(
        result.Errors,
        error => error.ErrorMessage ==
                 "Esiste già un'altra fattura per questo mese.");
}
}