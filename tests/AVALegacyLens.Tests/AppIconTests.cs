using Avalonia.Controls;

namespace AVALegacyLens.Tests;

/// <summary>The program's icon: on every window, in the program, and the Linux desktop entry (install-desktop).</summary>
public sealed class AppIconTests
{
    [Fact]
    public void Every_window_wears_the_icon() => HeadlessApp.Run(() =>
    {
        // The main window, the connection dialog, and a plain Window as the other dialogs (Connect an Agent, the AI Chat's) is: App's style
        // gives each the icon.
        var main = new MainWindow();
        var dialog = new Window();
        var connection = new ConnectionDialog();
        try
        {
            main.Show();
            dialog.Show();
            connection.Show();
            Assert.NotNull(main.Icon);
            Assert.NotNull(dialog.Icon);
            Assert.NotNull(connection.Icon);
        }
        finally
        {
            connection.Close();
            dialog.Close();
            main.Close();
        }
    });

    [Fact]
    public void The_program_carries_the_picture_for_the_desktop_entry()
    {
        using var png = typeof(DesktopEntry).Assembly.GetManifestResourceStream("AppIcon.png");
        Assert.NotNull(png);
        var header = new byte[8];
        png.ReadExactly(header);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }, header);
    }

    [Fact]
    public void The_entry_runs_the_program_with_its_icon_and_matches_its_window()
    {
        var lines = DesktopEntry.Text("/opt/AVALegacyLens/AVALegacyLens", "/home/me/.local/share/icons/hicolor/512x512/apps/avalegacylens.png").Split('\n');
        Assert.Equal("[Desktop Entry]", lines[0]);
        Assert.Contains("Name=AVALegacyLens", lines);
        Assert.Contains("Exec=\"/opt/AVALegacyLens/AVALegacyLens\" %F", lines);
        Assert.Contains("TryExec=/opt/AVALegacyLens/AVALegacyLens", lines);
        Assert.Contains("Icon=/home/me/.local/share/icons/hicolor/512x512/apps/avalegacylens.png", lines);
        Assert.Contains("Categories=Development;", lines);
        Assert.Contains("StartupWMClass=AVALegacyLens", lines);
    }

    [Theory]
    [InlineData("/opt/My Tools/AVALegacyLens", "\"/opt/My Tools/AVALegacyLens\"")]
    [InlineData("/opt/a\"b/AVALegacyLens", "\"/opt/a\\\\\"b/AVALegacyLens\"")]
    [InlineData("/opt/$HOME/AVALegacyLens", "\"/opt/\\\\$HOME/AVALegacyLens\"")]
    [InlineData("/opt/100%/AVALegacyLens", "\"/opt/100%%/AVALegacyLens\"")]
    public void Exec_quotes_the_path_as_the_spec_says(string path, string expected) =>
        Assert.Equal(expected, DesktopEntry.Quote(path));

    [Fact]
    public void Install_writes_the_entry_and_icon_and_uninstall_takes_them_away()
    {
        var home = Directory.CreateTempSubdirectory();
        try
        {
            var written = DesktopEntry.Install(home.FullName, "/opt/AVALegacyLens/AVALegacyLens", [1, 2, 3]);
            Assert.Equal([Path.Combine(home.FullName, "applications", "avalegacylens.desktop"),
                          Path.Combine(home.FullName, "icons", "hicolor", "512x512", "apps", "avalegacylens.png")], written);
            Assert.Contains("Icon=" + written[1], File.ReadAllText(written[0]));
            DesktopEntry.Install(home.FullName, "/elsewhere/AVALegacyLens", [4]);       // after moving: replaced
            Assert.Contains("TryExec=/elsewhere/AVALegacyLens", File.ReadAllText(written[0]));
            Assert.Equal(written, DesktopEntry.Uninstall(home.FullName));
            Assert.Empty(DesktopEntry.Uninstall(home.FullName));
        }
        finally { home.Delete(recursive: true); }
    }

    [Fact]
    public void The_commands_are_recognised_and_the_data_folder_is_XDGs()
    {
        Assert.True(DesktopEntry.IsCommand(["install-desktop"]));
        Assert.True(DesktopEntry.IsCommand(["UNINSTALL-DESKTOP"]));
        Assert.False(DesktopEntry.IsCommand(["--mcp"]));
        Assert.False(DesktopEntry.IsCommand(["system.lens"]));
        Assert.False(DesktopEntry.IsCommand([]));
        Assert.Equal("/data", DesktopEntry.DataHome("/data", "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome(null, "/home/me"));
        Assert.Equal(Path.Combine("/home/me", ".local", "share"), DesktopEntry.DataHome("relative", "/home/me"));
    }
}
