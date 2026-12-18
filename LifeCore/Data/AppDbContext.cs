using LifeCore.Domain.Entities;
using LifeCore.Features.Movimenti.Enums;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LifeCore.Data;

/// <summary>
/// Context EF Core dell'applicazione e configurazione del modello dati.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) 
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Fattura> Fatture => Set<Fattura>();
    public DbSet<Log> Logs => Set<Log>();
    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();
    public DbSet<BackgroundJobExecution> BackgroundJobExecutions => Set<BackgroundJobExecution>();
    public DbSet<Candidatura>  Candidatura => Set<Candidatura>();
    public DbSet<EventoCandidatura> EventiCandidatura => Set<EventoCandidatura>();
    public DbSet<DomandaCandidatura> DomandeCandidatura => Set<DomandaCandidatura>();
    public DbSet<RegoleCandidature> RegoleCandidature => Set<RegoleCandidature>();
    public DbSet<Movimento> Movimenti => Set<Movimento>();
    public DbSet<Categoria> Categorie => Set<Categoria>();
    public DbSet<Conto> Conti => Set<Conto>();
    public DbSet<ProfittoDeposito> ProfittiDeposito => Set<ProfittoDeposito>();
    public DbSet<Veicolo> Veicoli => Set<Veicolo>();
    public DbSet<LetturaKm> LettureKm => Set<LetturaKm>();
    public DbSet<InterventoVeicolo> InterventiVeicolo => Set<InterventoVeicolo>();
    public DbSet<VoceControllo> VociControllo => Set<VoceControllo>();
    public DbSet<ControlloVeicolo> ControlliVeicolo => Set<ControlloVeicolo>();
    public DbSet<EsitoVoceControllo> EsitiControllo => Set<EsitoVoceControllo>();
    public DbSet<OggettoABordo> OggettiABordo => Set<OggettoABordo>();
    public DbSet<Ricorrenza> Ricorrenze => Set<Ricorrenza>();
    public DbSet<MovimentoDaConfermare> MovimentiDaConfermare => Set<MovimentoDaConfermare>();
    /// <summary>
    /// Configura le proprietà e i vincoli delle entità gestite dal context.
    /// </summary>
    /// <param name="modelBuilder">Builder utilizzato per configurare il modello EF Core.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Fattura>(e =>
        {
            e.Property(f => f.Tipo)
                .HasConversion<int>();

            e.Property(f => f.Importo)
                .HasPrecision(18, 2);

            e.Property(f => f.Note)
                .HasMaxLength(500);

            e.Property(f => f.MeseRiferimento)
                .HasMaxLength(7)
                .IsFixedLength()
                .IsUnicode(false);

            e.HasIndex(f => new
                {
                    f.Tipo,
                    f.MeseRiferimento
                })
                .IsUnique();

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Fatture_MeseRiferimento",
                "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/0[1-9]' OR " +
                "[MeseRiferimento] LIKE '[0-9][0-9][0-9][0-9]/1[0-2]'"));
        });
        
        modelBuilder.Entity<Log>(entity =>
        {
            entity.ToTable("Logs", t => t.ExcludeFromMigrations());

            entity.HasKey(l => l.Id);

            entity.Property(l => l.Message).HasColumnName("Message");
            entity.Property(l => l.MessageTemplate).HasColumnName("MessageTemplate");

            entity.Property(l => l.Level)
                .HasColumnName("Level")
                .HasMaxLength(16);

            entity.Property(l => l.TimeStamp).HasColumnName("TimeStamp");
            entity.Property(l => l.Exception).HasColumnName("Exception");
            entity.Property(l => l.LogEvent).HasColumnName("LogEvent");

            entity.Property(l => l.Richiesta)
                .HasColumnName("Richiesta")
                .HasMaxLength(100);

            entity.Property(l => l.DurataMs).HasColumnName("DurataMs");
        });
        
        modelBuilder.Entity<BackgroundJobExecution>(entity =>
        {
            entity.ToTable("BackgroundJobExecutions");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.JobId)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Error)
                .HasMaxLength(2000);

            entity.HasIndex(e => new
            {
                e.JobId,
                e.StartedAt
            });
        });
        
        modelBuilder.Entity<BackgroundJob>(entity =>
        {
            entity.ToTable("BackgroundJobs");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Description)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(e => e.Interval)
                .HasConversion(
                    interval => interval.Ticks,
                    ticks => TimeSpan.FromTicks(ticks))
                .HasColumnType("bigint")
                .IsRequired();

            entity.Property(e => e.IsEnabled)
                .IsRequired();
        });

        modelBuilder.Entity<Candidatura>(entity =>
        {
            entity.ToTable("Candidature");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Azienda)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Ruolo)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Portale)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Stato)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.LinkOfferta)
                .HasMaxLength(2000);

            entity.Property(e => e.Note)
                .HasMaxLength(2000);

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.Property(e => e.ClienteFinale)
                .HasMaxLength(200);

            entity.Property(e => e.Agenzia)
                .HasMaxLength(200);

            entity.Property(e => e.Referente)
                .HasMaxLength(200);

            entity.Property(e => e.Sede)
                .HasMaxLength(200);

            entity.Property(e => e.Modalita)
                .HasConversion<int>();

            entity.Property(e => e.RalAnnuncioMin)
                .HasPrecision(18, 2);

            entity.Property(e => e.RalAnnuncioMax)
                .HasPrecision(18, 2);

            entity.Property(e => e.RalIndicata)
                .HasPrecision(18, 2);

            entity.Property(e => e.RalProposta)
                .HasPrecision(18, 2);

            entity.Property(e => e.Condizioni)
                .HasMaxLength(2000);

            entity.Property(e => e.TestoAnnuncio)
                .HasMaxLength(20000);

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Candidature_Priorita",
                    "[Priorita] IS NULL OR [Priorita] BETWEEN 1 AND 5");

                t.HasCheckConstraint(
                    "CK_Candidature_DistanzaKm",
                    "[DistanzaKm] IS NULL OR [DistanzaKm] >= 0");
            });

            entity.HasMany(e => e.Eventi)
                .WithOne(e => e.Candidatura)
                .HasForeignKey(e => e.CandidaturaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Domande)
                .WithOne(e => e.Candidatura)
                .HasForeignKey(e => e.CandidaturaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DomandaCandidatura>(entity =>
        {
            entity.ToTable("DomandeCandidatura");

            entity.Property(e => e.Testo)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(e => e.Risposta)
                .HasMaxLength(1000);
        });

        modelBuilder.Entity<RegoleCandidature>(entity =>
        {
            entity.ToTable("RegoleCandidature");

            entity.Property(e => e.Id)
                .ValueGeneratedNever();

            entity.Property(e => e.Testo)
                .HasMaxLength(10000);
        });

        modelBuilder.Entity<EventoCandidatura>(entity =>
        {
            entity.ToTable("EventiCandidatura");

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.Property(e => e.Persona)
                .HasMaxLength(200);

            entity.Property(e => e.Testo)
                .HasMaxLength(4000)
                .IsRequired();

            entity.HasIndex(e => new { e.CandidaturaId, e.Data });
        });

        modelBuilder.Entity<Conto>(entity =>
        {
            entity.ToTable("Conti");

            entity.Property(e => e.Nome)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.SaldoIniziale)
                .HasPrecision(18, 2);

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.HasData(
                new Conto
                {
                    Id = Conto.IdPrincipale,
                    Nome = "Conto principale",
                    Tipo = TipoConto.Liquidita,
                    SaldoIniziale = 0m
                },
                new Conto
                {
                    Id = Conto.IdDeposito,
                    Nome = "Deposito ETF",
                    Tipo = TipoConto.Investimento,
                    SaldoIniziale = 0m
                });
        });

        modelBuilder.Entity<ProfittoDeposito>(entity =>
        {
            entity.ToTable("ProfittiDeposito");

            entity.Property(e => e.Profitto)
                .HasPrecision(18, 2);

            entity.HasOne(e => e.Conto)
                .WithMany()
                .HasForeignKey(e => e.ContoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.ContoId, e.Data });
        });

        ConfiguraAuto(modelBuilder);

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.ToTable("Categorie");

            entity.Property(e => e.Nome)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.HasIndex(e => new { e.Tipo, e.Nome })
                .IsUnique();

            entity.HasData(
                new Categoria { Id = 1, Nome = "Casa", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = Categoria.IdBollette, Nome = "Bollette", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 3, Nome = "Spesa alimentare", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 4, Nome = "Trasporti", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 5, Nome = "Ristoranti", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 6, Nome = "Abbonamenti", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 7, Nome = "Salute", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 8, Nome = "Svago", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 9, Nome = "Shopping", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 10, Nome = "Altro", Tipo = TipoMovimento.Uscita },
                new Categoria { Id = 11, Nome = "Stipendio", Tipo = TipoMovimento.Entrata },
                new Categoria { Id = 12, Nome = "Rimborsi", Tipo = TipoMovimento.Entrata },
                new Categoria { Id = 13, Nome = "Regali", Tipo = TipoMovimento.Entrata },
                new Categoria { Id = 14, Nome = "Altro", Tipo = TipoMovimento.Entrata },
                new Categoria { Id = Categoria.IdInvestimento, Nome = "Investimento", Tipo = TipoMovimento.Trasferimento },
                new Categoria { Id = 16, Nome = "Giroconto", Tipo = TipoMovimento.Trasferimento },
                new Categoria { Id = Categoria.IdAuto, Nome = "Auto", Tipo = TipoMovimento.Uscita });
        });

        modelBuilder.Entity<Movimento>(entity =>
        {
            entity.ToTable("Movimenti", t =>
            {
                t.HasCheckConstraint("CK_Movimenti_Importo", "[Importo] > 0");
                t.HasCheckConstraint("CK_Movimenti_RoundUp", "[RoundUp] >= 0 AND [RoundUp] <= 1");
                t.HasCheckConstraint("CK_Movimenti_Saveback", "[Saveback] >= 0");

                // Solo i trasferimenti hanno un conto di destinazione, diverso da quello di partenza.
                t.HasCheckConstraint(
                    "CK_Movimenti_Trasferimento",
                    "([Tipo] = 3 AND [ContoDestinazioneId] IS NOT NULL AND [ContoDestinazioneId] <> [ContoId]) OR " +
                    "([Tipo] <> 3 AND [ContoDestinazioneId] IS NULL)");
            });

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.Property(e => e.Origine)
                .HasConversion<int>();

            entity.Property(e => e.Importo)
                .HasPrecision(18, 2);

            entity.Property(e => e.Descrizione)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Note)
                .HasMaxLength(500);

            entity.Property(e => e.RoundUp)
                .HasPrecision(18, 2);

            entity.Property(e => e.Saveback)
                .HasPrecision(18, 2);

            entity.HasOne(e => e.ContoDestinazione)
                .WithMany()
                .HasForeignKey(e => e.ContoDestinazioneId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Categoria)
                .WithMany()
                .HasForeignKey(e => e.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Conto)
                .WithMany()
                .HasForeignKey(e => e.ContoId)
                .OnDelete(DeleteBehavior.Restrict);

            // Se la fattura viene eliminata il movimento resta:
            // i soldi sono comunque usciti dal conto.
            entity.HasOne(e => e.Fattura)
                .WithMany()
                .HasForeignKey(e => e.FatturaId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(e => e.FatturaId)
                .IsUnique();

            entity.HasIndex(e => e.Data);

            // Se la ricorrenza viene eliminata i movimenti già registrati restano.
            entity.HasOne(e => e.Ricorrenza)
                .WithMany()
                .HasForeignKey(e => e.RicorrenzaId)
                .OnDelete(DeleteBehavior.SetNull);

            // Ogni scadenza di una ricorrenza diventa al massimo un movimento.
            entity.HasIndex(e => new { e.RicorrenzaId, e.Occorrenza })
                .IsUnique();
        });

        modelBuilder.Entity<Ricorrenza>(entity =>
        {
            entity.ToTable("Ricorrenze", t =>
            {
                t.HasCheckConstraint("CK_Ricorrenze_Importo", "[Importo] > 0");
                t.HasCheckConstraint("CK_Ricorrenze_NumeroOccorrenze", "[NumeroOccorrenze] IS NULL OR [NumeroOccorrenze] > 0");
            });

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.Property(e => e.Frequenza)
                .HasConversion<int>();

            entity.Property(e => e.Importo)
                .HasPrecision(18, 2);

            entity.Property(e => e.Descrizione)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Note)
                .HasMaxLength(500);

            entity.HasOne(e => e.Categoria)
                .WithMany()
                .HasForeignKey(e => e.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.Attiva);

            entity.HasOne(e => e.Conto)
                .WithMany()
                .HasForeignKey(e => e.ContoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ContoDestinazione)
                .WithMany()
                .HasForeignKey(e => e.ContoDestinazioneId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MovimentoDaConfermare>(entity =>
        {
            entity.ToTable("MovimentiDaConfermare");

            entity.Property(e => e.Tipo)
                .HasConversion<int>();

            entity.Property(e => e.Importo)
                .HasPrecision(18, 2);

            entity.Property(e => e.Descrizione)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(e => e.Note)
                .HasMaxLength(500);

            entity.HasOne(e => e.Categoria)
                .WithMany()
                .HasForeignKey(e => e.CategoriaId)
                .OnDelete(DeleteBehavior.Restrict);

            // Le proposte non hanno senso senza la loro ricorrenza.
            entity.HasOne(e => e.Ricorrenza)
                .WithMany()
                .HasForeignKey(e => e.RicorrenzaId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.RicorrenzaId, e.Occorrenza })
                .IsUnique();
        });
    }

    /// <summary>
    /// Veicoli e tutto quello che li riguarda: eliminando un veicolo si elimina il suo storico.
    /// </summary>
    private static void ConfiguraAuto(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Veicolo>(entity =>
        {
            entity.ToTable("Veicoli");
            entity.Property(e => e.Nome).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Marca).HasMaxLength(100);
            entity.Property(e => e.Modello).HasMaxLength(100);
            entity.Property(e => e.Targa).HasMaxLength(20);
            entity.Property(e => e.Alimentazione).HasMaxLength(50);
            entity.Property(e => e.Telaio).HasMaxLength(17);
            entity.Property(e => e.ClasseAmbientale).HasMaxLength(30);
            entity.Property(e => e.Pneumatici).HasMaxLength(50);
            entity.Property(e => e.Colore).HasMaxLength(50);
            entity.Property(e => e.Note).HasMaxLength(1000);
        });

        modelBuilder.Entity<LetturaKm>(entity =>
        {
            entity.ToTable("LettureKm", t => t.HasCheckConstraint("CK_LettureKm_Km", "[Km] >= 0"));
            entity.HasOne(e => e.Veicolo).WithMany().HasForeignKey(e => e.VeicoloId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.VeicoloId, e.Data });
        });

        modelBuilder.Entity<InterventoVeicolo>(entity =>
        {
            entity.ToTable("InterventiVeicolo");
            entity.Property(e => e.Tipo).HasConversion<int>();
            entity.Property(e => e.Costo).HasPrecision(18, 2);
            entity.Property(e => e.Luogo).HasMaxLength(200);
            entity.Property(e => e.Descrizione).HasMaxLength(500);
            entity.Property(e => e.Esito).HasMaxLength(100);
            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.HasOne(e => e.Veicolo).WithMany().HasForeignKey(e => e.VeicoloId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.VeicoloId, e.Tipo, e.Data });
        });

        modelBuilder.Entity<VoceControllo>(entity =>
        {
            entity.ToTable("VociControllo");
            entity.Property(e => e.Nome).HasMaxLength(100).IsRequired();
            entity.HasOne(e => e.Veicolo).WithMany().HasForeignKey(e => e.VeicoloId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ControlloVeicolo>(entity =>
        {
            entity.ToTable("ControlliVeicolo");
            entity.Property(e => e.Note).HasMaxLength(1000);
            entity.HasOne(e => e.Veicolo).WithMany().HasForeignKey(e => e.VeicoloId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Esiti).WithOne().HasForeignKey(e => e.ControlloId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EsitoVoceControllo>(entity =>
        {
            entity.ToTable("EsitiControllo");
            entity.Property(e => e.Esito).HasConversion<int>();
            entity.Property(e => e.Nota).HasMaxLength(500);
            // Restrict: con Cascade SQL Server vedrebbe due percorsi dal veicolo agli esiti.
            entity.HasOne(e => e.Voce).WithMany().HasForeignKey(e => e.VoceId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OggettoABordo>(entity =>
        {
            entity.ToTable("OggettiABordo");
            entity.Property(e => e.Nome).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Note).HasMaxLength(500);
            entity.HasOne(e => e.Veicolo).WithMany().HasForeignKey(e => e.VeicoloId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
