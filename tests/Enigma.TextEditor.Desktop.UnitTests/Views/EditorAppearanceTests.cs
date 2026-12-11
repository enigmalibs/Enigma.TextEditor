using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.Views;
using Xunit;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;

namespace Enigma.TextEditor.Desktop.UnitTests.Views;

/// <summary>
/// The editor's colouring: an editor without a document — a pane with no tab — is not a failure, and
/// links are painted in a colour of the variant's own that reads on its background.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class EditorAppearanceTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TakingTheDocumentAway_AndGivingANewOne_ReportsNothing()
        => fixture.Run(() =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument("class A {}") };
            Window window = Show(editor);
            List<Exception> reported = [];
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, reported.Add);

            editor.Document = null;
            Dispatcher.UIThread.RunJobs();
            editor.Document = new TextDocument("class B {}");
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(reported);
            window.Close();
        });

    [Fact]
    public void AnEditorWithNoDocument_ReportsNothing()
        => fixture.Run(() =>
        {
            // A new editor comes with an empty document of its own.
            AvaloniaTextEditor editor = new() { Document = null };
            Window window = Show(editor);
            List<Exception> reported = [];

            using EditorAppearance appearance = new(editor, ThemeVariant.Light, reported.Add);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(reported);
            window.Close();
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Links_ArePaintedInTheVariantsLinkColour_ReadableOnTheBackground(bool dark)
        => fixture.Run(() =>
        {
            ThemeVariant variant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            AvaloniaTextEditor editor = new() { Document = new TextDocument("see https://example.com") };
            Window window = Show(editor);

            using EditorAppearance appearance = new(editor, variant, _ => { });

            ISolidColorBrush link = Assert.IsAssignableFrom<ISolidColorBrush>(editor.TextArea.TextView.LinkTextForegroundBrush);
            Assert.Same(Resource(editor, "EditorLinkBrush", variant), link);
            Assert.NotEqual(Colors.Blue, link.Color);

            // WCAG AA for body text: AvaloniaEdit's own blue is 1.9:1 on the dark background.
            Color background = Assert.IsType<Color>(Resource(editor, "EnigmaBackgroundColor", variant));
            Assert.True(Contrast(link.Color, background) >= 4.5, $"{link.Color} on {background}: {Contrast(link.Color, background):0.00}:1");
            window.Close();
        });

    [Fact]
    public void ASwitchOfVariant_RepaintsTheLinks()
        => fixture.Run(() =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument("see https://example.com") };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Light, _ => { });

            appearance.Apply(ThemeVariant.Dark);

            Assert.Same(Resource(editor, "EditorLinkBrush", ThemeVariant.Dark), editor.TextArea.TextView.LinkTextForegroundBrush);
            Assert.NotSame(Resource(editor, "EditorLinkBrush", ThemeVariant.Light), editor.TextArea.TextView.LinkTextForegroundBrush);
            window.Close();
        });

    [Fact]
    public void ACSharpDocument_IsColoured_OnceTheTokenizerHasRun()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });

            appearance.SetLanguage(Language("csharp"));

            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");
            Assert.Equal("source.cs", appearance.ScopeName);
            window.Close();
        });

    [Fact]
    public void PlainText_TakesTheColoursAway_AndTheLanguageBack_BringsThem()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");

            appearance.SetLanguage(LanguageInfo.PlainText);
            await UiWait.UntilAsync(() => !IsColoured(editor, line: 1), "Plain Text took the colours away");
            Assert.Empty(editor.TextArea.TextView.LineTransformers.OfType<TextMateColoringTransformer>());

            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "C# coloured them again");
            Assert.Single(editor.TextArea.TextView.LineTransformers.OfType<TextMateColoringTransformer>());
            window.Close();
        });

    [Fact]
    public void ADocumentSwappedIn_WithItsLanguage_IsColoured()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Light, _ => { });
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");

            // As a tab switch does it: the pane sets the new document's language as the document changes.
            editor.DocumentChanged += (_, _) => appearance.SetLanguage(Language("markdown"));
            editor.Document = new TextDocument("# Title\n\nSome **bold** text.\n");

            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the markdown heading was coloured");
            Assert.Equal("text.html.markdown", appearance.ScopeName);
            Assert.Single(editor.TextArea.TextView.LineTransformers.OfType<TextMateColoringTransformer>());
            window.Close();
        });

    [Fact]
    public void ADocumentSwappedIn_InTheSameLanguage_WhileItsGrammarIsStillNew_IsColouredToo()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument("namespace N;\n") };
            Window window = Show(editor);
            List<Exception> reported = [];
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, reported.Add);

            // At once, before the grammar has been compiled: a tokenizer that found it being compiled by the first
            // document's waited for an edit to wake it, and the second document stayed plain.
            appearance.SetLanguage(Language("csharp"));
            editor.Document = new TextDocument(CSharp);

            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the swapped-in C# document was coloured");
            Assert.Empty(reported);
            window.Close();
        });

    [Fact]
    public void TwoDocumentsOpenedInTurn_InALanguageNotYetCompiled_AreBothColoured()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument("# One\n") };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            TextDocument first = editor.Document;
            TextDocument second = new("# Two\n\nSome *text*.\n");

            appearance.SetLanguage(Language("markdown"));
            editor.Document = second;
            editor.Document = first;
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the first markdown document was coloured");

            editor.Document = second;
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the second markdown document was coloured");
            window.Close();
        });

    [Fact]
    public void ASwitchOfVariant_KeepsTheTextColoured()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");
            IBrush? dark = KeywordBrush(editor);

            appearance.Apply(ThemeVariant.Light);

            await UiWait.UntilAsync(
                () => IsColoured(editor, line: 1) && !Equals(Colour(KeywordBrush(editor)), Colour(dark)),
                "the keyword took Light+'s colour");
            window.Close();
        });

    [Fact]
    public void Disposing_TakesTheColouringOffTheEditor()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");

            appearance.Dispose();
            editor.Document = new TextDocument(CSharp);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(editor.TextArea.TextView.LineTransformers.OfType<TextMateColoringTransformer>());
            Assert.False(IsColoured(editor, line: 1));
            window.Close();
        });

    [Fact]
    public void AFarScroll_InALongDocument_ColoursEveryLineOnScreen()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(LongCSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => AllOnScreenColoured(editor), "the top of the file was coloured");

            editor.ScrollToLine(3500);

            await UiWait.UntilAsync(() => FirstOnScreen(editor) > 3000 && AllOnScreenColoured(editor), "every line on screen far down was coloured");
            window.Close();
        });

    [Fact]
    public void ScrollingUpAndDown_KeepsEveryLineOnScreenColoured()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(LongCSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Light, _ => { });
            appearance.SetLanguage(Language("csharp"));

            foreach (int line in new[] { 2000, 40, 3900, 1200, 1, 2600 })
            {
                editor.ScrollToLine(line);
                await UiWait.UntilAsync(() => AllOnScreenColoured(editor), $"every line on screen around line {line} was coloured");
            }

            window.Close();
        });

    [Fact]
    public void ADocumentSwappedIn_AtTheTop_AfterAFarScroll_IsColouredOnScreen()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(LongCSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            editor.ScrollToLine(3000);
            await UiWait.UntilAsync(() => FirstOnScreen(editor) > 2500 && AllOnScreenColoured(editor), "the C# far down was coloured");

            editor.DocumentChanged += (_, _) => appearance.SetLanguage(Language("markdown"));
            editor.Document = new TextDocument(string.Concat(Enumerable.Range(1, 200).Select(i => $"# Heading {i}\n")));
            editor.ScrollToLine(1);

            await UiWait.UntilAsync(() => FirstOnScreen(editor) == 1 && AllOnScreenColoured(editor), "every markdown heading on screen was coloured");
            window.Close();
        });

    [Fact]
    public void OnceColoured_NothingKeepsRedrawing()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(LongCSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(Language("csharp"));
            editor.ScrollToLine(1800);
            await UiWait.UntilAsync(() => AllOnScreenColoured(editor), "every line on screen was coloured");
            int rebuilt = 0;
            editor.TextArea.TextView.VisualLinesChanged += (_, _) => rebuilt++;

            // The tokenizer goes on below the screen for a while, and may repaint a line on screen once more; a
            // redraw that called for another would never leave the view quiet.
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            bool quiet = false;

            while (!quiet && (clock.Elapsed < UiWait.Deadline))
            {
                int before = rebuilt;
                await Task.Delay(250);
                await UiWait.SettleAsync();
                quiet = rebuilt == before;
            }

            Assert.True(quiet, $"The view was still being redrawn after {clock.Elapsed.TotalSeconds:0.0} s ({rebuilt} rebuilds).");
            Assert.True(AllOnScreenColoured(editor));
            window.Close();
        });

    [Fact]
    public void PlainText_ScrolledFar_IsNeitherColouredNorRedrawn()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(LongCSharp) };
            Window window = Show(editor);
            using EditorAppearance appearance = new(editor, ThemeVariant.Dark, _ => { });
            appearance.SetLanguage(LanguageInfo.PlainText);
            editor.ScrollToLine(2500);
            await UiWait.SettleAsync();

            int rebuilt = 0;
            editor.TextArea.TextView.VisualLinesChanged += (_, _) => rebuilt++;
            await Task.Delay(300);
            await UiWait.SettleAsync();

            Assert.Equal(0, rebuilt);
            Assert.False(IsColoured(editor, line: FirstOnScreen(editor)));
            window.Close();
        });

    [Fact]
    public void TokensFromAModelNoLongerShown_AndAfterDispose_AreIgnored()
        => fixture.RunAsync(async () =>
        {
            AvaloniaTextEditor editor = new() { Document = new TextDocument(CSharp) };
            Window window = Show(editor);
            List<Exception> reported = [];
            EditorAppearance appearance = new(editor, ThemeVariant.Dark, reported.Add);
            appearance.SetLanguage(Language("csharp"));
            await UiWait.UntilAsync(() => IsColoured(editor, line: 1), "the C# keywords were coloured");
            await UiWait.SettleAsync();
            int rebuilt = 0;
            editor.TextArea.TextView.VisualLinesChanged += (_, _) => rebuilt++;

            // Not IDisposable, though it has a Dispose.
            TextMateSharp.Model.TMModel stranger = new(new StrangerLines());

            try
            {
                appearance.ModelTokensChanged(new TextMateSharp.Model.ModelTokensChangedEvent(new TextMateSharp.Model.Range(1, 3), stranger));
                await UiWait.SettleAsync();
                Assert.Equal(0, rebuilt);

                // Taking the colouring off redraws once; nothing after that.
                appearance.Dispose();
                await UiWait.SettleAsync();
                rebuilt = 0;
                appearance.ModelTokensChanged(new TextMateSharp.Model.ModelTokensChangedEvent(new TextMateSharp.Model.Range(1, 3), stranger));
                await UiWait.SettleAsync();
            }
            finally
            {
                stranger.Dispose();
            }

            Assert.Equal(0, rebuilt);
            Assert.Empty(reported);
            window.Close();
        });

    private static readonly string LongCSharp = string.Concat(Enumerable.Range(0, 4000).Select(i => $"public int Field{i} = {i};\n"));

    private const string CSharp = "public sealed class A\n{\n    private int _b;\n}\n";

    private static readonly LanguageCatalog Catalog = new();

    private static LanguageInfo Language(string id)
        => Catalog.Find(id) ?? throw new Xunit.Sdk.XunitException($"No language {id}.");

    /// <summary>
    /// Whether a line on screen is painted in more than the editor's one foreground: what a grammar's colours do,
    /// and what a line drawn before its tokens existed does not.
    /// </summary>
    internal static bool IsColoured(AvaloniaTextEditor editor, int line)
    {
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();

        if (view.GetVisualLine(line) is not { } visual)
        {
            return false;
        }

        Color? plain = Colour(editor.Foreground);

        return visual.Elements.Any(element => Colour(element.TextRunProperties.ForegroundBrush) is { } colour && (colour != plain));
    }

    // Every line on screen that has text is coloured: the long samples have something to colour on each line.
    private static bool AllOnScreenColoured(AvaloniaTextEditor editor)
    {
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();

        return view.VisualLines.Count > 0
            && view.VisualLines
                .Where(line => line.FirstDocumentLine.Length > 0)
                .All(line => IsColoured(editor, line.FirstDocumentLine.LineNumber));
    }

    private static int FirstOnScreen(AvaloniaTextEditor editor)
    {
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();

        return view.VisualLines.Count > 0 ? view.VisualLines[0].FirstDocumentLine.LineNumber : 0;
    }

    // A model the appearance never built: the lines of a document that is not the editor's.
    private sealed class StrangerLines : TextMateSharp.Model.AbstractLineList
    {
        public StrangerLines() => AddLine(0);

        public override void UpdateLine(int lineIndex)
        {
        }

        public override int GetNumberOfLines() => 1;

        public override TextMateSharp.Grammars.LineText GetLineTextIncludingTerminators(int lineIndex) => new("x");

        public override int GetLineLength(int lineIndex) => 1;

        public override void Dispose()
        {
        }
    }

    // The first element's brush on line 1, which the C# sample starts with a keyword.
    private static IBrush? KeywordBrush(AvaloniaTextEditor editor)
    {
        TextView view = editor.TextArea.TextView;
        view.EnsureVisualLines();

        return view.GetVisualLine(1)?.Elements.FirstOrDefault()?.TextRunProperties.ForegroundBrush;
    }

    private static Color? Colour(IBrush? brush) => (brush as ISolidColorBrush)?.Color;

    // In a shown window, so the palette's brushes resolve as they do in the application.
    private static Window Show(AvaloniaTextEditor editor)
    {
        Window window = new() { Content = editor, Width = 400, Height = 300 };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    private static object? Resource(AvaloniaTextEditor editor, string key, ThemeVariant variant)
        => editor.TryFindResource(key, variant, out object? value) ? value : null;

    // The WCAG 2 contrast ratio, from each colour's relative luminance.
    private static double Contrast(Color first, Color second)
    {
        double a = Luminance(first);
        double b = Luminance(second);

        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(Color colour)
        => (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));

    private static double Linear(byte channel)
    {
        double value = channel / 255.0;

        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
