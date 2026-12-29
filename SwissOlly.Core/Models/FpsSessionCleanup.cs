namespace SwissOlly.Core.Models;

/// <summary>
/// Which FPS trace sessions left behind by other SwissOlly processes to stop. ETW sessions outlive
/// the process that started them, and Windows allows only 64 at once.
/// </summary>
public static class FpsSessionCleanup
{
    /// <summary>1.2.1 and later name each session after its process: "SwissOllyFpsSession-1234".</summary>
    public const string SessionPrefix = "SwissOllyFpsSession";

    /// <summary>
    /// True when the session should be stopped:
    /// <list type="bullet">
    /// <item>"SwissOllyFpsSession-&lt;pid&gt;" whose process is gone (or isn't SwissOlly any more);</item>
    /// <item>"SwissOllyFpsSession", the one shared name 1.2.0 and earlier used, when no other
    /// SwissOlly is running, since an older copy beside this one would still be reading it.</item>
    /// </list>
    /// Never this process's own session, and nothing that isn't SwissOlly's.
    /// </summary>
    public static bool ShouldStop(string? name, int ownPid, Func<int, bool> isRunningSwissOlly, Func<bool> anotherSwissOllyRunning)
    {
        if (name is null)
        {
            return false;
        }

        if (string.Equals(name, SessionPrefix, StringComparison.Ordinal))
        {
            return !anotherSwissOllyRunning();
        }

        var ownPrefix = SessionPrefix + "-";
        return name.StartsWith(ownPrefix, StringComparison.Ordinal)
            && int.TryParse(name.AsSpan(ownPrefix.Length), out var ownerPid)
            && ownerPid != ownPid
            && !isRunningSwissOlly(ownerPid);
    }
}
