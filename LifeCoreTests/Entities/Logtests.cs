using LifeCore.Domain.Entities;

namespace LifeCoreTests.Entities;

public class Logtests
{
    /// <summary>
    /// Verifica che l'entità Log esponga correttamente
    /// tutte le proprietà persistibili.
    /// </summary>
    [Fact]
    public void Log_Proprieta_SonoAssegnabili()
    {
        DateTime timestamp = new(2026, 10, 2, 12, 30, 0);

        Log log = new()
        {
            Id = 1,
            Message = "Messaggio di test",
            MessageTemplate = "Template {Id}",
            Level = "Information",
            TimeStamp = timestamp,
            Exception = "Exception di test",
            LogEvent = """{"EventId":1}""",
            Richiesta = "TestRequest",
            DurataMs = 150
        };

        Assert.Equal(1, log.Id);
        Assert.Equal("Messaggio di test", log.Message);
        Assert.Equal("Template {Id}", log.MessageTemplate);
        Assert.Equal("Information", log.Level);
        Assert.Equal(timestamp, log.TimeStamp);
        Assert.Equal("Exception di test", log.Exception);
        Assert.Equal("""{"EventId":1}""", log.LogEvent);
        Assert.Equal("TestRequest", log.Richiesta);
        Assert.Equal(150, log.DurataMs);
    }
}