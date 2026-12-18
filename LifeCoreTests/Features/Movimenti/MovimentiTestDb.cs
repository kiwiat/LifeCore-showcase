using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.EntityFrameworkCore;

namespace LifeCoreTests.Features.Movimenti;

/// <summary>
/// Database in memoria con conto e categorie di base (i dati della migration).
/// </summary>
internal static class MovimentiTestDb
{
    public const int IdSpesaAlimentare = 3;
    public const int IdStipendio = 11;

    public static AppDbContext Crea()
    {
        DbContextOptions<AppDbContext> options =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        AppDbContext db = new(options);

        // Con il provider InMemory i dati di HasData vengono inseriti solo da EnsureCreated.
        db.Database.EnsureCreated();

        return db;
    }

    public static Movimento Uscita(DateOnly data, decimal importo, string descrizione = "Spesa") => new()
    {
        Tipo = TipoMovimento.Uscita,
        Data = data,
        Importo = importo,
        Descrizione = descrizione,
        CategoriaId = IdSpesaAlimentare
    };

    public static Movimento Entrata(DateOnly data, decimal importo, string descrizione = "Stipendio") => new()
    {
        Tipo = TipoMovimento.Entrata,
        Data = data,
        Importo = importo,
        Descrizione = descrizione,
        CategoriaId = IdStipendio
    };
}
