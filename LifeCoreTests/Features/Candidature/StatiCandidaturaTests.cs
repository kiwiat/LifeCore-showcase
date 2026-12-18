using LifeCore.Domain.Entities;

namespace LifeCoreTests.Features.Candidature;

public class StatiCandidaturaTests
{
    /// <summary>
    /// L'ordine del percorso contiene ogni stato una volta sola: uno stato nuovo dimenticato qui
    /// non comparirebbe nella UI.
    /// </summary>
    [Fact]
    public void Ordine_ContieneOgniStatoUnaVolta()
    {
        Assert.Equal(
            Enum.GetValues<StatoCandidatura>().OrderBy(s => s),
            StatiCandidatura.Ordine.OrderBy(s => s));
    }

    /// <summary>
    /// Ogni stato e ogni tipo di rapporto hanno un nome leggibile e diverso dagli altri;
    /// un valore sconosciuto mostra il numero.
    /// </summary>
    [Fact]
    public void Nome_LeggibileEUnico()
    {
        var stati = Enum.GetValues<StatoCandidatura>().Select(StatiCandidatura.Nome).ToList();
        Assert.Equal(stati.Count, stati.Distinct().Count());
        Assert.Equal("Chiusa / nessuna risposta", StatiCandidatura.Nome(StatoCandidatura.Chiusa));

        var tipi = Enum.GetValues<TipoRapporto>().Select(StatiCandidatura.Nome).ToList();
        Assert.Equal(["Assunzione diretta", "Consulenza", "Tramite headhunter"], tipi);

        Assert.Equal("99", StatiCandidatura.Nome((StatoCandidatura)99));
        Assert.Equal("99", StatiCandidatura.Nome((TipoRapporto)99));
    }

    /// <summary>
    /// Sono concluse solo accettata, rifiutata, ritirata e chiusa.
    /// </summary>
    [Fact]
    public void Conclusa_SoloGliStatiFinali()
    {
        Assert.Equal(
            [StatoCandidatura.Rifiutata, StatoCandidatura.Ritirata, StatoCandidatura.Chiusa, StatoCandidatura.Accettata],
            Enum.GetValues<StatoCandidatura>().Where(StatiCandidatura.Conclusa));
    }
}
