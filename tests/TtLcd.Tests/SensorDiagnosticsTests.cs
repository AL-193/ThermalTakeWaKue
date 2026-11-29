using TtLcd.Sensors;

namespace TtLcd.Tests;

public class SensorDiagnosticsTests
{
    [Fact]
    public void No_warning_when_pawnio_is_installed()
    {
        Assert.Null(SensorDiagnostics.CheckPawnIo(installed: true));
    }

    [Fact]
    public void Missing_pawnio_names_the_symptoms_and_the_fix()
    {
        var warning = SensorDiagnostics.CheckPawnIo(installed: false);

        Assert.NotNull(warning);
        Assert.Contains("PawnIO", warning);
        Assert.Contains("CPU temperature", warning);
        Assert.Contains("fan", warning);
        Assert.Contains("winget install --id namazso.PawnIO", warning);
    }
}
