using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Commands;
using LifeCore.Features.Movimenti.Enums;
using LifeCore.Features.Movimenti.Queries;
using LifeCore.Features.Movimenti.Validators;

namespace LifeCoreTests.Features.Movimenti;

public class MovimentiValidatorTests
{
    private static CreaMovimentoCommand ComandoValido() => new(
        TipoMovimento.Uscita,
        new DateOnly(2026, 10, 20),
        21m,
        "Claude",
        6,
        null);

    /// <summary>
    /// Verifica che un comando valido superi la validazione.
    /// </summary>
    [Fact]
    public async Task Crea_ComandoValido_RisultaValido()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var result = await new CreaMovimentoValidator(db).ValidateAsync(ComandoValido());

        Assert.True(result.IsValid);
    }

    /// <summary>
    /// Verifica che importi nulli, negativi o con più di due decimali vengano rifiutati.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.234)]
    public async Task Crea_ImportoNonValido_RestituisceErrore(decimal importo)
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var result = await new CreaMovimentoValidator(db)
            .ValidateAsync(ComandoValido() with { Importo = importo });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreaMovimentoCommand.Importo));
    }

    /// <summary>
    /// Verifica che una descrizione vuota venga rifiutata.
    /// </summary>
    [Fact]
    public async Task Crea_DescrizioneVuota_RestituisceErrore()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var result = await new CreaMovimentoValidator(db)
            .ValidateAsync(ComandoValido() with { Descrizione = "   " });

        Assert.Contains(result.Errors, e => e.ErrorMessage == "La descrizione è obbligatoria.");
    }

    /// <summary>
    /// Verifica che una categoria di entrata non possa essere usata per un'uscita
    /// e che una categoria inesistente venga rifiutata.
    /// </summary>
    [Theory]
    [InlineData(MovimentiTestDb.IdStipendio)]
    [InlineData(999)]
    public async Task Crea_CategoriaNonAdatta_RestituisceErrore(int categoriaId)
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var result = await new CreaMovimentoValidator(db)
            .ValidateAsync(ComandoValido() with { CategoriaId = categoriaId });

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreaMovimentoCommand.CategoriaId));
    }

    /// <summary>
    /// Verifica che la modifica applichi anche le regole comuni.
    /// </summary>
    [Fact]
    public async Task Modifica_CategoriaNonAdatta_RestituisceErrore()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var result = await new ModificaMovimentoValidator(db).ValidateAsync(
            new ModificaMovimentoCommand(
                1,
                TipoMovimento.Entrata,
                new DateOnly(2026, 10, 20),
                10m,
                "Rimborso",
                Categoria.IdBollette,
                null));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ModificaMovimentoCommand.CategoriaId));
    }

    /// <summary>
    /// Verifica i limiti della paginazione e l'ordine delle date.
    /// </summary>
    [Fact]
    public void GetMovimenti_ParametriNonValidi_RestituisconoErrori()
    {
        var result = new GetMovimentiQueryValidator().Validate(
            new GetMovimentiQuery(
                Dal: new DateOnly(2026, 10, 31),
                Al: new DateOnly(2026, 10, 1),
                Pagina: 0,
                DimensionePagina: 500));

        Assert.Equal(3, result.Errors.Count);
    }
}
