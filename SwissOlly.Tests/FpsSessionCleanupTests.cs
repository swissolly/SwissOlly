using SwissOlly.Core.Models;

namespace SwissOlly.Tests;

public class FpsSessionCleanupTests
{
    private const int Own = 1000;

    private static bool Stop(string? name, Func<int, bool>? running = null, bool another = false) =>
        FpsSessionCleanup.ShouldStop(name, Own, running ?? (_ => false), () => another);

    [Fact]
    public void A_Numbered_Session_Whose_Process_Is_Gone_Is_Stopped()
    {
        Assert.True(Stop("SwissOllyFpsSession-4321"));
    }

    [Fact]
    public void A_Numbered_Session_Of_A_Running_SwissOlly_Is_Kept()
    {
        Assert.False(Stop("SwissOllyFpsSession-4321", running: pid => pid == 4321));
    }

    [Fact]
    public void This_Process_Never_Stops_Its_Own_Session()
    {
        Assert.False(Stop($"SwissOllyFpsSession-{Own}"));
    }

    [Fact]
    public void The_Unnumbered_120_Session_Is_Stopped_When_No_Other_SwissOlly_Runs()
    {
        Assert.True(Stop("SwissOllyFpsSession", another: false));
    }

    [Fact]
    public void The_Unnumbered_120_Session_Is_Kept_While_Another_SwissOlly_Runs()
    {
        Assert.False(Stop("SwissOllyFpsSession", another: true));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("SwissOllyFpsProbe")]
    [InlineData("SwissOllyFpsSession-abc")]
    [InlineData("swissollyfpssession")]
    [InlineData("PresentMon")]
    [InlineData("NT Kernel Logger")]
    public void Other_Sessions_Are_Never_Touched(string? name)
    {
        Assert.False(Stop(name));
    }
}
