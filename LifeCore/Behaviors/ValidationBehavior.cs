using FluentValidation;
using MediatR;

namespace LifeCore.Behaviors;

public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (!validators.Any())
            return await next(ct);

        var context = new ValidationContext<TRequest>(request);
        var risultati = await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, ct)));
        var errori = risultati.SelectMany(r => r.Errors).Where(e => e is not null).ToList();

        if (errori.Count != 0)
            throw new ValidationException(errori);

        return await next(ct);
    }
}