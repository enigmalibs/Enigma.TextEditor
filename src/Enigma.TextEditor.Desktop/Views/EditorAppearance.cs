using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.TextMate;
using Enigma.TextEditor.Desktop.Services;
using TextMateSharp.Grammars;
using TextMateSharp.Model;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;
using TextMateRegistry = TextMateSharp.Registry.Registry;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Paints an editor: its chrome — text, line numbers, caret, selection, current line and links — from
/// the Enigma palette, and its text from the TextMate grammar of the buffer's language.
/// </summary>
/// <remarks>
/// <para>
/// Assigned rather than bound: AvaloniaEdit's brushes are plain properties, so nothing moves them when
/// the variant changes, and <see cref="Apply"/> has to be called again. The token colours follow the
/// variant too, from Visual Studio Code's Dark+ and Light+ themes.
/// </para>
/// <para>
/// Ported from Enigma.MarkdownEditor's <c>EditorAppearance</c>, which coloured every buffer as
/// markdown. Here the grammar is the buffer's language, set again on every tab switch; Plain Text has
/// no grammar and is not coloured.
/// </para>
/// <para>
/// The TextMate pieces are wired here rather than by AvaloniaEdit.TextMate's <c>InstallTextMate</c>
/// (BUG-5FB9): one registry and theme for the editor, and for each document and grammar a line model,
/// a tokenizer model (<see cref="TMModel"/>) and the library's colouring transformer, built together
/// and thrown away together. A tab switch and a language change go through the same rebuild, which
/// runs once the editor holds its new document, so a grammar is never set on the document going away.
/// </para>
/// <para>
/// A grammar is compiled once, off the UI thread, before any model is given it. TextMateSharp's
/// tokenizer, finding its grammar being compiled by another model's tokenizer, waits for a signal that
/// only the next edit sends: a document opened while its language's grammar was being compiled for
/// another one stayed plain until it was typed in (BUG-5FB9). The document is shown plain while its
/// grammar compiles, as it is while its lines are tokenized.
/// </para>
/// </remarks>
public sealed class EditorAppearance : IDisposable
{
    private const string ForegroundKey = "EnigmaForegroundBrush";
    private const string LineNumbersKey = "EnigmaForegroundTertiaryBrush";
    private const string SelectionKey = "EnigmaSelectionBrush";
    private const string CurrentLineKey = "EnigmaHoverBrush";

    // The app's own, not the palette's: App.axaml defines it per variant.
    private const string LinkKey = "EditorLinkBrush";

    // Fill only: the line the caret is on is a hint, not a box drawn round the text.
    private static readonly Pen NoBorder = new(Brushes.Transparent, 0);

    private readonly AvaloniaTextEditor _editor;
    private readonly RegistryOptions _options;
    private readonly TextMateRegistry _registry;
    private readonly Action<Exception> _failureHandler;

    private ThemeName _themeApplied;
    private string? _scopeApplied;
    private bool _disposed;

    // What the colouring is built for — the document and the grammar's scope — and its pieces: all three, or none
    // (no document, Plain Text, a grammar that does not load).
    private bool _built;
    private TextDocument? _builtDocument;
    private string? _builtScope;
    private TextEditorModel? _lines;
    private TMModel? _tokens;
    private TextMateColoringTransformer? _painter;

    // Each rebuild's number, so a grammar that finishes compiling after the editor has moved on builds nothing.
    private int _generation;

    // Each scope's grammar, compiled — or being compiled — once for the editor's lifetime; null when the scope has
    // none.
    private readonly Dictionary<string, Task<IGrammar?>> _grammars = new(StringComparer.Ordinal);

    /// <summary>
    /// Initializes a new instance of the <see cref="EditorAppearance"/> class and paints the editor.
    /// </summary>
    /// <param name="editor">The editor.</param>
    /// <param name="variant">The variant to paint it in.</param>
    /// <param name="failureHandler">
    /// Told when the colouring fails, so it can be reported — not when the editor merely has no document.
    /// </param>
    public EditorAppearance(AvaloniaTextEditor editor, ThemeVariant variant, Action<Exception> failureHandler)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        ArgumentNullException.ThrowIfNull(variant);
        ArgumentNullException.ThrowIfNull(failureHandler);

