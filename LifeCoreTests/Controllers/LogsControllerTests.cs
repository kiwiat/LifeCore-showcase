using LifeCore.Controllers;
using LifeCore.Features.Logs.DTOs;
using LifeCore.Features.Logs.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace LifeCoreTests.Controllers;

/// <summary>
/// Contiene i test unitari per il controller dei log applicativi.
/// </summary>
public class LogsControllerTests
{
    private readonly Mock<ISender> senderMock;
    private readonly LogsController controller;

    public LogsControllerTests()
    {
        senderMock = new Mock<ISender>();
        controller = new LogsController(senderMock.Object);
    }

    #region GetAll

    /// <summary>
    /// Verifica che GetAll restituisca i log ricevuti dal relativo handler
    /// e passi correttamente tutti i filtri al query.
    /// </summary>
    [Fact]
    public async Task GetAll_RestituisceOkConIrisultatiEFiltriCorretti()
    {
        // Arrange
        const string message = "Errore";
        const string level = "Error";
        const string timestampOrder = "desc";
        const string durataMsOrder = "asc";

        var logs = new List<LogDto>
        {
            new(
                1,
                "Errore durante l'elaborazione",
                "Errore durante l'elaborazione di {Richiesta}",
                "Error",
                DateTime.UtcNow,
                null,
                null,
                "TestRequest",
                150)
        };

        senderMock
            .Setup(sender => sender.Send(
                It.Is<GetLogsQuery>(query =>
                    query.Message == message &&
                    query.Level == level &&
                    query.TimestampOrder == timestampOrder &&
                    query.DurataMsOrder == durataMsOrder),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(logs);

        // Act
        var result = await controller.GetAll(
            message,
            level,
            timestampOrder,
            durataMsOrder,
            CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);

        var risultato = Assert.IsType<List<LogDto>>(okResult.Value);

        Assert.Single(risultato);
        Assert.Equal(logs[0], risultato[0]);

        senderMock.Verify(sender => sender.Send(
                It.Is<GetLogsQuery>(query =>
                    query.Message == message &&
                    query.Level == level &&
                    query.TimestampOrder == timestampOrder &&
                    query.DurataMsOrder == durataMsOrder),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}