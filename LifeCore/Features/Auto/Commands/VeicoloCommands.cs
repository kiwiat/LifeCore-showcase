using FluentValidation;
using LifeCore.Data;
using LifeCore.Domain.Entities;
using LifeCore.Features.Auto.Queries;
using MediatR;

namespace LifeCore.Features.Auto.Commands;

/// <summary>
/// Crea (Id <see langword="null"/>) o modifica un veicolo.
/// </summary>
/// <returns>L'id del veicolo, o <see langword="null"/> se da modificare e non esiste.</returns>
public record SalvaVeicoloCommand(
    int? Id,
    string Nome,
    string? Marca,
    string? Modello,
    string? Targa,
    int? Anno,
    string? Alimentazione,
    DateOnly? DataImmatricolazione,
    int? TagliandoOgniKm,
    int? TagliandoOgniMesi,
    string? Note,
    bool Attivo = true,
    LibrettoDto? Libretto = null) : IRequest<int?>;

public class SalvaVeicoloHandler(AppDbContext db) : IRequestHandler<SalvaVeicoloCommand, int?>
{
    /// <summary>
    /// Checklist proposta a un veicolo nuovo: l'utente poi aggiunge e toglie voci.
    /// </summary>
    public static readonly string[] VociPredefinite =
    [
        "Pressione pneumatici", "Battistrada", "Livello olio motore", "Liquido refrigerante",
        "Liquido lavavetri", "Luci e frecce", "Tergicristalli", "Freni", "Batteria"
    ];

    /// <summary>
    /// Oggetti proposti a un veicolo nuovo.
    /// </summary>
    public static readonly string[] OggettiPredefiniti =
    [
        "Triangolo", "Giubbotto catarifrangente", "Kit di pronto soccorso",
        "Ruotino o kit di gonfiaggio", "Libretto di circolazione"
    ];

    public async Task<int?> Handle(SalvaVeicoloCommand cmd, CancellationToken ct)
    {
        Veicolo? veicolo;

        if (cmd.Id is { } id)
        {
            veicolo = await db.Veicoli.FindAsync([id], ct);

            if (veicolo is null)
                return null;
        }
        else
        {
            veicolo = new Veicolo();
            db.Veicoli.Add(veicolo);
        }

        veicolo.Nome = cmd.Nome.Trim();
        veicolo.Marca = cmd.Marca?.Trim();
        veicolo.Modello = cmd.Modello?.Trim();
        veicolo.Targa = cmd.Targa?.Trim().ToUpperInvariant();
        veicolo.Anno = cmd.Anno;
        veicolo.Alimentazione = cmd.Alimentazione?.Trim();
        veicolo.DataImmatricolazione = cmd.DataImmatricolazione;
        veicolo.TagliandoOgniKm = cmd.TagliandoOgniKm;
        veicolo.TagliandoOgniMesi = cmd.TagliandoOgniMesi;
        veicolo.Note = cmd.Note;
        veicolo.Attivo = cmd.Attivo;

        var libretto = cmd.Libretto ?? LibrettoDto.Vuoto;
        veicolo.Telaio = Testo(libretto.Telaio)?.ToUpperInvariant();
        veicolo.Cilindrata = libretto.Cilindrata;
        veicolo.PotenzaKw = libretto.PotenzaKw;
        veicolo.Posti = libretto.Posti;
        veicolo.ClasseAmbientale = Testo(libretto.ClasseAmbientale);
        veicolo.Pneumatici = Testo(libretto.Pneumatici);
        veicolo.Colore = Testo(libretto.Colore);

        await db.SaveChangesAsync(ct);

        if (cmd.Id is null)
        {
            db.VociControllo.AddRange(VociPredefinite.Select((nome, i) =>
                new VoceControllo { VeicoloId = veicolo.Id, Nome = nome, Ordine = i }));

            db.OggettiABordo.AddRange(OggettiPredefiniti.Select(nome =>
                new OggettoABordo { VeicoloId = veicolo.Id, Nome = nome }));

            await db.SaveChangesAsync(ct);
        }

        return veicolo.Id;
    }

    private static string? Testo(string? testo) => string.IsNullOrWhiteSpace(testo) ? null : testo.Trim();
}

public class SalvaVeicoloValidator : AbstractValidator<SalvaVeicoloCommand>
{
    public SalvaVeicoloValidator()
    {
        RuleFor(x => x.Nome).Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Il nome è obbligatorio.")
            .MaximumLength(100).WithMessage("Il nome non può superare 100 caratteri.");
        RuleFor(x => x.Targa).MaximumLength(20).WithMessage("La targa non può superare 20 caratteri.");
        RuleFor(x => x.Anno).InclusiveBetween(1900, 2100).WithMessage("L'anno non è valido.");
        RuleFor(x => x.TagliandoOgniKm).GreaterThan(0).WithMessage("I km del tagliando devono essere maggiori di zero.");
        RuleFor(x => x.TagliandoOgniMesi).InclusiveBetween(1, 120).WithMessage("I mesi del tagliando devono essere tra 1 e 120.");
        RuleFor(x => x.Note).MaximumLength(1000).WithMessage("Le note non possono superare 1000 caratteri.");

        When(x => x.Libretto is not null, () =>
        {
            RuleFor(x => x.Libretto!.Telaio).MaximumLength(17).WithMessage("Il numero di telaio ha al massimo 17 caratteri.");
            RuleFor(x => x.Libretto!.Cilindrata).InclusiveBetween(1, 10_000).WithMessage("La cilindrata non è valida.");
            RuleFor(x => x.Libretto!.PotenzaKw).InclusiveBetween(1, 2_000).WithMessage("La potenza non è valida.");
            RuleFor(x => x.Libretto!.Posti).InclusiveBetween(1, 20).WithMessage("I posti devono essere tra 1 e 20.");
            RuleFor(x => x.Libretto!.ClasseAmbientale).MaximumLength(30).WithMessage("La classe ambientale non può superare 30 caratteri.");
            RuleFor(x => x.Libretto!.Pneumatici).MaximumLength(50).WithMessage("La misura degli pneumatici non può superare 50 caratteri.");
            RuleFor(x => x.Libretto!.Colore).MaximumLength(50).WithMessage("Il colore non può superare 50 caratteri.");
        });
    }
}

/// <summary>
/// Elimina un veicolo con tutto il suo storico.
/// </summary>
public record EliminaVeicoloCommand(int Id) : IRequest<bool>;

public class EliminaVeicoloHandler(AppDbContext db) : IRequestHandler<EliminaVeicoloCommand, bool>
{
    public async Task<bool> Handle(EliminaVeicoloCommand cmd, CancellationToken ct)
    {
        var veicolo = await db.Veicoli.FindAsync([cmd.Id], ct);

        if (veicolo is null)
            return false;

        // Gli esiti puntano alle voci con Restrict: vanno tolti prima delle voci.
        db.EsitiControllo.RemoveRange(db.EsitiControllo.Where(e => db.VociControllo.Any(v => v.Id == e.VoceId && v.VeicoloId == cmd.Id)));
        db.Veicoli.Remove(veicolo);
        await db.SaveChangesAsync(ct);

        return true;
    }
}