        // The variant is handed to the registry rather than corrected afterwards: starting on the
        // wrong theme would paint the editor dark for a frame in a light window.
        _themeApplied = ThemeNameFor(variant);
        _options = new RegistryOptions(_themeApplied);
        _registry = new TextMateRegistry(_options);
        _registry.SetTheme(_options.GetDefaultTheme());
        _failureHandler = failure =>
        {
            if (!IsDocumentless(failure))
            {
                failureHandler(failure);
            }
        };

        _editor.DocumentChanged += OnDocumentChanged;
        ApplyChrome(variant);
    }

    /// <summary>
    /// Gets the scope of the grammar the editor is coloured with, or <see langword="null"/> for none.
    /// </summary>
    public string? ScopeName => _scopeApplied;

    /// <summary>
    /// The TextMate theme for a variant.
    /// </summary>
    /// <param name="variant">The variant, resolved to light or dark.</param>
    /// <returns>Dark+ for dark, Light+ otherwise.</returns>
    public static ThemeName ThemeNameFor(ThemeVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);

        return ThemeVariant.Dark.Equals(variant) ? ThemeName.DarkPlus : ThemeName.LightPlus;
    }

    /// <summary>
    /// Colours the editor's text as a language.
    /// </summary>
    /// <param name="language">The language; Plain Text takes the colouring away.</param>
    public void SetLanguage(LanguageInfo language)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(language);

        if (string.Equals(_scopeApplied, language.ScopeName, StringComparison.Ordinal))
        {
            return;
        }

        _scopeApplied = language.ScopeName;
        Rebuild();
    }

    /// <summary>
    /// Repaints the editor for a variant.
    /// </summary>
    /// <param name="variant">The variant, resolved to light or dark.</param>
    public void Apply(ThemeVariant variant)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(variant);

        ThemeName name = ThemeNameFor(variant);

        // Loading a theme parses it, and the variant can be re-announced without having changed.
        if (_themeApplied != name)
        {
            _registry.SetTheme(_options.LoadTheme(name));
            _themeApplied = name;

            if (_painter is not null)
            {
                _painter.SetTheme(_registry.GetTheme());
                _tokens?.InvalidateLine(0);
                _lines?.InvalidateViewPortLines();
            }

            _editor.TextArea.TextView.Redraw();
        }

        ApplyChrome(variant);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _editor.DocumentChanged -= OnDocumentChanged;

        // Takes the transformer off the text view and stops the background tokenizer.
        TearDown();
    }

    // Runs after the pane's own handler, which has already set the new document's language through
    // SetLanguage — and so rebuilt for it — when the language changes with the document; here the
    // document changes alone, or nothing is left to do.
    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        if (!_disposed)
        {
            Rebuild();
        }
    }

    /// <summary>
    /// Builds the colouring for the editor's document and the language's grammar, unless it is built for
    /// them already, after throwing the previous one away.
    /// </summary>
    private void Rebuild()
    {
        TextDocument? document = _editor.Document;
        string? scope = string.IsNullOrEmpty(_scopeApplied) ? null : _scopeApplied;

        if (_built && ReferenceEquals(document, _builtDocument) && string.Equals(scope, _builtScope, StringComparison.Ordinal))
        {
            return;
        }

        TearDown();
        _built = true;
        _builtDocument = document;
        _builtScope = scope;
        int generation = ++_generation;

        if ((document is not null) && (scope is not null))
        {
            Task<IGrammar?> grammar;

            try
            {
                grammar = GrammarFor(scope);
            }
            catch (Exception failure)
            {
                _failureHandler(failure);
                grammar = Task.FromResult<IGrammar?>(null);
            }

            if (grammar.IsCompletedSuccessfully)
            {
                Build(document, grammar.Result);
            }
            else
            {
                _ = BuildOnceCompiledAsync(grammar, document, scope, generation);
            }
        }

        _editor.TextArea.TextView.Redraw();
    }

    // Loads a scope's grammar and compiles it on the thread pool, once: tokenizing an empty line compiles it, so no
    // model's tokenizer ever finds it being compiled.
    private Task<IGrammar?> GrammarFor(string scope)
    {
        if (!_grammars.TryGetValue(scope, out Task<IGrammar?>? compiled))
        {
            IGrammar? grammar = _registry.LoadGrammar(scope);
            compiled = grammar is null
                ? Task.FromResult<IGrammar?>(null)
                : Task.Run<IGrammar?>(() =>
                {
                    grammar.TokenizeLine(string.Empty);

                    return grammar;
                });
            _grammars[scope] = compiled;
        }

        return compiled;
    }

    // Back on the UI thread once the grammar is compiled: builds, unless the editor has since moved on to another
    // document or language, or been disposed.
    private async Task BuildOnceCompiledAsync(Task<IGrammar?> compiling, TextDocument document, string scope, int generation)
    {
        IGrammar? grammar;

        try
        {
            grammar = await compiling;
        }
        catch (Exception failure)
        {
            // Tried again by the next document in the language.
            _grammars.Remove(scope);

            if (!_disposed && (generation == _generation))
            {
                _failureHandler(failure);
            }

            return;
        }

        if (_disposed || (generation != _generation))
        {
            return;
        }

        Build(document, grammar);
        _editor.TextArea.TextView.Redraw();
    }

    private void Build(TextDocument document, IGrammar? grammar)
    {
        if (grammar is null)
        {
            return;
        }

        try
        {
            Wire(document, grammar);
        }
        catch (Exception failure)
        {
            TearDown();
            _failureHandler(failure);
        }
    }

    private void Wire(TextDocument document, IGrammar grammar)
    {
        TextView view = _editor.TextArea.TextView;

        // Each piece is kept as soon as it exists, so a failure further on still has it torn down.
        _lines = new TextEditorModel(view, document, _failureHandler);
        _tokens = new TMModel(_lines);
        _painter = new TextMateColoringTransformer(view, _failureHandler);
        _painter.SetTheme(_registry.GetTheme());
        _painter.SetModel(document, _tokens);
        _tokens.AddModelTokensChangedListener(_painter);
        view.LineTransformers.Add(_painter);

        // Last: giving the model its grammar starts the background tokenizer, whose first lines must find
        // the painter listening.
        _painter.SetGrammar(grammar);
    }

    private void TearDown()
    {
        TextEditorModel? lines = _lines;
        TMModel? tokens = _tokens;
        TextMateColoringTransformer? painter = _painter;
        _lines = null;
        _tokens = null;
        _painter = null;
        _built = false;
        _builtDocument = null;
        _builtScope = null;

        if (tokens is not null)
        {
            if (painter is not null)
            {
                tokens.RemoveModelTokensChangedListener(painter);
            }

            tokens.Dispose();
        }

        lines?.Dispose();

        if (painter is not null)
        {
            _editor.TextArea.TextView.LineTransformers.Remove(painter);
            painter.Dispose();
        }
    }

    // The line model refuses a missing document, and an editor whose pane has no tab has none. Nothing
    // is lost — the next document gets a model of its own — so it is not reported. Checked on the UI
    // thread only: the background tokenizer reports from its own thread, and the editor must not be
    // touched from there.
    private bool IsDocumentless(Exception failure)
        => (failure is ArgumentNullException { ParamName: "document" })
           && Dispatcher.UIThread.CheckAccess()
           && (_editor.Document is null);

    private void ApplyChrome(ThemeVariant variant)
    {
        Use(ForegroundKey, variant, brush => _editor.Foreground = brush);
        Use(LineNumbersKey, variant, brush => _editor.LineNumbersForeground = brush);
        Use(ForegroundKey, variant, brush => _editor.TextArea.CaretBrush = brush);
        Use(SelectionKey, variant, brush => _editor.TextArea.SelectionBrush = brush);
        Use(LinkKey, variant, brush => _editor.TextArea.TextView.LinkTextForegroundBrush = brush);

        Use(
            CurrentLineKey,
            variant,
            brush =>
            {
                _editor.TextArea.TextView.CurrentLineBackground = brush;
                _editor.TextArea.TextView.CurrentLineBorder = NoBorder;
            });
    }

    private void Use(string key, ThemeVariant variant, Action<IBrush> apply)
    {
        // A key that does not resolve leaves the property as it was rather than blanking it: the palette
        // comes from a package, and a brush renamed there should cost one wrong colour rather than an
        // invisible caret.
        if (_editor.TryFindResource(key, variant, out object? value) && (value is IBrush brush))
        {
            apply(brush);
        }
    }
}
