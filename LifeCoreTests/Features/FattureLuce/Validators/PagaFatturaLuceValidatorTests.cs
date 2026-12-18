using LifeCore.Features.FattureLuce.Commands;
using LifeCore.Features.FattureLuce.Validators.Commands;

namespace LifeCoreTests.Features.FattureLuce.Validators;

public class PagaFatturaLuceValidatorTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public async Task Validate_Id_DeveEssereMaggioreDiZero(
        int id,
        bool expectedValid)
    {
        PagaFatturaCommand command = new(id);

        PagaFatturaLuceValidator validator = new();

        FluentValidation.Results.ValidationResult result =
            await validator.ValidateAsync(command);

        Assert.Equal(expectedValid, result.IsValid);
    }
}