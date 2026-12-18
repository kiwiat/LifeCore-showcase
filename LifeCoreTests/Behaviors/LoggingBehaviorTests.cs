using LifeCore.Behaviors;
using MediatR;
using Microsoft.Extensions.Logging;
using Moq;

namespace LifeCoreTests.Behaviors;

/// <summary>
/// Contiene i test unitari per il LoggingBehavior.
/// </summary>
public class LoggingBehaviorTests
{
    #region Handle - Successo

    /// <summary>
    /// Verifica che il behavior restituisca la risposta del comportamento successivo
    /// e registri l'inizio e il completamento della richiesta.
    /// </summary>
    [Fact]
    public async Task Handle_RichiestaCompletata_RestituisceRispostaERegistraCompletamento()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<LoggingBehavior<TestRequest, string>>>();

        var behavior = new LoggingBehavior<TestRequest, string>(
            loggerMock.Object);

        var request = new TestRequest();

        const string rispostaAttesa = "Risposta test";

        RequestHandlerDelegate<string> next = _ =>
            Task.FromResult(rispostaAttesa);

        // Act
        var risposta = await behavior.Handle(
            request,
            next,
            CancellationToken.None);

        // Assert
        Assert.Equal(rispostaAttesa, risposta);

        loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state!.ToString()!.Contains("Inizio elaborazione")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state!.ToString()!.Contains("Completata elaborazione")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region Handle - Errore

    /// <summary>
    /// Verifica che il behavior registri l'errore e rilanci l'eccezione
    /// quando il comportamento successivo genera un'eccezione.
    /// </summary>
    [Fact]
    public async Task Handle_RichiestaFallisce_RegistraErroreERilanciaEccezione()
    {
        // Arrange
        var loggerMock = new Mock<ILogger<LoggingBehavior<TestRequest, string>>>();

        var behavior = new LoggingBehavior<TestRequest, string>(
            loggerMock.Object);

        var request = new TestRequest();

        var eccezione = new InvalidOperationException(
            "Errore durante l'elaborazione");

        RequestHandlerDelegate<string> next = _ =>
            Task.FromException<string>(eccezione);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => behavior.Handle(
                request,
                next,
                CancellationToken.None));

        // Assert
        Assert.Same(eccezione, exception);

        loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state!.ToString()!.Contains("Inizio elaborazione")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        loggerMock.Verify(
            logger => logger.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) =>
                    state!.ToString()!.Contains("Errore durante l'elaborazione")),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    /// <summary>
    /// Request utilizzata esclusivamente per i test del LoggingBehavior.
    /// </summary>
    public sealed record TestRequest : IRequest<string>;
}