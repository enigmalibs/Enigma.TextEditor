using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using AvaloniaEdit.Editing;
using Enigma.TextEditor.Core.Vim;
using Enigma.TextEditor.Desktop.Services;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Wires the vim engine to the editor control: which keystrokes reach it, and what the control looks
/// like while it is in charge.
/// </summary>
/// <remarks>
/// <para>
/// The keys arrive on two events, and which one carries what is the whole design here. Commands come
/// from <see cref="InputElement.TextInputEvent"/> rather than from the key event, because that is the
/// only place the actual character is known: which physical key produces <c>$</c> depends on the
/// keyboard layout, and an engine fed key codes would be a vim that only works on a US keyboard. The
/// key event carries what types nothing — <c>Esc</c>, the arrows, and Enter and Backspace for the
/// command line's sake — and, in the command modes, swallows the keys AvaloniaEdit would otherwise
/// act on itself.
/// </para>
/// <para>
/// "The command modes" is every mode but insert, which is the only test this class ever makes about
/// which one the engine is in. A visual mode types nothing either, so what is true of normal mode
/// here is true of both of them: the text input is swallowed and fed to the engine, and Enter, Tab,
/// Home, End and the page keys are taken away from the editor and offered to it. So are the scroll
/// keys vim spells with Control — <c>Ctrl+D</c> <c>Ctrl+U</c> <c>Ctrl+B</c> <c>Ctrl+E</c> — which the
/// engine takes in the command modes and turns down in insert mode. <c>Ctrl+Y</c> is not one of them:
/// it is the editor's redo in every mode, as the Edit menu says (BUG-C6A9). <c>Ctrl+A</c> is the
/// engine's in the command modes too, where it selects the whole document as <c>ggVG</c> does, and the
/// editor's select all in insert mode (BUG-E8C8).
/// </para>
/// <para>
/// <c>Ctrl+F</c> and <c>Ctrl+H</c> are the editor's in every mode and never reach the engine: they
/// open AvaloniaEdit's find panel, and find and replace (BUG-B026). Vim's <c>Ctrl+F</c>, a page down,
/// is given up for it — <c>Page Down</c> still does that. Once the panel is open the engine is
/// interrupted (<see cref="VimEngine.Interrupt"/>), so that a half-typed command or a visual
/// selection is not still waiting when the keyboard comes back.
/// </para>
/// <para>
/// The panel lives inside the text area, so every key typed into it tunnels through the editor and
/// past these handlers first. Neither of them acts on a key raised from inside the panel: its text
/// boxes type, <c>Enter</c> finds the next match and <c>Esc</c> closes it, in every mode, exactly as
/// with vim off. From the text, <c>Esc</c> closes the open panel only when vim would do nothing with
/// it — in normal mode with nothing half typed; anywhere else it is vim's first.
/// </para>
/// <para>
/// Pointer gestures on the text are AvaloniaEdit's, and the engine is told what they did once they
/// are done (BUG-47C2): a plain click that left nothing selected put the caret down
/// (<see cref="VimEngine.PlaceCaret"/>), which in the command modes brings it back onto the line's
/// last character and ends a visual mode. Any gesture that left text selected hands the selection to
/// the engine as a visual one (<see cref="VimEngine.AdoptSelection"/>), as vim does with the mouse:
/// a double-click's word, a drag, a click with Shift — charwise — and a triple-click's whole lines,
/// or lines picked on the line numbers by a click or a drag — linewise (BUG-B555). In a visual mode
/// the new selection replaces the engine's. A block selection (Alt with a drag) is left to the editor:
/// the engine has no block mode. Insert mode keeps the caret and the selection as the pointer left
/// them. A press inside the selection starts a new one rather than dragging the text away, and the
/// menus' Cut, Copy, Paste and Delete end a visual mode (<see cref="AfterMenuEdit"/>), so neither
/// changes the text under a visual selection behind the engine's back.
/// </para>
/// <para>
/// The engine's options are seeded from the editor's own on every attach — the indentation size and
/// whether Tab writes spaces — so that <c>&gt;&gt;</c> indents exactly as the editor's Tab key does,
/// and the application needs no setting of its own for either. The other way round, a <c>:set</c> that
/// changes either is handed on, so the buffer's indentation takes it and the editor follows.
/// </para>
/// <para>
/// Insert mode touches neither event. That is what "insert mode is ordinary typing" has to mean in a
/// real editor: an input method composes a character over several keystrokes and delivers it as text,
/// and a handler that took those keys apart would break every composed character in the language.
/// The exceptions are <c>Esc</c> and the undo keys — <c>Ctrl+Z</c>, <c>Ctrl+Shift+Z</c> and
/// <c>Ctrl+Y</c> — which the engine takes in place of the editor, because the editor's
/// own undo cannot run inside the undo group an insert session holds open. The Edit menu and the
/// editor's own menu reach the same undo through <see cref="Undo"/> and <see cref="Redo"/>.
/// </para>
/// <para>
/// Both handlers tunnel: Enter, Tab and the arrows already belong to AvaloniaEdit's own input
/// handler, and a bubbling handler would only ever see what it left. Ported from
/// Enigma.MarkdownEditor; ex requests now carry their argument (<see cref="VimExRequest"/>).
/// </para>
/// </remarks>
public sealed class VimEditorBehavior
{
    // The keys AvaloniaEdit acts on itself, in its key handler rather than on text input, and that
    // the engine has no name for. Outside insert mode they have to be taken away from it, or Delete
    // would edit a line nobody is typing in. Enter, Backspace, Home, End, Tab and the two page keys
    // are not here: they are translated and offered to the engine like Esc and the arrows, which
    // moves with all but Tab and swallows that one. Everything else is left alone at this point: a
    // key that types a character has to reach the platform's text input to become one, and that is
    // where the engine picks it up.
    private static readonly HashSet<Key> EditorKeys =
    [
        Key.Delete,
        Key.Insert,
    ];

