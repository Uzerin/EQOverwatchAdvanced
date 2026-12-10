using EQOverwatch.App.Help;
using Xunit;

namespace EQOverwatch.App.Tests;

public class HelpPagesEditionTests
{
    [Fact]
    public void Auto_press_has_help_on_the_alerts_page()
    {
        HelpPage alerts = HelpPages.Load().First(t => t.Name == "Settings").Page("Alerts")!;
        Assert.Contains(alerts.Sections, s => s.Heading == "Auto-press on my CH turn");
        Assert.Contains(alerts.Sections, s => s.Heading == "Alerts");
    }
}
