using Avalonia;
using Avalonia.Styling;
using Enigma.TextEditor.Core.Settings;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Services;

/// <summary>
/// The theme setting on the real application: which variant it asks for, and which one is said to be on screen.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ThemeServiceTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheThemeOnScreen_IsSaid_AndItsChangesToo()
        => fixture.Run(() =>
        {
            Application application = Application.Current!;
            ThemeVariant? before = application.RequestedThemeVariant;

            try
            {
                ThemeService service = new(application);
                service.Apply(AppTheme.Light);
                int changes = 0;
                service.Changed += (_, _) => changes++;

                Assert.False(service.IsDark);

                service.Apply(AppTheme.Dark);
                Assert.True(service.IsDark);
                Assert.Equal(1, changes);

                // Already on screen: nothing changes.
                service.Apply(AppTheme.Dark);
                Assert.Equal(1, changes);

                // The system's, whichever it is here.
                service.Apply(AppTheme.System);
                Assert.Equal(application.ActualThemeVariant == ThemeVariant.Dark, service.IsDark);
            }
            finally
            {
                application.RequestedThemeVariant = before;
            }
        });
}