    private readonly AvaloniaTextEditor _editor;
    private readonly Func<IVimSession?> _session;
    private readonly Action<VimExRequest> _exCommand;
    private readonly Action<VimWindowCommand> _windowCommand;
    private readonly Action<VimOptions> _optionsChanged;
    private readonly VimEngine _engine;

    private readonly VimSharedState _shared;
    private readonly SearchHighlightRenderer _highlight;

    private bool _attached;
    private bool _highlightConnected;

    // The click count of the left-button press on the text the pointer is still holding down, or 0 when
    // none is — what the release is told the gesture was. Whether Shift was held with it, which
    // extends the selection rather than placing the caret. And whether it was on the line numbers,
    // which pick whole lines.
    private int _pressClicks;
    private bool _pressExtends;
    private bool _pressOnLineNumbers;


    /// <summary>
    /// Initializes a new instance of the <see cref="VimEditorBehavior"/> class.
    /// </summary>
    /// <param name="editor">The editor the pane shows every document in.</param>
    /// <param name="session">
    /// Reads the vim session as it is now. A function rather than the instance, because the pane's
    /// DataContext arrives after the control is built and is replaced rather than mutated.
    /// </param>
    /// <param name="exCommand">
    /// Where <c>:w</c>, <c>:q</c> and <c>:wq</c> go. Not the session's business: what it takes to save
    /// or close a document — the dialog about unsaved changes included — belongs to the pane's
    /// ViewModel, and this class knows only that the engine has asked for it.
    /// </param>
    /// <param name="windowCommand">What to do with a window command (<c>Ctrl+W</c> and its key).</param>
    /// <param name="optionsChanged">
    /// Told when a <c>:set</c> has changed the indentation options, with the options as they now are.
    /// </param>
    /// <param name="shared">The registers and search every pane's engine shares.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public VimEditorBehavior(
        AvaloniaTextEditor editor,
        Func<IVimSession?> session,
        Action<VimExRequest> exCommand,
        Action<VimWindowCommand> windowCommand,
        Action<VimOptions> optionsChanged,
        VimSharedState shared)
    {
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _exCommand = exCommand ?? throw new ArgumentNullException(nameof(exCommand));
        _windowCommand = windowCommand ?? throw new ArgumentNullException(nameof(windowCommand));
        _optionsChanged = optionsChanged ?? throw new ArgumentNullException(nameof(optionsChanged));
        _shared = shared ?? throw new ArgumentNullException(nameof(shared));

        _engine = new VimEngine(
            new AvaloniaEditVimBuffer(
                _editor,
                message => _session()?.ReportStatus(message),
                line => _session()?.ReportCommandLine(line)),
            options: null,
            shared);

        _engine.ModeChanged += OnModeChanged;
        _engine.ExCommandRequested += OnExCommandRequested;
        _engine.WindowCommandRequested += OnWindowCommandRequested;
        _engine.OptionsChanged += (_, _) => _optionsChanged(_engine.Options);
        _engine.IncSearchChanged += OnHighlightChanged;

        // The search highlight is part of what Vim shows: drawn only while the engine is attached.
        _highlight = new SearchHighlightRenderer(_editor, () => _shared, () => _engine.IncSearch, () => _attached);
        _editor.TextArea.TextView.BackgroundRenderers.Add(_highlight);
    }

    /// <summary>
    /// Gets the renderer that draws the search highlight on this editor.
    /// </summary>
    public SearchHighlightRenderer Highlight => _highlight;

    /// <summary>
    /// Starts following the highlight every engine shares, so a search in another pane repaints this
    /// one. Paired with <see cref="DisconnectHighlight"/>: the shared state outlives the editor.
    /// </summary>
    public void ConnectHighlight()
    {
        if (_highlightConnected)
        {
            return;
        }

        _highlightConnected = true;
        _shared.HighlightChanged += OnHighlightChanged;
        Repaint();
    }

    /// <summary>
    /// Stops following the shared highlight, when the editor leaves the screen.
    /// </summary>
    public void DisconnectHighlight()
    {
        if (!_highlightConnected)
        {
            return;
        }

        _highlightConnected = false;
        _shared.HighlightChanged -= OnHighlightChanged;
    }

    /// <summary>
    /// Gets the mode the engine is in. Meaningless while vim is switched off.
    /// </summary>
    public VimMode Mode => _engine.Mode;

    /// <summary>
    /// Gets the engine's options, as the last <see cref="Refresh"/> seeded them from the editor.
    /// </summary>
    public VimOptions Options => _engine.Options;

    /// <summary>
    /// Attaches or detaches the engine to follow the setting, and reports where that leaves the mode.
    /// </summary>
    /// <remarks>
    /// Called when the pane's ViewModel arrives and whenever the session says something changed, which
    /// is what makes the settings toggle take effect on the editor that is already open rather than on
    /// the next one.
    /// </remarks>
    public void Refresh()
    {
        bool enabled = _session()?.IsEnabled == true;

        // Before the early return, so a Refresh that changes nothing about the attachment still
        // brings the options up to date with the editor's — cheap, and one less state to reason about.
        _engine.Options.ShiftWidth = _editor.Options.IndentationSize;
        _engine.Options.ExpandTab = _editor.Options.ConvertTabsToSpaces;

        if (enabled == _attached)
        {
            return;
        }

        _attached = enabled;

        if (enabled)
        {
            _editor.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
            _editor.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
            _editor.AddHandler(InputElement.KeyDownEvent, OnKeyDownAfterEditor, RoutingStrategies.Bubble, handledEventsToo: true);

            // After the text area's own handlers, which place the caret and make the selection the
            // engine is then told about — and which handle the press, hence handled events too.
            _editor.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);

            // Before them: vim has no text drag-and-drop (BUG-B555).
            _editor.AddHandler(InputElement.PointerPressedEvent, OnPointerPressing, RoutingStrategies.Tunnel);
            _editor.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        }
        else
        {
            _editor.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
            _editor.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
            _editor.RemoveHandler(InputElement.KeyDownEvent, OnKeyDownAfterEditor);
            _editor.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            _editor.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            _editor.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressing);
            _pressClicks = 0;
        }

        // Reset either way: switching off has to close an insert session's undo group, and switching
        // on has to start from normal mode with a caret normal mode allows.
        _engine.Reset();
        ApplyMode();

        // The highlight shows or goes with Vim.
        Repaint();
    }

    /// <summary>
    /// Starts again on the document the control has just been given.
    /// </summary>
    /// <remarks>
    /// One control serves every tab, so a tab switch replaces the text under the engine. Coming back
    /// to normal mode is both the safe answer and the expected one — vim gives every buffer its own
    /// mode, and nobody expects to land in insert mode in a file they have just opened.
    /// </remarks>
    public void OnDocumentChanged()
    {
        if (!_attached)
        {
            return;
        }

        _engine.Reset();
        ApplyMode();
    }

    internal static VimKey? Translate(KeyEventArgs e)
    {
        VimSpecialKey special = e.Key switch
        {
            Key.Escape => VimSpecialKey.Escape,
            Key.Left => VimSpecialKey.Left,
            Key.Right => VimSpecialKey.Right,
            Key.Up => VimSpecialKey.Up,
            Key.Down => VimSpecialKey.Down,

            // Named for the command line and for the motions they are outside it. In insert mode the
            // engine turns them all down and AvaloniaEdit splits the line, rubs a character out, jumps
            // to the line's ends or indents as it always did.
            Key.Enter => VimSpecialKey.Enter,
            Key.Back => VimSpecialKey.Backspace,
            Key.Home => VimSpecialKey.Home,
            Key.End => VimSpecialKey.End,
            Key.Tab => VimSpecialKey.Tab,
            Key.PageUp => VimSpecialKey.PageUp,
            Key.PageDown => VimSpecialKey.PageDown,
            _ => VimSpecialKey.None,
        };

        if (special != VimSpecialKey.None)
        {
            return VimKey.Named(special, Modifiers(e.KeyModifiers));
        }

        // Ctrl+R, the undo keys and the five scroll commands — Ctrl+D, Ctrl+U, Ctrl+F, Ctrl+B, Ctrl+E — are
        // the commands in the contract that are a held key rather than a typed character, and a
        // modified key produces no text input at all, so they have to be recognised from the key
        // code. Safe for these, and only these: vim names each command by its letter, and every
        // layout puts the letter on the key marked with it. Everything else with Control or Alt on it
        // is built the same way and offered to the engine, which turns it down and lets the window's
        // own shortcuts have it.
        if (HasCommandModifier(e.KeyModifiers) && (e.Key >= Key.A) && (e.Key <= Key.Z))
        {
            return VimKey.Typed((char)('a' + (e.Key - Key.A)), Modifiers(e.KeyModifiers));
        }

        return null;
    }

    private static bool HasCommandModifier(KeyModifiers modifiers)
        => (modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != KeyModifiers.None;

    private static VimModifiers Modifiers(KeyModifiers modifiers)
    {
        VimModifiers translated = VimModifiers.None;

        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            translated |= VimModifiers.Shift;
        }

        if (modifiers.HasFlag(KeyModifiers.Control) || modifiers.HasFlag(KeyModifiers.Meta))
        {
            translated |= VimModifiers.Control;
        }

        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            translated |= VimModifiers.Alt;
        }

        return translated;
    }

    private void OnModeChanged(object? sender, VimMode mode) => ApplyMode();

    private void OnExCommandRequested(object? sender, VimExRequest request) => _exCommand(request);

    private void OnWindowCommandRequested(object? sender, VimWindowCommand command) => _windowCommand(command);

    private void OnHighlightChanged(object? sender, EventArgs e) => Repaint();

    private void Repaint() => _editor.TextArea.TextView.InvalidateLayer(_highlight.Layer);

    /// <summary>
    /// Reports the engine's mode again — when the pane it belongs to takes the keyboard back from
    /// another pane whose mode the status bar was showing.
    /// </summary>
    public void Announce() => ApplyMode();

    /// <summary>
    /// Takes back the last change for a menu — through the engine while vim is on, exactly as
    /// <c>Ctrl+Z</c> would.
    /// </summary>
    /// <remarks>
    /// Never straight to the editor while the engine is attached: an insert session holds an undo
    /// group open until <c>Esc</c>, and the editor's undo throws inside one (BUG-375B). The editor's own
    /// undo runs when vim is off, and when the engine turns the request down — while its command
    /// line is open, which is outside insert mode and so outside any group.
    /// </remarks>
    public void Undo()
    {
        if (!Routed() || !_engine.Undo())
        {
            _editor.Undo();
        }
    }

    /// <summary>
    /// Puts back what <see cref="Undo"/> took, for a menu, on the same terms.
    /// </summary>
    public void Redo()
    {
        if (!Routed() || !_engine.Redo())
        {
            _editor.Redo();
        }
    }

    /// <summary>
    /// Selects everything for a menu — through the engine while vim is on, exactly as <c>Ctrl+A</c> would:
    /// the whole document in linewise visual mode (BUG-E8C8).
    /// </summary>
    /// <remarks>
    /// The editor's own select all runs when vim is off, and when the engine turns the request down — in
    /// insert mode and while its command line is open, where the key is the editor's too.
    /// </remarks>
    public void SelectAll()
    {
        if (!Routed() || !_engine.SelectAll())
        {
            _editor.SelectAll();
        }
    }

    /// <summary>
    /// Tells the engine a menu's Cut, Copy, Paste or Delete has acted on the editor's selection: a visual mode
    /// ends, as <c>d</c>, <c>y</c> or <c>p</c> would end it, the caret placed as a click would place it (BUG-B555).
    /// </summary>
    /// <remarks>
    /// The menus act on the editor and its clipboard, not on vim's registers, so the edit itself is the editor's;
    /// without this, the mode would stay visual over text that has moved or gone. Outside a visual mode the caret
    /// is left where the edit put it — in insert mode, after what was pasted.
    /// </remarks>
    public void AfterMenuEdit()
    {
        if (Routed() && (_engine.Mode is VimMode.Visual or VimMode.VisualLine))
        {
            _engine.PlaceCaret();
        }
    }

    /// <summary>
    /// Brings a caret the view has just placed itself to where the mode allows one, as a click's is
    /// (<see cref="VimEngine.PlaceCaret"/>).
    /// </summary>
    public void PlaceCaret()
    {
        if (_attached)
        {
            _engine.PlaceCaret();
        }
    }

    /// <summary>
    /// Gets the engine ready for its file's new text (FEATURE-594A): an insert session ends, in normal mode.
    /// </summary>
    /// <remarks>
    /// The undo history is about to be cleared, which the editor's stack refuses inside the group an insert session
    /// holds open (BUG-375B). Any other mode is left for <see cref="AfterDiskRefresh"/>, once it is known what moved.
    /// </remarks>
    public void BeforeDiskRefresh()
    {
        if (_attached && (_engine.Mode == VimMode.Insert))
        {
            _engine.Reset();
            ApplyMode();
        }
    }

    /// <summary>
    /// Tells the engine its file's new text changed what the caret or the selection stood on: a visual mode ends,
    /// because its anchor may no longer be on the character it was put on, and in normal mode the caret is brought back
    /// onto its line.
    /// </summary>
    /// <remarks>
    /// Not called for a change after them, which leaves the mode, the selection and the column <c>j</c> and <c>k</c>
    /// keep to as they were.
    /// </remarks>
    public void AfterDiskRefresh()
    {
        if (!_attached)
        {
            return;
        }

        if (_engine.Mode is VimMode.Visual or VimMode.VisualLine)
        {
            _engine.Reset();
            ApplyMode();
        }
        else
        {
            _engine.PlaceCaret();
        }
    }

    /// <summary>
    /// Keeps a change made from outside the editor apart from what an insert session is typing
    /// (<see cref="VimEngine.BreakUndoStep"/>). Called before the change and after it.
    /// </summary>
    public void BreakUndoStep()
    {
        if (_attached)
        {
            _engine.BreakUndoStep();
        }
    }

    // The same test OnKeyDown makes before offering the engine a key: a menu's undo or select all goes
    // where the key would have gone.
    private bool Routed() => _attached && !_editor.IsReadOnly && (_editor.Document is not null);

    private void ApplyMode()
    {
        _session()?.ReportMode(_attached ? _engine.Mode : VimMode.Normal);

        // The nearest thing to a block caret that costs nothing: AvaloniaEdit draws the caret a whole
        // character wide in overstrike mode. The command modes type nothing, so the overwriting half
        // of that mode never comes into play.
        _editor.TextArea.OverstrikeMode = _attached && (_engine.Mode != VimMode.Insert);
    }

    /// <summary>
    /// Whether a key is one of the editor's find shortcuts — <c>Ctrl+F</c> or <c>Ctrl+H</c>, with nothing
    /// else held — which open AvaloniaEdit's find panel in every mode and are never offered to the engine.
    /// </summary>
    /// <param name="e">The key event.</param>
    /// <returns><see langword="true"/> for <c>Ctrl+F</c> and <c>Ctrl+H</c> (<c>Cmd</c> on macOS).</returns>
    internal static bool IsSearchShortcut(KeyEventArgs e)
        => (e.Key is Key.F or Key.H)
            && (e.KeyModifiers is KeyModifiers.Control or KeyModifiers.Meta);

    /// <summary>
    /// Whether an event was raised from inside AvaloniaEdit's find panel — one of its text boxes or
    /// buttons — rather than from the text.
    /// </summary>
    /// <param name="source">The event's source.</param>
    /// <returns><see langword="true"/> when the source is the panel or anything in it.</returns>
    private bool IsInSearchPanel(object? source)
        => (_editor.SearchPanel is { } panel)
            && (source is Visual visual)
            && (ReferenceEquals(visual, panel) || panel.IsVisualAncestorOf(visual));

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // A key typed into the find panel is the panel's, whatever the mode: the panel is a text field
        // of its own, and the engine's keys are for the text.
        if (_editor.IsReadOnly || (_editor.Document is null) || IsInSearchPanel(e.Source))
        {
            return;
        }

        // Esc from the text while the find panel is open, when vim would do nothing with it: left to
        // the text area, which closes the panel, as it does with vim off. In insert mode, in a visual
        // mode or with a command half typed, Esc is vim's first, and the next one closes the panel.
        if ((e.Key == Key.Escape)
            && (e.KeyModifiers == KeyModifiers.None)
            && (_editor.SearchPanel is { IsOpened: true })
            && (_engine.Mode == VimMode.Normal)
            && !_engine.HasPendingSequence)
        {
            return;
        }

        // The editor's, in every mode: left unhandled for the text area, which opens its find panel.
        // Vim's own Ctrl+F — a page down — is given up for it; Page Down still does that.
        if (IsSearchShortcut(e))
        {
            return;
        }

        if (Translate(e) is { } key)
        {
            e.Handled = _engine.HandleKey(key);

            return;
        }

        // A key that types nothing and means nothing to vim. Left alone in insert mode, where it is
        // the editor's; taken away from the editor in the command modes, where nothing may edit the
        // document behind the engine's back.
        e.Handled = (_engine.Mode != VimMode.Insert)
            && !HasCommandModifier(e.KeyModifiers)
            && EditorKeys.Contains(e.Key);
    }

    // Once the text area has acted on a find shortcut. After it rather than before, because the panel
    // takes a one-line selection as what to look for, and leaving a visual mode would clear it first.
    private void OnKeyDownAfterEditor(object? sender, KeyEventArgs e)
    {
        if (IsSearchShortcut(e) && !IsInSearchPanel(e.Source) && (_editor.SearchPanel is { IsOpened: true }))
        {
            _engine.Interrupt();
        }
    }

    /// <summary>
    /// Whether a pointer event was raised over the text itself — not over the scrollbars or the find
    /// panel, which have pointer gestures of their own.
    /// </summary>
    private bool IsOnText(object? source)
    {
        AvaloniaEdit.Rendering.TextView view = _editor.TextArea.TextView;

        return (source is Visual visual) && (ReferenceEquals(visual, view) || view.IsVisualAncestorOf(visual));
    }

    /// <summary>
    /// Whether a pointer event was raised over the line numbers, where a click picks a line and a drag
    /// several.
    /// </summary>
    private static bool IsOnLineNumbers(object? source)
        => (source as Visual)?.FindAncestorOfType<LineNumberMargin>(includeSelf: true) is not null;

    // A plain press inside the selection would have the editor pick the text up, to move it wherever the pointer lets
    // go — behind the engine's back. Vim has no such thing: a press there starts a new selection, as anywhere else. So
    // the selection is let go of before the editor sees the press, which then does what a plain press does anywhere:
    // it clears the selection and puts the caret down. The editor still takes text and files dropped from elsewhere.
    private void OnPointerPressing(object? sender, PointerPressedEventArgs e)
    {
        if ((e.ClickCount == 1)
            && !e.KeyModifiers.HasFlag(KeyModifiers.Shift)
            && !_editor.TextArea.Selection.IsEmpty
            && IsOnText(e.Source)
            && e.GetCurrentPoint(_editor).Properties.IsLeftButtonPressed)
        {
            _editor.TextArea.ClearSelection();
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        _pressClicks = 0;

        if (_editor.IsReadOnly
            || (_editor.Document is null)
            || !e.GetCurrentPoint(_editor).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _pressOnLineNumbers = IsOnLineNumbers(e.Source);

        if (!_pressOnLineNumbers && !IsOnText(e.Source))
        {
            return;
        }

        _pressClicks = e.ClickCount;
        _pressExtends = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        // A double-click has selected its word by now: visual mode from the moment it lands, so the
        // mode the status bar shows is right while the button is still down.
        if ((_pressClicks >= 2) && !_pressOnLineNumbers)
        {
            AdoptPointerSelection(linewise: _pressClicks >= 3);
        }
    }

    // On the release rather than the press: a press that goes on to drag starts its selection where it
    // landed, and bringing the caret back onto the line first would move that start.
    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        int clicks = _pressClicks;
        _pressClicks = 0;

        if ((clicks == 0) || (e.InitialPressMouseButton != MouseButton.Left) || _editor.IsReadOnly || (_editor.Document is null))
        {
            return;
        }

        // A plain click that left nothing selected put the caret down. Whatever left text selected —
        // a drag, a click with Shift, a double-click taken over again as it ends (dragging after it
        // reaches further a word at a time) — is a visual selection: linewise when it was made on the
        // line numbers or by a triple-click, charwise otherwise.
        if (_editor.TextArea.Selection.IsEmpty)
        {
            _engine.PlaceCaret();
        }
        else
        {
            AdoptPointerSelection(linewise: _pressOnLineNumbers || (clicks >= 3));
        }
    }

    /// <summary>
    /// Hands the engine the selection a pointer gesture has made, as a visual selection.
    /// </summary>
    /// <param name="linewise">
    /// Whether the gesture picks whole lines — a triple-click, the line numbers — which becomes linewise
    /// when the selection does cover whole lines.
    /// </param>
    private void AdoptPointerSelection(bool linewise)
    {
        AvaloniaEdit.Editing.Selection selection = _editor.TextArea.Selection;

        if (selection.IsEmpty)
        {
            // A double-click on nothing selectable — past the end of the text — is a click.
            _engine.PlaceCaret();

            return;
        }

        // A block, made with Alt and a drag: the engine has no mode for it, and it stays the editor's.
        if (selection is RectangleSelection)
        {
            return;
        }

        AvaloniaEdit.Document.ISegment segment = selection.SurroundingSegment;

        // The caret is on the far edge: at the start of a selection dragged backwards.
        bool backwards = (_editor.CaretOffset == segment.Offset) && (segment.Length > 1);
        int anchor = backwards ? segment.EndOffset : segment.Offset;
        int active = backwards ? segment.Offset : segment.EndOffset;

        _engine.AdoptSelection(anchor, active, linewise: linewise && CoversWholeLines(segment));
    }

    // From the start of a line to the end of one — its last character or its line break: what a
    // triple-click selects (AvaloniaEdit leaves the line break out).
    private bool CoversWholeLines(AvaloniaEdit.Document.ISegment segment)
    {
        if (_editor.Document is not { } document)
        {
            return false;
        }

        AvaloniaEdit.Document.DocumentLine last = document.GetLineByOffset(segment.EndOffset);
        bool startsALine = document.GetLineByOffset(segment.Offset).Offset == segment.Offset;
        bool endsALine = (last.Offset == segment.EndOffset) || (last.EndOffset == segment.EndOffset);

        return startsALine && endsALine;
    }

    private void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (_editor.IsReadOnly || (_editor.Document is null) || (_engine.Mode == VimMode.Insert) || IsInSearchPanel(e.Source))
        {
            return;
        }

        // Handled whatever the text turns out to be: a command mode types nothing, so a character
        // with no command behind it must still not reach the document.
        e.Handled = true;

        string text = e.Text ?? string.Empty;

        for (int index = 0; index < text.Length; index++)
        {
            if (_engine.Mode == VimMode.Insert)
            {
                // One event can carry several characters — an input method delivers a composed word
                // in one go — and one of them has just switched to insert mode. The rest is typing,
                // and the editor will not see this event again, so it is typed here. Inside the
                // session's undo group, because that is what the command that opened it started.
                Insert(text[index..]);

                return;
            }

            _engine.HandleKey(VimKey.Typed(text[index]));
        }
    }

    private void Insert(string text)
    {
        if (_editor.Document is not { } document)
        {
            return;
        }

        int offset = _editor.CaretOffset;

        document.Insert(offset, text);
        _editor.CaretOffset = offset + text.Length;
    }
}
