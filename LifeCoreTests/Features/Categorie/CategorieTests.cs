using LifeCore.Data;
using LifeCore.Features.Categorie.Commands;
using LifeCore.Features.Categorie.Queries;
using LifeCore.Features.Categorie.Validators;
using LifeCore.Features.Movimenti.Enums;
using LifeCoreTests.Features.Movimenti;

namespace LifeCoreTests.Features.Categorie;

public class CategorieTests
{
    /// <summary>
    /// Verifica che il filtro per tipo restituisca solo le categorie di entrata.
    /// </summary>
    [Fact]
    public async Task GetCategorie_FiltroEntrate_RestituisceSoloEntrate()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        var categorie = await new GetCategorieHandler(db).Handle(
            new GetCategorieQuery(TipoMovimento.Entrata),
            CancellationToken.None);

        Assert.Equal(4, categorie.Count);
        Assert.All(categorie, c => Assert.Equal(TipoMovimento.Entrata, c.Tipo));
    }

    /// <summary>
    /// Verifica che lo stesso nome sia ammesso per tipi diversi ma non per lo stesso tipo.
    /// </summary>
    [Fact]
    public async Task CreaCategoria_NomeDuplicatoStessoTipo_RestituisceErrore()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        CreaCategoriaValidator validator = new(db);

        var duplicata = await validator.ValidateAsync(
            new CreaCategoriaCommand(" Bollette ", TipoMovimento.Uscita));

        var altroTipo = await validator.ValidateAsync(
            new CreaCategoriaCommand("Bollette", TipoMovimento.Entrata));

        Assert.Contains(duplicata.Errors, e => e.ErrorMessage == "Esiste già una categoria con questo nome.");
        Assert.True(altroTipo.IsValid);
    }

    /// <summary>
    /// Verifica che la nuova categoria venga salvata con il nome ripulito.
    /// </summary>
    [Fact]
    public async Task CreaCategoria_SalvaCategoria()
    {
        await using AppDbContext db = MovimentiTestDb.Crea();

        int id = await new CreaCategoriaHandler(db).Handle(
            new CreaCategoriaCommand("  Palestra ", TipoMovimento.Uscita),
            CancellationToken.None);

        var categoria = await db.Categorie.FindAsync(id);

        Assert.NotNull(categoria);
        Assert.Equal("Palestra", categoria.Nome);
    }
}
