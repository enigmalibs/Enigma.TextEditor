using System;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Configuration;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Settings;
using Xunit;

namespace Enigma.TextEditor.Core.UnitTests.Settings;

public sealed class AppSettingsTests
{
    [Fact]
    public void TheDefaults_AreWhatAFreshInstallStartsWith()
    {
        AppSettings settings = new();

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.True(settings.VimEnabled);
        Assert.True(settings.WordWrap);
        Assert.True(settings.ShowMinimap);
        Assert.Equal(10, settings.PaneResizeStep);
        Assert.Equal(AppSettings.DefaultPaneResizeStep, settings.PaneResizeStep);
        Assert.Equal(AppSettings.DefaultFontSize, settings.EditorFontSize);
        Assert.Equal(string.Empty, settings.EditorFontFamily);
        Assert.False(settings.IndentWithTabs);
        Assert.Equal(4, settings.IndentSize);
        Assert.Equal(OperatingSystem.IsWindows() ? LineEndingStyle.CrLf : LineEndingStyle.Lf, settings.DefaultLineEnding);
        AssertDefaultShell(settings);
    }

    [Fact]
    public void ASettingsFileWithTheOldDefaults_KeepsThem()
    {
        using TempSettingsFolder folder = new();
        LineEndingStyle notThisPlatforms = OperatingSystem.IsWindows() ? LineEndingStyle.Lf : LineEndingStyle.CrLf;
        folder.WriteSettingsFile($"{{ \"WordWrap\": false, \"PaneResizeStep\": 5, \"DefaultLineEnding\": \"{notThisPlatforms}\" }}");

        AppSettings read = SettingsLoader.Load(folder.SettingsFile).Config.Value;

        Assert.False(read.WordWrap);
        Assert.Equal(5, read.PaneResizeStep);
        Assert.Equal(notThisPlatforms, read.DefaultLineEnding);
    }

    [Fact]
    public void AMissingFile_LoadsTheDefaultsWithoutAFailure()
    {
        using TempSettingsFolder folder = new();

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.True(result.Config.Value.VimEnabled);
    }

    [Fact]
    public async Task EverySetting_SurvivesAWriteAndARead()
    {
        using TempSettingsFolder folder = new();

        ConfigLoadResult<AppSettings> written = SettingsLoader.Load(folder.SettingsFile);
        written.Config.Value.Theme = AppTheme.Light;
        written.Config.Value.VimEnabled = false;
        written.Config.Value.WordWrap = true;
        written.Config.Value.ShowMinimap = false;
        written.Config.Value.PaneResizeStep = 4;
        written.Config.Value.EditorFontSize = 20;
        written.Config.Value.EditorFontFamily = "JetBrains Mono";
        written.Config.Value.IndentWithTabs = true;
        written.Config.Value.IndentSize = 2;
        written.Config.Value.DefaultLineEnding = LineEndingStyle.CrLf;
        written.Config.Value.MenuBarPlacement = MenuBarPlacement.InTitleBar;
        written.Config.Value.NavigationBarSide = NavigationBarSide.Right;
        written.Config.Value.NavigationBarDisplay = NavigationBarDisplay.LargeIconAndTitle;
        written.Config.Value.ShowWindowTitle = false;
        written.Config.Value.ShowStatusBar = false;
        written.Config.Value.WindowCornerRadius = 0;
        await written.Config.WriteAsync(TestContext.Current.CancellationToken);

        AppSettings read = SettingsLoader.Load(folder.SettingsFile).Config.Value;

        Assert.Equal(AppTheme.Light, read.Theme);
        Assert.False(read.VimEnabled);
        Assert.True(read.WordWrap);
        Assert.False(read.ShowMinimap);
        Assert.Equal(4, read.PaneResizeStep);
        Assert.Equal(20, read.EditorFontSize);
        Assert.Equal("JetBrains Mono", read.EditorFontFamily);
        Assert.True(read.IndentWithTabs);
        Assert.Equal(2, read.IndentSize);
        Assert.Equal(LineEndingStyle.CrLf, read.DefaultLineEnding);
        Assert.Equal(MenuBarPlacement.InTitleBar, read.MenuBarPlacement);
        Assert.Equal(NavigationBarSide.Right, read.NavigationBarSide);
        Assert.Equal(NavigationBarDisplay.LargeIconAndTitle, read.NavigationBarDisplay);
        Assert.False(read.ShowWindowTitle);
        Assert.False(read.ShowStatusBar);
        Assert.Equal(0, read.WindowCornerRadius);
    }

    [Fact]
    public void ASettingsFileFromBeforeTheShellSettings_HasTheirDefaults()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"Theme\": \"Dark\", \"WordWrap\": false }");

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.Equal(AppTheme.Dark, result.Config.Value.Theme);
        AssertDefaultShell(result.Config.Value);
    }

    [Theory]
    [InlineData("\"MenuBarPlacement\": \"Hidden\"")]
    [InlineData("\"NavigationBarSide\": 9")]
    [InlineData("\"NavigationBarDisplay\": \"Huge\"")]
    [InlineData("\"WindowCornerRadius\": 17")]
    [InlineData("\"WindowCornerRadius\": -1")]
    public void AShellSettingThatIsNotOne_IsRefused(string entry)
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile($"{{ {entry} }}");

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.NotNull(result.Failure);
        AssertDefaultShell(result.Config.Value);
    }

    // What lets a settings file go back to the version before: it holds keys that one does not know.
    [Fact]
    public void AKeyThatIsNotKnown_IsIgnored()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"ASettingOfALaterVersion\": \"yes\", \"WordWrap\": false }");

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.False(result.Config.Value.WordWrap);
    }

    private static void AssertDefaultShell(AppSettings settings)
    {
        Assert.Equal(MenuBarPlacement.BelowTitleBar, settings.MenuBarPlacement);
        Assert.Equal(NavigationBarSide.Left, settings.NavigationBarSide);
        Assert.Equal(NavigationBarDisplay.SmallIcon, settings.NavigationBarDisplay);
        Assert.True(settings.ShowWindowTitle);
        Assert.True(settings.ShowStatusBar);
        Assert.Equal(AppSettings.DefaultCornerRadius, settings.WindowCornerRadius);
    }

    [Fact]
    public void ASettingsFileFromBeforeTheMinimap_ShowsIt()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"WordWrap\": true }");

        AppSettings read = SettingsLoader.Load(folder.SettingsFile).Config.Value;

        Assert.True(read.ShowMinimap);
    }

    [Fact]
    public void ASettingsFileFromBeforeTheFontSetting_UsesTheBuiltInStack()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"EditorFontSize\": 18 }");

        AppSettings read = SettingsLoader.Load(folder.SettingsFile).Config.Value;

        Assert.Equal(18, read.EditorFontSize);
        Assert.Equal(string.Empty, read.EditorFontFamily);
    }

    [Fact]
    public void EnumsAreWrittenByName()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"Theme\": \"Dark\", \"DefaultLineEnding\": \"CrLf\" }");

        AppSettings read = SettingsLoader.Load(folder.SettingsFile).Config.Value;

        Assert.Equal(AppTheme.Dark, read.Theme);
        Assert.Equal(LineEndingStyle.CrLf, read.DefaultLineEnding);
    }
}
