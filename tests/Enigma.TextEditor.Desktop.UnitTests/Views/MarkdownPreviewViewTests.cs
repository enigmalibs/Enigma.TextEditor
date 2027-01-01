using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// What the Markdown preview puts on screen for each construct, and what it leaves alone when the text changes.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MarkdownPreviewViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void Headings_GoDownInSize_AndSayTheirLevel()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("# 1\n## 2\n### 3\n#### 4\n##### 5\n###### 6\n\nSetext\n===");

            IReadOnlyList<SelectableTextBlock> headings = host.All<SelectableTextBlock>("mdHeading");

            Assert.Equal(["1", "2", "3", "4", "5", "6", "Setext"], headings.Select(MarkdownPreviewHost.TextOf));
            Assert.Equal([1, 2, 3, 4, 5, 6, 1], headings.Select(AutomationProperties.GetHeadingLevel));
            Assert.All(headings.Take(6).Zip(headings.Skip(1)), pair => Assert.True(pair.First.FontSize >= pair.Second.FontSize || pair.Second == headings[6]));
            Assert.True(headings[0].FontSize > host.Preferences.FontSize);
            Assert.All(headings, heading => Assert.Equal(FontWeight.SemiBold, heading.FontWeight));
        });

    [Fact]
    public void RunningText_IsStyled_AndJoinedWhereItLooksTheSame()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                "plain\nnext **bold** *it* ***both*** ~~gone~~ `code` [link](https://example.org) https://example.org &amp; x  \ny<br>z <kbd>K</kbd> <!-- no -->");

            SelectableTextBlock text = Assert.Single(host.All<SelectableTextBlock>());
            Run[] runs = [.. text.Inlines!.OfType<Run>()];

            Assert.Equal("plain next bold it both gone code link https://example.org & x\ny\nz <kbd>K</kbd> ", MarkdownPreviewHost.TextOf(text));
            Assert.Equal("plain next ", runs[0].Text);
            Assert.Equal(FontWeight.SemiBold, Find("bold").FontWeight);
            Assert.Equal(FontStyle.Italic, Find("it").FontStyle);
            Assert.Equal((FontWeight.SemiBold, FontStyle.Italic), (Find("both").FontWeight, Find("both").FontStyle));
            Assert.Equal(TextDecorations.Strikethrough, Find("gone").TextDecorations);
            Assert.Equal(host.Preferences.FontFamily, Find("code").FontFamily);
            Assert.NotNull(Find("code").Background);
            Assert.True(host.View.TryFindResource("EditorLinkBrush", host.View.ActualThemeVariant, out object? link));
            Assert.Equal(link, Find("link").Foreground);
            Assert.Equal(link, Find("https://example.org").Foreground);
            Assert.Contains("mdHtml", Find("<kbd>").Classes);

            Run Find(string part) => Assert.Single(runs, run => run.Text == part);
        });

    [Fact]
    public void Lists_KeepTheirMarkers_TheirNesting_AndTheirBoxes()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                "- plain\n  - inner\n    - innermost\n- [ ] to do\n- [x] done\n  1. [X] nested\n\ntext\n\n9. nine\n1. ten\n\n> - [ ] quoted");

            Assert.Equal(["•", "◦", "▪", "9.", "10."], host.All<TextBlock>("mdMarker").Select(marker => marker.Text));
            Assert.Equal([false, true, true, false], host.All<CheckBox>("mdTask").Select(box => box.IsChecked!.Value));
            Assert.Equal(["plain", "inner", "innermost", "to do", "done", "nested", "text", "nine", "ten", "quoted"], host.Texts());

            // What is inside stands to the right of what it is inside of.
            double[] lefts = [.. host.All<SelectableTextBlock>().Take(3).Select(text => text.TranslatePoint(default, host.View)!.Value.X)];
            Assert.True((lefts[0] < lefts[1]) && (lefts[1] < lefts[2]));
        });

    [Fact]
    public void Boxes_WriteTheirMark_AndNothingElse()
        => fixture.RunAsync(async () =>
        {
            const string Text = "# Head\r\n\r\n- [ ] one\r\n- [x] two\r\n  - [ ] nested\r\n\r\n> 1. [X] quoted\r\n\r\nend";
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(Text);
            string expected = Text;

            foreach ((int box, string before, string after) in ((int, string, string)[])
                [(0, "[ ] one", "[x] one"), (1, "[x] two", "[ ] two"), (2, "[ ] nested", "[x] nested"), (3, "[X] quoted", "[ ] quoted")])
            {
                Click(host, host.All<CheckBox>("mdTask")[box]);
                expected = expected.Replace(before, after, StringComparison.Ordinal);
                Assert.Equal(expected, host.Document.Document.Text);
                Assert.True(host.Document.IsDirty);
                await host.FollowAsync();
                Assert.Equal([.. expected.Split('[').Skip(1).Select(rest => rest[0] != ' ')], host.All<CheckBox>("mdTask").Select(task => task.IsChecked!.Value));
            }

            // Each was one step.
            for (int step = 0; step < 4; step++)
            {
                host.Document.Document.UndoStack.Undo();
            }

            Assert.Equal(Text, host.Document.Document.Text);
            Assert.False(host.Document.IsDirty);
            await host.FollowAsync();
            Assert.Equal([false, true, false, true], host.All<CheckBox>("mdTask").Select(task => task.IsChecked!.Value));
        });

    [Fact]
    public void ABox_TheTextHasMovedSince_StillWritesItsOwnLine()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("- [ ] one\n- [ ] two");
            CheckBox two = host.All<CheckBox>("mdTask")[1];

            // Typed above it, and right before it, and not followed yet.
            host.Document.Document.Insert(0, "- [ ] zero\n");
            host.Document.Document.Insert(host.Document.Document.Text.IndexOf("[ ] two", StringComparison.Ordinal), " ");
            Click(host, two);

            Assert.Equal("- [ ] zero\n- [ ] one\n-  [x] two", host.Document.Document.Text);
        });

    [Fact]
    public void ABox_WhoseMarkerIsGone_GoesBack_AndWritesNothing()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("- [ ] one\n- [ ] two");
            CheckBox two = host.All<CheckBox>("mdTask")[1];
            host.Document.Document.Text = "gone";

            Click(host, two);

            Assert.Equal("gone", host.Document.Document.Text);
            Assert.False(two.IsChecked);
        });

    [Fact]
    public void Boxes_AreReachedWithTab_AndToggledWithSpace_AndKeepTheKeyboard()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("- [ ] one\n- [ ] two\n\n" + string.Join("\n\n", Enumerable.Range(0, 40)) + "\n\n- [ ] far");
            host.View.FocusContent();
            Press(PhysicalKey.Tab);
            Assert.Same(host.All<CheckBox>("mdTask")[0], Focused());

            Press(PhysicalKey.Space);
            Assert.StartsWith("- [x] one\n- [ ] two", host.Document.Document.Text, StringComparison.Ordinal);
            await host.FollowAsync();
            Assert.Same(host.All<CheckBox>("mdTask")[0], Focused());

            // And untick it, from the same place.
            Press(PhysicalKey.Space);
            Assert.StartsWith("- [ ] one\n- [ ] two", host.Document.Document.Text, StringComparison.Ordinal);
            await host.FollowAsync();

            Press(PhysicalKey.Tab);
            Assert.Same(host.All<CheckBox>("mdTask")[1], Focused());
            Assert.Equal("one", AutomationProperties.GetName(host.All<CheckBox>("mdTask")[0]));

            object? Focused() => host.Window.FocusManager!.GetFocusedElement();

            void Press(PhysicalKey key)
            {
                host.Window.KeyPressQwerty(key, RawInputModifiers.None);
                host.Window.KeyReleaseQwerty(key, RawInputModifiers.None);
                Dispatcher.UIThread.RunJobs();
            }
        });

    [Fact]
    public void Blocks_OfEveryOtherKind_AreShown()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(
                "---\ntitle: x\n---\n\n> quote\n\n```cs\nvar x;\n  y\n```\n\n    indented\n\n---\n\n<p>html</p>\n\n[a]: https://example.org\n");

            Assert.Equal(["title: x", "quote", "var x;\n  y", "indented", "<p>html</p>"], host.Texts().Select(text => text.ReplaceLineEndings("\n")));
            Assert.Single(host.All<Border>("mdFrontMatter"));
            Assert.Single(host.All<Border>("mdQuote"));
            Assert.Equal(2, host.All<Border>("mdCodeBlock").Count);
            Assert.Single(host.All<Border>("mdRule"));
            Assert.All(host.All<SelectableTextBlock>("mdCode"), code => Assert.Equal(host.Preferences.FontFamily, code.FontFamily));
        });

    [Fact]
    public void ATable_HasItsHeader_ItsAlignment_AndEveryCell()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("| a | b | c |\n|---|:-:|--:|\n| 1 | **2** | 3 |\n| 4 | 5 |");

            Assert.Equal(3, host.All<Border>("mdHeader").Count);
            Assert.Equal(["a", "b", "c", "1", "2", "3", "4", "5"], host.Texts().Where(text => text.Length > 0));
            Assert.Equal(
                [TextAlignment.Left, TextAlignment.Center, TextAlignment.Right],
                host.All<SelectableTextBlock>().Take(3).Select(text => text.TextAlignment));
        });

    [Fact]
    public void WhatIsTooLongToLayOut_IsCut_AndSaysSo()
        => fixture.RunAsync(async () =>
        {
            string rows = string.Concat(Enumerable.Repeat("| x |\n", 450));
            using MarkdownPreviewHost table = await MarkdownPreviewHost.ShowAsync($"| a |\n|---|\n{rows}");
            using MarkdownPreviewHost paragraph = await MarkdownPreviewHost.ShowAsync(string.Concat(Enumerable.Repeat("words ", 20_000)));
            using MarkdownPreviewHost marks = await MarkdownPreviewHost.ShowAsync(string.Concat(Enumerable.Repeat("*a* b ", 2_000)));

            Assert.Contains("more rows are not shown", Assert.Single(table.All<TextBlock>("mdNote")).Text, StringComparison.Ordinal);
            Assert.Equal(300, table.All<Border>("mdCell").Count);
            Assert.Contains("too long", Assert.Single(paragraph.All<TextBlock>("mdNote")).Text, StringComparison.Ordinal);

            SelectableTextBlock text = Assert.Single(marks.All<SelectableTextBlock>());
            Assert.InRange(text.Inlines!.Count, 1_000, 1_001);
            Assert.Equal((2_000 * 4) - 1, MarkdownPreviewHost.TextOf(text).Length);
        });

    [Fact]
    public void AnEdit_KeepsTheControlsOfTheOtherBlocks_AndTheScroll()
        => fixture.RunAsync(async () =>
        {
            string source = string.Join("\n\n", Enumerable.Range(0, 200).Select(index => $"Paragraph {index}."));
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(source);
            ScrollViewer scroll = host.View.GetVisualDescendants().OfType<ScrollViewer>().First();
            scroll.Offset = new Vector(0, 1500);
            await UiWait.SettleAsync();

            MarkdownBlockView[] shown = [.. host.All<MarkdownBlockView>().Where(view => view.IsEffectivelyVisible)];
            MarkdownBlockView edited = shown[shown.Length / 2];
            Dictionary<MarkdownBlockView, Control?> before = shown.Where(view => view != edited).ToDictionary(view => view, view => view.Child);
            double offset = scroll.Offset.Y;

            await host.EditAsync(((MarkdownBlockViewModel)edited.DataContext!).Start, 0, "New ");

            Assert.Equal(offset, scroll.Offset.Y);
            Assert.All(before, pair => Assert.Same(pair.Value, pair.Key.Child));
            Assert.Contains(host.Texts(), text => text.StartsWith("New Paragraph", StringComparison.Ordinal));
        });

    [Fact]
    public void ALongDocument_BuildsOnlyWhatIsOnScreen()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync(string.Concat(Enumerable.Repeat("- [ ] task\n", 5_000)));

            Assert.Equal(5_000, host.Preview.Blocks.Count);
            Assert.InRange(host.All<MarkdownBlockView>().Count, 10, 200);
        });

    [Fact]
    public void TheFontSize_AndTheCodeFont_AreTheEditors_AndFollowThem()
        => fixture.RunAsync(async () =>
        {
            using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("# Head\n\ntext `code`");
            double heading = host.All<SelectableTextBlock>()[0].FontSize;

            host.Preferences.FontSize *= 2;
            host.Preferences.FontFamily = new FontFamily("Inter");
            await UiWait.SettleAsync();

            Assert.Equal(heading * 2, host.All<SelectableTextBlock>()[0].FontSize, 1.0);
            Assert.Equal(host.Preferences.FontSize, host.All<SelectableTextBlock>()[1].FontSize);
            Assert.Equal("Inter", host.All<SelectableTextBlock>()[1].Inlines!.OfType<Run>().Last().FontFamily.Name);
        });

    [Fact]
    public void AChangeOfTheme_ReachesWhatIsOnScreen()
        => fixture.RunAsync(async () =>
        {
            ThemeVariant? before = Application.Current!.RequestedThemeVariant;

            try
            {
                Application.Current.RequestedThemeVariant = ThemeVariant.Dark;
                using MarkdownPreviewHost host = await MarkdownPreviewHost.ShowAsync("text `code` [a](https://example.org)");
                SelectableTextBlock text = host.All<SelectableTextBlock>()[0];
                Color[] dark = Colors(text);

                Application.Current.RequestedThemeVariant = ThemeVariant.Light;
                await UiWait.SettleAsync();

                Assert.Same(text, host.All<SelectableTextBlock>()[0]);
                Assert.All(dark.Zip(Colors(text)), pair => Assert.NotEqual(pair.First, pair.Second));
            }
            finally
            {
                Application.Current.RequestedThemeVariant = before;
                Dispatcher.UIThread.RunJobs();
            }

            static Color[] Colors(SelectableTextBlock text)
            {
                Run[] runs = [.. text.Inlines!.OfType<Run>()];

                return
                [
                    ((ISolidColorBrush)text.Foreground!).Color,
                    ((ISolidColorBrush)runs[1].Background!).Color,
                    ((ISolidColorBrush)runs[3].Foreground!).Color,
                ];
            }
        });

    private static void Click(MarkdownPreviewHost host, Control control)
    {
        Point centre = control.TranslatePoint(new Point(8, control.Bounds.Height / 2), host.Window)!.Value;
        host.Window.MouseDown(centre, MouseButton.Left);
        host.Window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
