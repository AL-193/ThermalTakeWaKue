namespace TtLcd.Sensors;

/// <summary>Plain-language hints for sensor problems that are easy to cause by accident.</summary>
internal static class SensorDiagnostics
{
    public const string PawnIoInstallCommand = "winget install --id namazso.PawnIO";

    public const string PawnIoMissing =
        "PawnIO driver not found: CPU temperature and mainboard fan speeds are unavailable. " +
        $"Install it with '{PawnIoInstallCommand}' and restart this service (see README).";

    /// <summary>The warning to log at start-up, or null when PawnIO is available.</summary>
    public static string? CheckPawnIo(bool installed) => installed ? null : PawnIoMissing;
}
