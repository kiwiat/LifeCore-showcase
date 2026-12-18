using LifeCore.Features.Movimenti;

namespace LifeCoreTests.Features.Movimenti;

/// <summary>
/// Verifica la lettura degli importi scritti a mano nei campi della UI (InputImporto).
/// </summary>
public class LetturaImportiTests
{
    /// <summary>
    /// Verifica che si legga sia la virgola sia il punto, con o senza migliaia, segno ed euro.
    /// </summary>
    [Theory]
    [InlineData("721,57", "721.57")]
    [InlineData("721.57", "721.57")]
    [InlineData("1.234,56", "1234.56")]
    [InlineData("1,234.56", "1234.56")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("1.234.567,8", "1234567.8")]
    [InlineData("-3,5", "-3.5")]
    [InlineData(" € 12 ", "12")]
    [InlineData("0", "0")]
    [InlineData("12,", "12")]
    public void TryLeggi_VirgolaEPunto(string testo, string atteso)
    {
        Assert.True(LetturaImporti.TryLeggi(testo, out var importo));
        Assert.Equal(decimal.Parse(atteso, System.Globalization.CultureInfo.InvariantCulture), importo);
    }

    /// <summary>
    /// Verifica che un testo che non è un importo venga rifiutato, invece di diventare un numero a caso.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("dodici")]
    [InlineData("12a")]
    [InlineData("1e5")]
    [InlineData("--3")]
    public void TryLeggi_RifiutaIlTestoNonNumerico(string? testo)
    {
        Assert.False(LetturaImporti.TryLeggi(testo, out _));
    }

    /// <summary>
    /// Verifica che un importo si riscriva con la virgola, senza migliaia e con i decimali solo se servono.
    /// </summary>
    [Theory]
    [InlineData("721.57", "721,57")]
    [InlineData("12.50", "12,5")]
    [InlineData("30", "30")]
    [InlineData("1234.5", "1234,5")]
    [InlineData("-3.5", "-3,5")]
    public void Formatta_ConLaVirgola(string importo, string atteso)
    {
        Assert.Equal(atteso, LetturaImporti.Formatta(decimal.Parse(importo, System.Globalization.CultureInfo.InvariantCulture)));
    }
}
