using LifeCore.Features.Candidature.Commands;

namespace LifeCore.Features.Candidature.Validators;

/// <summary>
/// Valida i dati di una nuova candidatura (regole in <see cref="DatiCandidaturaValidator{T}"/>).
/// </summary>
public class CreateCandidaturaValidator
    : DatiCandidaturaValidator<CreateCandidaturaCommand>;
