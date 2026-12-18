using System.Diagnostics;

namespace LifeCore.Diagnostics;

/// <summary>
/// Sorgente delle trace applicative di LifeCore.
/// Il nome coincide con quello del progetto, così viene raccolta
/// automaticamente da AddServiceDefaults.
/// </summary>
public static class LifeCoreTelemetry
{
    public static readonly ActivitySource Source = new("LifeCore");
}
