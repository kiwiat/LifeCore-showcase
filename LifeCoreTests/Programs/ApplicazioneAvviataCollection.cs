namespace LifeCoreTests.Programs;

/// <summary>
/// Test che avviano l'API intera con <c>WebApplicationFactory</c> sullo stesso database SQL Server.
/// Girano uno alla volta: all'avvio l'API registra i job in background (controlla e poi inserisce),
/// e due avvii in parallelo possono inserire lo stesso job (violazione di PK_BackgroundJobs, vista in CI).
/// </summary>
[CollectionDefinition(Nome, DisableParallelization = true)]
public sealed class ApplicazioneAvviataCollection
{
    public const string Nome = "Applicazione avviata";
}
