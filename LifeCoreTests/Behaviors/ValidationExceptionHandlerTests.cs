using FluentValidation;
using FluentValidation.Results;
using LifeCore.Behaviors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace LifeCoreTests.Behaviors;

/// <summary>
/// Contiene i test unitari per il ValidationExceptionHandler.
/// </summary>
public class ValidationExceptionHandlerTests
{
    #region ValidationException

    /// <summary>
    /// Verifica che una ValidationException venga gestita come errore 400
    /// e che il ProblemDetailsService venga utilizzato per scrivere la risposta.
    /// </summary>
    [Fact]
    public async Task TryHandleAsync_ValidationException_RestituisceTrueEEsegueProblemDetails()
    {
        // Arrange
        var problemDetailsMock = new Mock<IProblemDetailsService>();

        problemDetailsMock
            .Setup(service => service.TryWriteAsync(
                It.IsAny<ProblemDetailsContext>()))
            .Returns(new ValueTask<bool>(true));

        var handler = new ValidationExceptionHandler(
            problemDetailsMock.Object);

        var httpContext = new DefaultHttpContext();

        var errors = new[]
        {
            new ValidationFailure(
                "Importo",
                "L'importo deve essere maggiore di zero."),
            new ValidationFailure(
                "Importo",
                "L'importo non può essere superiore al limite previsto."),
            new ValidationFailure(
                "MeseRiferimento",
                "Il mese di riferimento non è valido.")
        };

        var exception = new ValidationException(errors);

        // Act
        var result = await handler.TryHandleAsync(
            httpContext,
            exception,
            CancellationToken.None);

        // Assert
        Assert.True(result);
        Assert.Equal(
            StatusCodes.Status400BadRequest,
            httpContext.Response.StatusCode);

        problemDetailsMock.Verify(
            service => service.TryWriteAsync(
                It.Is<ProblemDetailsContext>(context =>
                    context.HttpContext == httpContext &&
                    context.Exception == exception &&
                    context.ProblemDetails is ValidationProblemDetails)),
            Times.Once);
    }

    /// <summary>
    /// Verifica che gli errori della ValidationException vengano raggruppati
    /// per nome della proprietà e inseriti nei ValidationProblemDetails.
    /// </summary>
    [Fact]
    public async Task TryHandleAsync_ValidationException_RaggruppaGliErroriPerProprieta()
    {
        // Arrange
        var problemDetailsMock = new Mock<IProblemDetailsService>();

        ProblemDetailsContext? capturedContext = null;

        problemDetailsMock
            .Setup(service => service.TryWriteAsync(
                It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(context =>
                capturedContext = context)
            .Returns(new ValueTask<bool>(true));

        var handler = new ValidationExceptionHandler(
            problemDetailsMock.Object);

        var httpContext = new DefaultHttpContext();

        var errors = new[]
        {
            new ValidationFailure(
                "Importo",
                "Errore importo 1"),
            new ValidationFailure(
                "Importo",
                "Errore importo 2"),
            new ValidationFailure(
                "Note",
                "Errore note")
        };

        var exception = new ValidationException(errors);

        // Act
        await handler.TryHandleAsync(
            httpContext,
            exception,
            CancellationToken.None);

        // Assert
        var problemDetails =
            Assert.IsType<ValidationProblemDetails>(
                capturedContext!.ProblemDetails);

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            problemDetails.Status);

        Assert.Equal(
            "Errore di validazione",
            problemDetails.Title);

        Assert.True(problemDetails.Errors.TryGetValue("Importo", out var importo));
        Assert.Equal(
            new[]
            {
                "Errore importo 1",
                "Errore importo 2"
            },
            importo);

        Assert.True(problemDetails.Errors.TryGetValue("Note", out var note));
        Assert.Equal(
            new[]
            {
                "Errore note"
            },
            note);
    }

    #endregion

    #region Eccezione non di validazione

    /// <summary>
    /// Verifica che un'eccezione diversa da ValidationException non venga gestita
    /// dal handler e che il ProblemDetailsService non venga chiamato.
    /// </summary>
    [Fact]
    public async Task TryHandleAsync_EccezioneNonDiValidazione_RestituisceFalse()
    {
        // Arrange
        var problemDetailsMock = new Mock<IProblemDetailsService>();

        var handler = new ValidationExceptionHandler(
            problemDetailsMock.Object);

        var httpContext = new DefaultHttpContext();

        var exception = new InvalidOperationException(
            "Errore generico.");

        // Act
        var result = await handler.TryHandleAsync(
            httpContext,
            exception,
            CancellationToken.None);

        // Assert
        Assert.False(result);

        problemDetailsMock.Verify(
            service => service.TryWriteAsync(
                It.IsAny<ProblemDetailsContext>()),
            Times.Never);
    }

    #endregion
}