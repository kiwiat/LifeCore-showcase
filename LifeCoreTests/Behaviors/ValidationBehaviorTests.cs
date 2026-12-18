using FluentValidation;
using LifeCore.Behaviors;
using MediatR;
using Moq;

namespace LifeCoreTests.Behaviors;

/// <summary>
/// Contiene i test unitari per il ValidationBehavior.
/// </summary>
public class ValidationBehaviorTests
{
    #region Nessun validator

    /// <summary>
    /// Verifica che, in assenza di validator, il behavior esegua
    /// direttamente il comportamento successivo.
    /// </summary>
    [Fact]
    public async Task Handle_NessunValidator_EsegueNext()
    {
        // Arrange
        var validators = Enumerable.Empty<IValidator<TestRequest>>();

        var behavior = new ValidationBehavior<TestRequest, string>(
            validators);

        const string rispostaAttesa = "Risposta test";

        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        nextMock
            .Setup(next => next(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rispostaAttesa);

        // Act
        var risposta = await behavior.Handle(
            new TestRequest("valore valido"),
            nextMock.Object,
            CancellationToken.None);

        // Assert
        Assert.Equal(rispostaAttesa, risposta);

        nextMock.Verify(
            next => next(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Validazione corretta

    /// <summary>
    /// Verifica che, quando tutti i validator sono validi,
    /// il behavior esegua il comportamento successivo.
    /// </summary>
    [Fact]
    public async Task Handle_ValidazioneSuperata_EsegueNext()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<TestRequest>>();

        validatorMock
            .Setup(validator => validator.ValidateAsync(
                It.IsAny<ValidationContext<TestRequest>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult());

        var behavior = new ValidationBehavior<TestRequest, string>(
            new[] { validatorMock.Object });

        const string rispostaAttesa = "Risposta test";

        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        nextMock
            .Setup(next => next(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rispostaAttesa);

        // Act
        var risposta = await behavior.Handle(
            new TestRequest("valore valido"),
            nextMock.Object,
            CancellationToken.None);

        // Assert
        Assert.Equal(rispostaAttesa, risposta);

        validatorMock.Verify(
            validator => validator.ValidateAsync(
                It.IsAny<ValidationContext<TestRequest>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        nextMock.Verify(
            next => next(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion

    #region Validazione fallita

    /// <summary>
    /// Verifica che, quando la validazione fallisce, il behavior
    /// sollevi una ValidationException e non esegua il comportamento successivo.
    /// </summary>
    [Fact]
    public async Task Handle_ValidazioneFallita_LanciaValidationExceptionESaltaNext()
    {
        // Arrange
        var validatorMock = new Mock<IValidator<TestRequest>>();

        var failure = new FluentValidation.Results.ValidationFailure(
            nameof(TestRequest.Valore),
            "Il valore non è valido.");

        validatorMock
            .Setup(validator => validator.ValidateAsync(
                It.IsAny<ValidationContext<TestRequest>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FluentValidation.Results.ValidationResult(
                new[] { failure }));

        var behavior = new ValidationBehavior<TestRequest, string>(
            new[] { validatorMock.Object });

        var nextMock = new Mock<RequestHandlerDelegate<string>>();

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => behavior.Handle(
                new TestRequest("valore non valido"),
                nextMock.Object,
                CancellationToken.None));

        // Assert
        Assert.Single(exception.Errors);
        Assert.Equal(
            "Il valore non è valido.",
            exception.Errors.Single().ErrorMessage);

        validatorMock.Verify(
            validator => validator.ValidateAsync(
                It.IsAny<ValidationContext<TestRequest>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        nextMock.Verify(
            next => next(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    /// <summary>
    /// Request utilizzata esclusivamente per i test del ValidationBehavior.
    /// </summary>
    public sealed record TestRequest(string Valore) : IRequest<string>;
}