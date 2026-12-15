using Avalonia;
using AVALegacyLens.Mcp;

namespace AVALegacyLens;

internal static class Program
{
    /// <summary>
    /// Starts the window, on a folder to scan or a .lens file to open if one is given. With <c>--mcp</c> it opens no
    /// window: it serves the Model Context Protocol for AI agents instead (see <see cref="McpCommandLine"/>). With
    /// <c>install-desktop</c> or <c>uninstall-desktop</c> it puts itself in (or takes itself out of) the Linux app
    /// launcher (<see cref="DesktopEntry"/>), and opens no window either.
    /// </summary>
    [STAThread]
    public static int Main(string[] args)
    {
        if (DesktopEntry.IsCommand(args)) return DesktopEntry.Run(args[0].ToLowerInvariant(), Console.Out, Console.Error);
        if (McpCommandLine.Wanted(args)) return Agents.AgentMain.Run(args);
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UsePlatformDetect()
        .WithInterFont()
        .LogToTrace();
}
