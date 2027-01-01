using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using SkiaSharp;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The links of the Markdown preview, which lead only where they may, and its images, which come only from the disk.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MarkdownLinksAndImagesTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ALinkToTheWeb_GoesToTheSystem()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                "Some text before [the **link**](https://example.org/a), and <someone@example.org> after.\n\n- in a list, www.example.org");

            await ClickAsync(host, "the ");
            await ClickAsync(host, "link");
            await ClickAsync(host, "someone@example.org");
            await ClickAsync(host, "www.example.org");

            Assert.Equal(["https://example.org/a", "https://example.org/a", "mailto:someone@example.org", "http://www.example.org/"], host.Links.Opened);
            Assert.Null(host.Status);

            // Beside a link there is none.
            await ClickAsync(host, "Some");
            await ClickAsync(host, "after");
            Assert.Equal(4, host.Links.Opened.Count);

            host.Links.Answer = false;
            await ClickAsync(host, "link");
            Assert.Contains("https://example.org/a", host.Status, StringComparison.Ordinal);
        });

    [Fact]
    public void ALinkOfAnotherKind_IsRefused_AndSaidSo()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("[run](javascript:alert) and [share](//server/share/a.md)");

            await ClickAsync(host, "run");
            Assert.Contains("javascript:alert", host.Status, StringComparison.Ordinal);
            await ClickAsync(host, "share");
            Assert.Contains("//server/share/a.md", host.Status, StringComparison.Ordinal);
            Assert.Empty(host.Links.Opened);
        });

    [Fact]
    public void ALink_SaysWhereItLeads_AndCanBeSelected()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("before [link text](https://example.org/a) after");
            MarkdownTextBlock text = Assert.Single(host.All<MarkdownTextBlock>());

            host.Window.MouseMove(PointOf(host, "link"));
            Assert.Equal("https://example.org/a", Assert.IsType<TextBlock>(ToolTip.GetTip(text)).Text);
            host.Window.MouseMove(PointOf(host, "after"));
            Assert.Null(ToolTip.GetTip(text));

            host.Window.MouseDown(PointOf(host, "link"), MouseButton.Left);
            host.Window.MouseMove(PointOf(host, "text"), RawInputModifiers.LeftMouseButton);
            host.Window.MouseUp(PointOf(host, "text"), MouseButton.Left);
            await UiWait.SettleAsync();
            Assert.NotEqual(text.SelectionStart, text.SelectionEnd);
            Assert.Empty(host.Links.Opened);
        });

    [Fact]
    public void ALinkToAHeading_BringsItToTheTop()
        => fixture.RunAsync(async () =>
        {
            string filler = string.Join("\n\n", Enumerable.Range(0, 60).Select(index => $"Paragraph {index}"));
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync($"[down](#the-end) [near](#near) [nowhere](#nowhere)\n\n## Near\n\n{filler}\n\n## The end\n\n[up](#)\n\n{filler}");
            ScrollViewer scroll = host.View.FindControl<ScrollViewer>("Scroll")!;

            await ClickAsync(host, "nowhere");
            Assert.Contains("#nowhere", host.Status, StringComparison.Ordinal);
            Assert.Equal(0, scroll.Offset.Y);

            // On the first screen as well: that is where the link leads.
            await ClickAsync(host, "near");
            Assert.Equal(0, TopOf("Near"), 2.0);

            scroll.Offset = default;
            await UiWait.SettleAsync();
            await ClickAsync(host, "down");
            Assert.Equal(0, TopOf("The end"), 2.0);

            await ClickAsync(host, "up");
            Assert.Equal(0, scroll.Offset.Y);

            double TopOf(string heading)
                => host.All<MarkdownBlockView>().Single(view => view.Block!.Source == $"## {heading}").TranslatePoint(default, scroll)!.Value.Y;
        });

    [Fact]
    public void ALinkToAFile_OpensItInATab()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            harness.Folder.Write("other notes.md", "# Other");
            await harness.Workspace.OpenAsync(harness.Folder.Write("a.md", "[a](gone.md)"));
            MarkdownPreviewViewModel preview = harness.SidePanel.Markdown;
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => preview.Blocks.Count == 1);

            await preview.FollowLinkCommand.ExecuteAsync("gone.md");
            Assert.Contains(harness.Folder.PathOf("gone.md"), harness.StatusLine.Current, StringComparison.Ordinal);

            // A folder is not a file either.
            await preview.FollowLinkCommand.ExecuteAsync("..");
            Assert.StartsWith("There is no file", harness.StatusLine.Current, StringComparison.Ordinal);

            await preview.FollowLinkCommand.ExecuteAsync("other%20notes.md#other");
            await UiWait.UntilAsync(() => harness.Workspace.ActiveTab?.Document?.FilePath == harness.Folder.PathOf("other notes.md"), "the file was opened");

            harness.Workspace.NewDocument();
            await UiWait.UntilAsync(() => preview.Message is not null, "the new document was followed");
            await preview.FollowLinkCommand.ExecuteAsync("other.md");
            Assert.StartsWith("Save this document first", harness.StatusLine.Current, StringComparison.Ordinal);
        });

    [Fact]
    public void AnImageOnTheDisk_IsShown_NoWiderThanTheText()
        => fixture.RunAsync(async () =>
        {
            using TempFolder folder = new();
            Directory.CreateDirectory(folder.PathOf("img"));
            WritePng(folder.PathOf("img/small one.png"), 40, 30);
            WritePng(folder.PathOf("wide.png"), 1000, 500);
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                "Before ![a small one](img/small%20one.png) after\n\n- item\n\n  [![wide](wide.png)](https://example.org/wide)", width: 500, path: folder.PathOf("a.md"));
            await UiWait.UntilAsync(() => host.All<Image>("mdImage").Count == 2, "the images were read");
            await UiWait.SettleAsync();

            Image small = host.All<Image>("mdImage")[0];
            Assert.Equal(new Size(40, 30), small.Bounds.Size);
            Assert.Equal("a small one", AutomationProperties.GetName(small));

            Image wide = host.All<Image>("mdImage")[1];
            CheckWide();
            double before = wide.Bounds.Width;

            // And follows the panel.
            host.Window.Width = 350;
            await UiWait.SettleAsync();
            CheckWide();
            Assert.Equal(before - 150, wide.Bounds.Width, 2.0);

            // In a link, it is the link.
            await ClickAtAsync(host, wide.TranslatePoint(new Point(20, 20), host.Window)!.Value);
            Assert.Equal(["https://example.org/wide"], host.Links.Opened);

            void CheckWide()
            {
                Assert.InRange(wide.TranslatePoint(new Point(wide.Bounds.Width, 0), host.Window)!.Value.X, 0, host.Window.ClientSize.Width);
                Assert.Equal(wide.Bounds.Width / 2, wide.Bounds.Height, 1.0);
            }
        });

    [Fact]
    public void AnImageThatIsNotThere_IsItsDescription_AndLeadsToIt()
        => fixture.RunAsync(async () =>
        {
            using TempFolder folder = new();
            folder.Write("text.png", "not a picture");
            WritePng(folder.PathOf("long.png"), 17_000, 1);
            WritePng(folder.PathOf("full.png"), 10, 10);
            string rooted = folder.PathOf("full.png").Replace('\\', '/');
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                $"![remote](https://example.org/a.png) ![](gone.png) ![text](text.png) ![long](long.png) ![rooted]({rooted}) ![share](//server/a.png)",
                path: folder.PathOf("a.md"));
            await Task.Delay(300, TestContext.Current.CancellationToken);
            await UiWait.SettleAsync();

            Assert.Empty(host.All<Image>("mdImage"));
            Assert.Equal(["remote gone.png text long rooted share"], host.Texts());

            await ClickAsync(host, "remote");
            Assert.Equal(["https://example.org/a.png"], host.Links.Opened);
        });

    [Fact]
    public void AnImage_StaysWhileItsTextIsEdited_AndFollowsItsFile()
        => fixture.RunAsync(async () =>
        {
            using TempFolder folder = new();
            string file = folder.PathOf("a.png");
            WritePng(file, 40, 30);
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("![a](a.png) text", path: folder.PathOf("a.md"));
            await UiWait.UntilAsync(() => host.All<Image>("mdImage").Count == 1, "the image was read");
            object source = host.All<Image>("mdImage")[0].Source!;

            await host.EditAsync(host.Document.Document.TextLength, 0, "!");
            Assert.Same(source, host.All<Image>("mdImage")[0].Source);

            WritePng(file, 60, 50);
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(1));
            await host.EditAsync(host.Document.Document.TextLength, 0, "!");
            await UiWait.UntilAsync(() => host.All<Image>("mdImage") is [{ Source: { } now }] && (now.Size == new Size(60, 50)), "the new image was read");
        });

    [Fact]
    public void AnUntitledText_HasNoImages_UntilItIsSaved()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            WritePng(harness.Folder.PathOf("a.png"), 40, 30);
            harness.Workspace.NewDocument();
            harness.Workspace.ActiveTab!.Document!.Document.Text = "![a](a.png)";
            MainWindow window = new() { DataContext = harness.Window };
            window.Show();
            harness.SidePanel.IsMarkdownShown = true;
            await UiWait.UntilAsync(() => harness.SidePanel.Markdown.Blocks.Count == 1);
            await UiWait.SettleAsync();
            Assert.Empty(Images());

            harness.Prompts.SavePaths.Enqueue(harness.Folder.PathOf("saved.md"));
            await harness.Workspace.SaveAsync(harness.Workspace.ActiveDocument);
            harness.Clock.Advance(TimeSpan.FromMilliseconds(MarkdownPreviewViewModel.RefreshMilliseconds));
            await UiWait.UntilAsync(() => Images().Length == 1, "the image was found beside the file");
            window.Close();

            Image[] Images() => [.. window.GetVisualDescendants().OfType<Image>().Where(image => image.Classes.Contains("mdImage"))];
        });

    private static void WritePng(string path, int width, int height)
    {
        using SKBitmap bitmap = new(width, height);
        bitmap.Erase(SKColors.SeaGreen);
        using SKData data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, data.ToArray());
    }

    // The middle of some words on screen.
    private static Point PointOf(MarkdownPreviewHost host, string words)
    {
        MarkdownTextBlock text = host.All<MarkdownTextBlock>().First(block => MarkdownPreviewHost.TextOf(block).Contains(words, StringComparison.Ordinal));
        Rect area = text.TextLayout.HitTestTextRange(MarkdownPreviewHost.TextOf(text).IndexOf(words, StringComparison.Ordinal), words.Length).First();

        return text.TranslatePoint(area.Center, host.Window)!.Value;
    }

    private static Task ClickAsync(MarkdownPreviewHost host, string words) => ClickAtAsync(host, PointOf(host, words));

    private static async Task ClickAtAsync(MarkdownPreviewHost host, Point point)
    {
        host.Window.MouseDown(point, MouseButton.Left);
        host.Window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        await UiWait.UntilAsync(() => !host.Preview.FollowLinkCommand.IsRunning, "the link was followed");
        await UiWait.SettleAsync();
    }
}
