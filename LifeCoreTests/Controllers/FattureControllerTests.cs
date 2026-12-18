using LifeCore.Controllers;
using LifeCore.Features.Fatture.Queries;
using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace LifeCoreTests.Controllers;

/// <summary>
/// Contiene i test unitari per il controller delle fatture.
/// </summary>
public class FattureControllerTests
{
    private readonly Mock<ISender> senderMock;
    private readonly FattureController controller;

    public FattureControllerTests()
    {
        senderMock = new Mock<ISender>();
        controller = new FattureController(senderMock.Object);
    }

    #region GetAll

    /// <summary>
    /// Verifica che GetAll restituisca le fatture ricevute dal relativo handler.
    /// </summary>
    [Fact]
    public async Task GetAll_RestituisceOkConLeFatture()
    {
        // Arrange
        var fatture = new List<FatturaDto>
        {
            new(
                1,
                TipoFattura.Internet,
                100.50m,
                new DateOnly(2026, 1, 15),
                new DateOnly(2026, 1, 30),
                false,
                "Prima fattura",
                "2026/01")
        };

        senderMock
            .Setup(sender => sender.Send(
                It.IsAny<GetFattureQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(fatture);

        var query = new GetFattureQuery();

        // Act
        var result = await controller.GetAll(
            query,
            CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var risultato = Assert.IsType<List<FatturaDto>>(okResult.Value);

        Assert.Single(risultato);
        Assert.Equal(fatture[0], risultato[0]);

        senderMock.Verify(sender => sender.Send(
                It.IsAny<GetFattureQuery>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Crea

    /// <summary>
    /// Verifica che Crea restituisca CreatedAtAction con l'id della fattura creata.
    /// </summary>
    [Fact]
    public async Task Crea_RestituisceCreatedAtActionConId()
    {
        // Arrange
        const int id = 10;

        var command = new CreaFatturaCommand(
            "2026/01",
            100.50m,
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 1, 30),
            false,
            "Prima fattura"
            ,TipoFattura.Altro);

        senderMock
            .Setup(sender => sender.Send(
                command,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(id);

        // Act
        var result = await controller.Crea(
            command,
            CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(
            nameof(FattureController.GetAll),
            createdResult.ActionName);

        Assert.Equal(
            id,
            createdResult.RouteValues!["id"]);

        senderMock.Verify(sender => sender.Send(
                command,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Modifica

    /// <summary>
    /// Verifica che Modifica restituisca NoContent quando la fattura viene modificata.
    /// </summary>
    [Fact]
    public async Task Modifica_FatturaTrovata_RestituisceNoContent()
    {
        // Arrange
        const int id = 10;

        var command = new ModificaFatturaCommand(
            id,
            150.75m,
            new DateOnly(2026, 2, 10),
            new DateOnly(2026, 2, 25),
            false,
            "Nota modificata",
            "2026/02",
            TipoFattura.Luce);

        senderMock
            .Setup(sender => sender.Send(
                It.Is<ModificaFatturaCommand>(c =>
                    c.Id == id &&
                    c.Importo == command.Importo &&
                    c.DataEmissione == command.DataEmissione &&
                    c.DataScadenza == command.DataScadenza &&
                    c.Pagata == command.Pagata &&
                    c.Note == command.Note &&
                    c.MeseRiferimento == command.MeseRiferimento &&
                    c.Tipo == command.Tipo),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await controller.Modifica(
            id,
            command,
            CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.Is<ModificaFatturaCommand>(c =>
                    c.Id == id &&
                    c.Importo == command.Importo &&
                    c.DataEmissione == command.DataEmissione &&
                    c.DataScadenza == command.DataScadenza &&
                    c.Pagata == command.Pagata &&
                    c.Note == command.Note &&
                    c.MeseRiferimento == command.MeseRiferimento &&
                    c.Tipo == command.Tipo),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica che Modifica restituisca NotFound quando la fattura non viene trovata.
    /// </summary>
    [Fact]
    public async Task Modifica_FatturaNonTrovata_RestituisceNotFound()
    {
        // Arrange
        const int id = 999;

        var command = new ModificaFatturaCommand(
            id,
            150.75m,
            new DateOnly(2026, 2, 10),
            new DateOnly(2026, 2, 25),
            false,
            "Nota modificata",
            "2026/02",
            TipoFattura.Gas);

        senderMock
            .Setup(sender => sender.Send(
                It.IsAny<ModificaFatturaCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await controller.Modifica(
            id,
            command,
            CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.IsAny<ModificaFatturaCommand>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Paga

    /// <summary>
    /// Verifica che Paga restituisca NoContent quando la fattura viene pagata.
    /// </summary>
    [Fact]
    public async Task Paga_FatturaNonPagata_RestituisceNoContent()
    {
        // Arrange
        const int id = 10;

        senderMock
            .Setup(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagaFatturaEsito.Pagata);

        // Act
        var result = await controller.Paga(
            id,
            CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica che Paga restituisca Conflict quando la fattura è già stata pagata.
    /// </summary>
    [Fact]
    public async Task Paga_FatturaGiaPagata_RestituisceConflict()
    {
        // Arrange
        const int id = 10;

        senderMock
            .Setup(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagaFatturaEsito.GiaPagata);

        // Act
        var result = await controller.Paga(
            id,
            CancellationToken.None);

        // Assert
        var conflictResult =
            Assert.IsType<ConflictObjectResult>(result);

        Assert.NotNull(conflictResult.Value);

        senderMock.Verify(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica che Paga restituisca NotFound quando la fattura non viene trovata.
    /// </summary>
    [Fact]
    public async Task Paga_FatturaNonTrovata_RestituisceNotFound()
    {
        // Arrange
        const int id = 999;

        senderMock
            .Setup(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagaFatturaEsito.NonTrovata);

        // Act
        var result = await controller.Paga(
            id,
            CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.Is<PagaFatturaCommand>(command => command.Id == id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Elimina

    /// <summary>
    /// Verifica che Elimina restituisca NoContent quando la fattura viene eliminata.
    /// </summary>
    [Fact]
    public async Task Elimina_FatturaTrovata_RestituisceNoContent()
    {
        // Arrange
        const int id = 10;

        senderMock
            .Setup(sender => sender.Send(
                It.Is<EliminaFatturaCommand>(
                    command => command.Id == id),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await controller.Elimina(
            id,
            CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.Is<EliminaFatturaCommand>(
                    command => command.Id == id),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Verifica che Elimina restituisca NotFound quando la fattura non viene trovata.
    /// </summary>
    [Fact]
    public async Task Elimina_FatturaNonTrovata_RestituisceNotFound()
    {
        // Arrange
        const int id = 999;

        senderMock
            .Setup(sender => sender.Send(
                It.IsAny<EliminaFatturaCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await controller.Elimina(
            id,
            CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result);

        senderMock.Verify(sender => sender.Send(
                It.IsAny<EliminaFatturaCommand>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}