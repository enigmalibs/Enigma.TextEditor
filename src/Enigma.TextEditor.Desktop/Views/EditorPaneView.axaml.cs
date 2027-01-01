using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit.Editing;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Layout;
using Enigma.TextEditor.Core.Vim;
using Enigma.TextEditor.Desktop.Extensions;
using Enigma.TextEditor.Desktop.Services;
using Enigma.TextEditor.Desktop.ViewModels;
using AvaloniaTextEditor = AvaloniaEdit.TextEditor;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// One editor pane: a tab strip over a single <see cref="AvaloniaTextEditor"/> that shows the active tab.
/// </summary>
/// <remarks>
/// <para>
/// The editor is shared by every tab. Switching tabs swaps its document, and this view puts the caret
/// and the scroll back where the incoming tab was left — and records them for the outgoing one as the
/// user moves — so each tab behaves as if it had an editor of its own.
/// </para>
/// <para>
/// A tab dragged onto another pane is <em>not</em> a platform drag-and-drop session, and that is deliberate. The
/// gesture never leaves the window, and over its own window Avalonia's X11 drag source delivers the drag in process
/// without offering it over the protocol, while still taking the X drag selection: a Wayland compositor bridging that
/// drag sees one nobody has accepted, and draws the refusal pointer for the whole gesture, whatever this view answers
/// (Enigma.GitClient's BUG-11A4 established it, for its branch badges). Run from pointer events with a capture, the
/// gesture wears an ordinary cursor. Files dropped from outside the application still come through the platform.
/// </para>
/// <para>
/// Let go over a pane's tab strip or the middle of its text, the tab moves into that pane. Let go near one of the text's
/// edges (<see cref="TabDragGesture.EdgeShare"/> of the way in), the pane splits on that side and the tab goes into the
/// new half — its own pane included, when that pane keeps another tab.
/// </para>
/// <para>
/// Files dragged in from outside get the same zones and the same hint: over the strip or the middle they open in the
/// pane, near an edge the pane splits on that side and they open in the new half — unless the pane has no tab, which
/// takes them whole. A platform drag is reported to the pane under the pointer, so each pane shows its own hint for
/// files, where for a tab the pane it comes from shows it on the pane it would land on.
/// </para>
/// <para>
/// A right-click on a tab opens the tab menu about that tab, without showing it: close it, the others, the ones to its
/// right or all of them, copy its file's path, or split it off to the right or below — the menu's twin of dropping it on
/// that edge (FEATURE-C6A8).
/// </para>
/// <para>
/// A file another program writes changes under the view (FEATURE-594A). Whatever is being read or selected stays where
/// it is; only a view with nothing selected and its caret on the last line keeps to the end, and scrolls there only when
/// the end was on screen — scrolling back to read a few lines is not undone by the next one written.
/// </para>
/// </remarks>
public partial class EditorPaneView : UserControl
{
    /// <summary>
    /// The gap either side of the line numbers.
    /// </summary>
    public const double LineNumberSpacing = 4;

    /// <summary>
    /// How far one notch of the wheel moves the tab strip sideways: Avalonia's own step for Shift and the wheel, so
    /// that both gestures move it alike.
    /// </summary>
    internal const double TabStripWheelStep = 50;

    /// <summary>
    /// The editor's vertical scrollbar for the minimap setting: hidden while the minimap stands in for
    /// it, shown when needed otherwise.
    /// </summary>
    public static readonly IValueConverter VerticalScrollBarFor =
        new FuncValueConverter<bool, ScrollBarVisibility>(minimap => minimap ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto);

    /// <summary>
    /// The pointer worn while a tab is carried, made once: a cursor is a platform handle, not a value, and a drag asks
    /// for it on every pointer move.
    /// </summary>
    internal static readonly Cursor CarryingCursor = new(StandardCursorType.DragMove);

    private VimEditorBehavior? _vim;

    private EditorPaneViewModel? _pane;
    private IVimSession? _paneSession;
    private IVimSession? _session;
    private EditorTabViewModel? _current;
    private DocumentViewModel? _indented;
    private EditorAppearance? _appearance;

    // The editor's own scroll viewer, once its template is applied: the one place that knows which part
    // of the text is on screen, and the one whose offset actually moves the view in AvaloniaEdit 12.
    private ScrollViewer? _scroll;

    // From a buffer's arrival in the editor until the view is back where its tab left it. The offset the view goes
    // through meanwhile — the outgoing text's, cut to the new one's length — is not a place to remember for the tab.
    private bool _isRestoringScroll;

    // How the view stood when its file's new text arrived, until that text is in.
    private RefreshPlace? _refreshing;

    // A tab dragged off the strip to another pane, or to a side of one.
    private readonly TabStripDrag _tabDrag;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditorPaneView"/> class.
    /// </summary>
    public EditorPaneView()
    {
        InitializeComponent();

        Editor.Options.HighlightCurrentLine = true;

        // Set on the instance rather than through a style: ShowLineNumbers builds this margin in code,
        // so whichever value was assigned last wins, and assigning it here cannot lose that race.
        foreach (LineNumberMargin margin in Editor.TextArea.LeftMargins.OfType<LineNumberMargin>())
        {
            margin.Margin = new Thickness(LineNumberSpacing, 0);
        }

        Editor.DocumentChanged += OnEditorDocumentChanged;
        Editor.TextArea.Caret.PositionChanged += OnCaretPositionChanged;
        Editor.TextArea.TextView.ScrollOffsetChanged += OnTextViewMoved;
        Editor.TextArea.TextView.VisualLinesChanged += OnTextViewMoved;

        Editor.TemplateApplied += OnEditorTemplateApplied;
        SearchPanelTabOrder.Attach(Editor);
        Minimap.ScrollRequested += OnMinimapScrollRequested;
        Minimap.PointerWheelChanged += OnMinimapPointerWheelChanged;

        // Files dropped on the pane open in it; a tab dragged off the strip moves to the pane it is dropped on; the
        // editor's own menu acts on the text it was opened on. Each its own helper, listening for the pane's life.
        _ = new PaneFileDrop(this);
        _tabDrag = new TabStripDrag(this, Tabs);
        EditorContextMenu.Attach(EditorMenu, Editor, Undo, Redo, SelectAll, AfterMenuEdit);

        // A double-click on the strip's empty part opens a new tab there. Handled events too: the list takes the press
        // the double-click is made of.
        Strip.AddHandler(DoubleTappedEvent, OnStripDoubleTapped, RoutingStrategies.Bubble, handledEventsToo: true);

        // Not handled events: Shift+wheel and a sideways swipe already scroll the strip, and must not scroll it twice.
        Tabs.AddHandler(PointerWheelChangedEvent, OnTabsPointerWheelChanged, RoutingStrategies.Bubble);

        // The tab menu: about the tab it is asked for over, which a right press does not select. Tunnelling, so the press
        // is taken before the list selects with it, and the request before the menu opens on it.
        TabMenu.DataContext = null;
        Tabs.AddHandler(PointerPressedEvent, OnTabsRightPressed, RoutingStrategies.Tunnel);
        Tabs.AddHandler(ContextRequestedEvent, OnTabsContextRequested, RoutingStrategies.Tunnel);

        foreach (MenuItem item in TabMenu.Items.OfType<MenuItem>())
        {
            item.Click += OnTabMenuItemClick;
        }
    }

    /// <summary>
    /// Gets a value indicating whether a tab of this pane is being dragged.
    /// </summary>
    internal bool IsDraggingTab => _tabDrag.IsDragging;

    /// <summary>
    /// Gets a value indicating whether a carried tab would land on this pane if let go, which the pane shows: over the
    /// whole of itself when the tab would move here, over the half on <see cref="DropSide"/> when it would split there.
    /// </summary>
    internal bool IsDropTarget => DropHint.IsVisible;

    /// <summary>
    /// Gets the side the pane would split on for the tab it shows as landing here, or <see langword="null"/> when the
    /// tab would move into the pane, or would not land here at all.
    /// </summary>
    internal FocusDirection? DropSide { get; private set; }

    /// <summary>
    /// Shows that a carried tab would land here: over the whole pane for a move, over the half on a side for a split,
    /// which is where the new pane would stand.
    /// </summary>
    /// <param name="side">The side the pane would split on, or <see langword="null"/> for a move.</param>
    internal void ShowDropHint(FocusDirection? side)
    {
        (int column, int columnSpan, int row, int rowSpan) = side switch
        {
            FocusDirection.Left => (0, 1, 0, 2),
            FocusDirection.Right => (1, 1, 0, 2),
            FocusDirection.Up => (0, 2, 0, 1),
            FocusDirection.Down => (0, 2, 1, 1),
            _ => (0, 2, 0, 2),
        };

        Grid.SetColumn(DropHint, column);
        Grid.SetColumnSpan(DropHint, columnSpan);
        Grid.SetRow(DropHint, row);
        Grid.SetRowSpan(DropHint, rowSpan);

        DropSide = side;
        DropHint.IsVisible = true;
    }

    /// <summary>
    /// Stops showing that a carried tab would land here.
    /// </summary>
    internal void HideDropHint()
    {
        DropSide = null;
        DropHint.IsVisible = false;
    }

    /// <summary>
    /// Which side of this pane a tab let go at a point would split it on.
    /// </summary>
    /// <param name="point">The point, relative to this pane.</param>
    /// <returns>
    /// The side, or <see langword="null"/> over the tab strip or the middle of the content, where the tab would move
    /// into the pane instead.
    /// </returns>
    internal FocusDirection? SideAt(Point point)
    {
        // The content starts below the strip — or at the top, when no tab leaves the strip hidden.
        double top = Strip.IsVisible && (Strip.TranslatePoint(new Point(0, Strip.Bounds.Height), this) is { } bottom)
            ? bottom.Y
            : 0;

        return point.Y < top
            ? null
            : TabDragGesture.SideFor(new Point(point.X, point.Y - top), new Size(Bounds.Width, Bounds.Height - top));
    }

    /// <summary>
    /// Which side of this pane files let go at a point would split it on.
    /// </summary>
    /// <param name="point">The point, relative to this pane.</param>
    /// <returns>
    /// The side, as for a tab (<see cref="SideAt"/>), or <see langword="null"/> where the files would open in the pane:
    /// over the strip, in the middle, and anywhere on a pane with no tab, which a split would leave empty beside them.
    /// </returns>
    internal FocusDirection? FileSideAt(Point point)
        => _pane?.CanSplitWithFiles() == true ? SideAt(point) : null;

    /// <summary>
    /// Gets the Vim behaviour attached to the editor, once the pane it belongs to is known.
    /// </summary>
    internal VimEditorBehavior? Vim => _vim;

    /// <summary>
    /// Gets the editor control, for the commands that act on the focused editor (cut, copy, paste…).
    /// </summary>
    public AvaloniaTextEditor EditorControl => Editor;

    /// <summary>
    /// Takes back the last change for the Edit menu and the editor's own menu: through vim while it is
    /// on (<see cref="VimEditorBehavior.Undo"/>), straight to the editor otherwise.
    /// </summary>
    internal void Undo()
    {
        if (_vim is { } vim)
        {
            vim.Undo();
        }
        else
        {
            Editor.Undo();
        }
    }

    /// <summary>
    /// Puts back what <see cref="Undo"/> took, on the same terms.
    /// </summary>
    internal void Redo()
    {
        if (_vim is { } vim)
        {
            vim.Redo();
        }
        else
        {
            Editor.Redo();
        }
    }

    /// <summary>
    /// Selects everything for the Edit menu and the editor's own menu: through vim while it is on
    /// (<see cref="VimEditorBehavior.SelectAll"/>), which makes it a linewise visual selection, straight to
    /// the editor otherwise.
    /// </summary>
    internal void SelectAll()
    {
        if (_vim is { } vim)
        {
            vim.SelectAll();
        }
        else
        {
            Editor.SelectAll();
        }
    }

    /// <summary>
    /// Tells vim, while it is on, that a menu's Cut, Copy, Paste or Delete has just acted on the editor
    /// (<see cref="VimEditorBehavior.AfterMenuEdit"/>): a visual mode ends, as its own operators end it.
    /// </summary>
    internal void AfterMenuEdit() => _vim?.AfterMenuEdit();

    /// <summary>
    /// Gets the editor's appearance, once the pane is loaded.
    /// </summary>
    internal EditorAppearance? Appearance => _appearance;

    /// <summary>
    /// Gets the tab the editor is showing now.
    /// </summary>
    internal EditorTabViewModel? CurrentTab => _current;

    /// <summary>
    /// Gets the hex view, shown in the editor's place for a hex tab.
    /// </summary>
    internal HexView HexView => Hex;

    /// <summary>
    /// Gets the minimap beside the text.
    /// </summary>
    internal EditorMinimap MinimapControl => Minimap;

    /// <summary>
    /// Moves the keyboard focus into the editor — or onto the hex rows, for a hex tab.
    /// </summary>
    public void FocusEditor()
    {
        if (_pane is { IsHexActive: true })
        {
            Hex.FocusRows();
        }
        else
        {
            Editor.TextArea.Focus();
        }
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        FollowSession(null);

        if (_pane is not null)
        {
            _pane.PropertyChanged -= OnPanePropertyChanged;
        }

        _pane = DataContext as EditorPaneViewModel;

        if (_pane is { } pane)
        {
            pane.PropertyChanged += OnPanePropertyChanged;
            _paneSession = new PaneVimSession(pane.Vim, () => pane.IsActive);
            Hex.Attach(pane, _paneSession);

            // Built with the first pane rather than in the constructor, because the engine is born
            // with the state it shares with every other pane's engine — the registers, the last search
            // — and that comes from the pane's host. Not awaited: an ex or window command ends in a
            // save, a split or a dialog, and this is a keystroke handler with nowhere to return a
            // task to; failures are reported by the services the commands go through.
            if (_vim is null)
            {
                _vim = new VimEditorBehavior(
                    Editor,
                    () => _session,
                    request => _pane?.ExecuteExAsync(request).Forget(),
                    command => _pane?.ExecuteWindowAsync(command).Forget(),
                    OnVimOptionsChanged,
                    pane.VimShared);

                // Already on screen when the pane arrived: OnLoaded has run and will not connect it.
                if (IsLoaded)
                {
                    _vim.ConnectHighlight();
                }
            }
        }
        else
        {
            _paneSession = null;
        }

        FollowSession(_paneSession);

        base.OnDataContextChanged(e);
    }

    /// <inheritdoc />
    protected override void OnLoaded(RoutedEventArgs e)
    {
        // Not the constructor: finding a brush walks up to the application's resources, and the
        // variant is only resolved to light or dark once the control is in a tree.
        _appearance ??= new EditorAppearance(
            Editor,
            ActualThemeVariant,
            failure => Dispatcher.UIThread.Post(() => _pane?.ReportHighlightingFailure(failure)));
        ApplyLanguage();
        ActualThemeVariantChanged += OnActualThemeVariantChanged;
        FollowIndentation(_current?.Document);
        FollowSession(_paneSession);
        _vim?.ConnectHighlight();

        base.OnLoaded(e);
    }

    /// <inheritdoc />
    protected override void OnUnloaded(RoutedEventArgs e)
    {
        ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        FollowIndentation(null);

        // Disposed rather than kept: it holds a background tokenizer and a line transformer on the
        // text view. OnLoaded builds a new one if the pane comes back.
        _appearance?.Dispose();
        _appearance = null;

        // The session and the shared Vim state are container singletons and outlive this control:
        // leaving handlers on them would keep the whole pane alive.
        FollowSession(null);
        _vim?.DisconnectHighlight();

        base.OnUnloaded(e);
    }

    // A pane view taken out of the tree while the split host rebuilds has no variant for a moment; it
    // gets the real one again when it is put back.
    private void OnActualThemeVariantChanged(object? sender, EventArgs e)
    {
        if (ActualThemeVariant is { } variant)
        {
            _appearance?.Apply(variant);
        }
    }

    // A middle click anywhere on a tab closes it — the convention every browser and editor shares.
    // PointerReleased, so a press that began elsewhere and drifted over a tab does not close it.
    private void OnTabsPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if ((e.InitialPressMouseButton != MouseButton.Middle)
            || ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>()?.DataContext is not EditorTabViewModel tab))
        {
            return;
        }

        e.Handled = true;
        _pane?.CloseTabCommand.Execute(tab);
    }

    // A right press on a tab would select it — show it — before its menu opens. The menu is about the tab, not a reason to
    // swap the text under the pointer, as in a browser's strip.
    private void OnTabsRightPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(Tabs).Properties.IsRightButtonPressed)
        {
            e.Handled = true;
        }
    }

    // Over a tab, the menu is about that tab. Over the strip's empty part, or its scrollbar, there is no tab to be about,
    // and no menu.
    private void OnTabsContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if ((_pane is not { } pane)
            || (e.Source is not Visual source)
            || (source.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null)
            || (source.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext is not EditorTabViewModel tab))
        {
            e.Handled = true;

            return;
        }

        TabMenu.DataContext = tab;
        pane.RefreshTabCommands();
    }

    // Once an item has run, the keyboard goes back to the text — this pane's, while it is still the one with the keyboard:
    // a split hands it to the new pane, and closing the last tab of a split closes the pane.
    private void OnTabMenuItemClick(object? sender, RoutedEventArgs e)
        => Dispatcher.UIThread.Post(
            () =>
            {
                if (_pane is { IsActive: true, HasActiveTab: true })
                {
                    FocusEditor();
                }
            },
            DispatcherPriority.Background);

    // The list scrolls each axis by the wheel's own delta, and the strip has no vertical one to scroll: a plain wheel,
    // which only turns vertically, would move nothing. Down goes on to the later tabs, as in a browser's strip.
    private void OnTabsPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if ((e.Delta.Y == 0) || (Tabs.Scroll is not ScrollViewer scroll))
        {
            return;
        }

        double end = Math.Max(0, scroll.Extent.Width - scroll.Viewport.Width);
        double offset = Math.Clamp(scroll.Offset.X - (e.Delta.Y * TabStripWheelStep), 0, end);

        if (Math.Abs(offset - scroll.Offset.X) < 0.5)
        {
            return;
        }

        scroll.Offset = new Vector(offset, scroll.Offset.Y);
        e.Handled = true;
    }

    // A view of the right panel turned on or off from the text's menu: it is about the text, which keeps the keyboard.
    private void OnPanelItemClick(object? sender, RoutedEventArgs e) => Editor.TextArea.Focus();

    // Right of the last tab, or under the tabs: not on a tab — its close button is part of it — and not on the scrollbar,
    // where two quick clicks are scrolling. Focused once the editor shows the new buffer.
    private void OnStripDoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((_pane is not { } pane)
            || (e.Source is not Visual source)
            || (source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not null)
            || (source.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null))
        {
            return;
        }

        e.Handled = true;

        if (pane.NewTab() is not null)
        {
            Dispatcher.UIThread.Post(FocusEditor, DispatcherPriority.Loaded);
        }
    }

    private void OnEditorDocumentChanged(object? sender, EventArgs e)
    {
        // Matched on the control's document rather than read from ActiveTab: the binding and the
        // property notification have no guaranteed order between them, and this answer cannot be wrong.
        _current = _pane?.Tabs.FirstOrDefault(tab => ReferenceEquals(tab.Document.Document, Editor.Document));
        _isRestoringScroll = _current is not null;

        FollowIndentation(_current?.Document);

        // The text under the engine has been replaced wholesale, so it starts again on this one — in
        // normal mode, with a caret normal mode allows.
        _vim?.OnDocumentChanged();

        RestoreViewState();
        ReportCaretToMinimap();
    }

    private void OnEditorTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (_scroll is not null)
        {
            _scroll.ScrollChanged -= OnEditorScrollChanged;
        }

        _scroll = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");

        if (_scroll is not null)
        {
            _scroll.ScrollChanged += OnEditorScrollChanged;
        }

        ReportViewportToMinimap();
    }

    // Offset, extent and viewport all arrive here: a scroll, a longer document, a taller pane, a wrap.
    private void OnEditorScrollChanged(object? sender, ScrollChangedEventArgs e) => ReportViewportToMinimap();

    /// <summary>
    /// Tells the minimap which part of the text is on screen, and where the caret is.
    /// </summary>
    /// <remarks>
    /// The text area is a logical scrollable that counts in pixels, so the scroll viewer's offset,
    /// extent and viewport are the document's own.
    /// </remarks>
    private void ReportViewportToMinimap()
    {
        double extent = _scroll?.Extent.Height ?? 0;

        if ((_scroll is null) || (extent <= 0))
        {
            // Nothing to scroll: all of it is on screen, which is what a full window says.
            Minimap.ViewportStart = 0;
            Minimap.ViewportEnd = 1;
        }
        else
        {
            Minimap.ViewportStart = Math.Clamp(_scroll.Offset.Y / extent, 0, 1);
            Minimap.ViewportEnd = Math.Clamp((_scroll.Offset.Y + _scroll.Viewport.Height) / extent, 0, 1);
        }

        ReportCaretToMinimap();
    }

    // Measured where the caret's line is drawn, not by its number: with word wrap a long line takes
    // several rows, and the mark has to agree with the window around it.
    private void ReportCaretToMinimap()
    {
        double extent = _scroll?.Extent.Height ?? 0;

        if ((Editor.TextArea.TextView.Document is not { } document) || (extent <= 0))
        {
            Minimap.CaretPosition = double.NaN;

            return;
        }

        // Clamped: during a swap the caret can still stand where it was in the outgoing, longer text.
        int line = Math.Clamp(Editor.TextArea.Caret.Line, 1, document.LineCount);
        double top = Editor.TextArea.TextView.GetVisualTopByDocumentLine(line);
        Minimap.CaretPosition = Math.Clamp(top / extent, 0, 1);
    }

    private void OnMinimapScrollRequested(object? sender, double start)
    {
        if (_scroll is null)
        {
            return;
        }

        _scroll.Offset = new Vector(_scroll.Offset.X, Math.Clamp(start * _scroll.Extent.Height, 0, FurthestOffset(_scroll)));
    }

    // The wheel over the map scrolls the text by what the wheel over the text does: the map stands where
    // the scrollbar did, and the scrollbar passed the wheel on.
    private void OnMinimapPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_scroll is null)
        {
            return;
        }

        double step = ((ILogicalScrollable)Editor.TextArea.TextView).ScrollSize.Height;

        _scroll.Offset = new Vector(_scroll.Offset.X, Math.Clamp(_scroll.Offset.Y - (e.Delta.Y * step), 0, FurthestOffset(_scroll)));
        e.Handled = true;
    }

    private static double FurthestOffset(ScrollViewer scroll) => Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);

    private void RestoreViewState()
    {
        if (_current is not { } tab)
        {
            return;
        }

        // Left on the last line of a text that has grown since: the tab was keeping to the end, and still is.
        int length = Editor.Document?.TextLength ?? 0;
        int caret = Math.Min(tab.CaretOffset, length);
        bool toEnd = tab is { KeepsToEnd: true, Document.IsHex: false }
            && (Editor.Document is { } document)
            && (document.GetLineByOffset(caret).LineNumber < document.LineCount);

        Editor.CaretOffset = toEnd ? length : caret;

        if (toEnd)
        {
            _vim?.PlaceCaret();
        }

        RecordKeepsToEnd();

        // Posted: the text view has to have measured the new document before it can scroll, and the
        // focus has to come after whatever click started this (a tab, a menu) has taken it.
        Dispatcher.UIThread.Post(
            () =>
            {
                if (!ReferenceEquals(tab, _current))
                {
                    return;
                }

                _isRestoringScroll = false;

                if (toEnd)
                {
                    Editor.TextArea.Caret.BringCaretToView();
                }
                else
                {
                    RestoreScroll(tab);
                }

                if (tab.Document.IsHex && (tab.Hex.Row >= 0))
                {
                    Hex.GoTo(tab.Hex.Row);
                }

                FocusEditor();
            },
            DispatcherPriority.Background);
    }

    // Through the scroll viewer, as the minimap does: the editor's own ScrollToVerticalOffset moves nothing in
    // AvaloniaEdit 12.0. It stops at the end of a text that has become shorter.
    private void RestoreScroll(EditorTabViewModel tab)
    {
        if ((_scroll is null) || (Editor.Document is not { } document))
        {
            return;
        }

        AvaloniaEdit.Rendering.TextView view = Editor.TextArea.TextView;
        double top = tab.VerticalScrollOffset;

        if ((tab.TopLine > 0) && (tab.TopLine <= document.LineCount) && (view.Bounds.Width > 0))
        {
            // Laid out first: until it is, a wrapped line counts as one row, and any place further down it would be on
            // one of the lines after.
            view.EnsureVisualLines();
            double height = view.GetOrConstructVisualLine(document.GetLineByNumber(tab.TopLine)).Height;

            top = view.GetVisualTopByDocumentLine(tab.TopLine) + Math.Clamp(tab.TopLineOffset, 0, height);
        }

        _scroll.Offset = new Vector(tab.HorizontalScrollOffset, top);
    }

    // The editor's indentation options are per control, the indentation is per buffer: they are put in
    // step on every swap, and again whenever the buffer's indentation changes. The buffer followed is
    // also the one whose reload has to put vim back in normal mode first (OnDocumentReloading), and
    // whose file's changes the view keeps its place through (OnDocumentRefreshing).
    private void FollowIndentation(DocumentViewModel? document)
    {
        if (_indented is not null)
        {
            _indented.PropertyChanged -= OnDocumentPropertyChanged;
            _indented.Reloading -= OnDocumentReloading;
            _indented.Refreshing -= OnDocumentRefreshing;
            _indented.Refreshed -= OnDocumentRefreshed;
            _indented.UndoStepBreaking -= OnUndoStepBreaking;
        }

        _indented = document;

        if (_indented is not null)
        {
            _indented.PropertyChanged += OnDocumentPropertyChanged;
            _indented.Reloading += OnDocumentReloading;
            _indented.Refreshing += OnDocumentRefreshing;
            _indented.Refreshed += OnDocumentRefreshed;
            _indented.UndoStepBreaking += OnUndoStepBreaking;
            ApplyIndentation(_indented);
        }

        ApplyLanguage();
    }

    // A reload clears the undo history, which the editor's stack refuses to do while an insert
    // session's group is open (BUG-375B). The text is about to be replaced wholesale, as a tab switch
    // replaces it, so the engine starts again the same way — closing the group — before it is.
    private void OnDocumentReloading(object? sender, EventArgs e) => _vim?.OnDocumentChanged();

    private void OnUndoStepBreaking(object? sender, EventArgs e) => _vim?.BreakUndoStep();

    // The file's new text is about to go in. Where the view stands decides what it does about it, and can only be told
    // now, while the old text is still there.
    private void OnDocumentRefreshing(object? sender, DiskRefreshEventArgs e)
    {
        _refreshing = null;

        if (!Shows(sender))
        {
            return;
        }

        _vim?.BeforeDiskRefresh();

        AvaloniaEdit.Editing.Selection selection = Editor.TextArea.Selection;
        int caret = Editor.CaretOffset;

        if (IsSelecting)
        {
            int reach = selection.IsEmpty ? caret : Math.Max(caret, selection.SurroundingSegment.EndOffset);
            bool touched = e.Change.Offset < reach;

            _refreshing = new RefreshPlace(KeepsToEnd: false, ScrollsToEnd: false, touched, HeldCaret: touched ? null : caret);

            return;
        }

        bool keepsToEnd = CaretIsOnLastLine();

        _refreshing = new RefreshPlace(
            keepsToEnd,
            ScrollsToEnd: keepsToEnd && EndIsInView(),
            IsTouched: keepsToEnd || (e.Change.Offset <= caret),
            HeldCaret: null);
    }

    private void OnDocumentRefreshed(object? sender, DiskRefreshEventArgs e)
    {
        if ((_refreshing is not { } place) || !Shows(sender))
        {
            return;
        }

        _refreshing = null;

        if (place.KeepsToEnd)
        {
            Editor.CaretOffset = Editor.Document.TextLength;
        }
        else if (place.HeldCaret is { } held)
        {
            // Text put in right at the caret takes it along, unless a selection ends there: one just started on the
            // last, empty line would stretch over every line written.
            Editor.CaretOffset = held;
        }

        if (place.IsTouched)
        {
            _vim?.AfterDiskRefresh();
        }

        RecordKeepsToEnd();

        if (!place.ScrollsToEnd)
        {
            return;
        }

        // Posted: until the view has measured the new text, it can scroll no further than the old one reached. Asked
        // again by then, for a key pressed in between that took the caret away or started a selection.
        Dispatcher.UIThread.Post(
            () =>
            {
                if (Shows(sender) && !IsSelecting && CaretIsOnLastLine())
                {
                    Editor.TextArea.Caret.BringCaretToView();
                }
            },
            DispatcherPriority.Background);
    }

    private bool Shows(object? document)
        => (document is DocumentViewModel { Document: { } text }) && ReferenceEquals(text, Editor.Document);

    // A visual mode counts even with nothing highlighted, as on an empty line: what is under way is a selection.
    private bool IsSelecting
        => !Editor.TextArea.Selection.IsEmpty || (_vim?.Mode is VimMode.Visual or VimMode.VisualLine);

    private bool CaretIsOnLastLine()
        => (Editor.Document is { } document) && (Editor.TextArea.Caret.Line >= document.LineCount);

    // The last line on screen, give or take half of it: bringing the caret into view stops at the caret's own bottom, a
    // few pixels above the line's. Measured against the text's own height, not the scroll extent: that one goes on past
    // the end, until the last line is at the top.
    private bool EndIsInView()
    {
        AvaloniaEdit.Rendering.TextView view = Editor.TextArea.TextView;

        return (_scroll is null) || ((view.VerticalOffset + _scroll.Viewport.Height) >= (view.DocumentHeight - (view.DefaultLineHeight / 2)));
    }

    private void RecordKeepsToEnd()
    {
        if (ShowsCurrentTab)
        {
            _current!.KeepsToEnd = CaretIsOnLastLine();
        }
    }

    private void ApplyLanguage()
        => _appearance?.SetLanguage(_indented?.Language ?? Services.LanguageInfo.PlainText);

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if ((e.PropertyName == nameof(DocumentViewModel.Indentation)) && (sender is DocumentViewModel document))
        {
            ApplyIndentation(document);
        }
        else if (e.PropertyName == nameof(DocumentViewModel.Language))
        {
            ApplyLanguage();
        }
    }

    // A ':set' changed the indentation. It is the buffer's: written there, every pane showing the buffer,
    // the Tab key, the Tools menu and the status bar follow — and the engine is seeded back from it.
    private void OnVimOptionsChanged(VimOptions options)
    {
        if (_indented is { IsHex: false } document)
        {
            document.Indentation = options.ExpandTab
                ? Indentation.Spaces(options.ShiftWidth)
                : Indentation.Tabs(options.ShiftWidth);
        }
    }

    private void ApplyIndentation(DocumentViewModel document)
    {
        Editor.Options.ConvertTabsToSpaces = !document.Indentation.UseTabs;
        Editor.Options.IndentationSize = document.Indentation.Size;

        // Re-seeds Vim's shiftwidth and expandtab from the options just set, so '>>' indents as Tab does.
        _vim?.Refresh();
    }

    // Vim being switched on or off has to reach the engine's key handlers; the session is where the
    // setting announces it.
    private void FollowSession(IVimSession? session)
    {
        if (ReferenceEquals(_session, session))
        {
            return;
        }

        if (_session is not null)
        {
            _session.Changed -= OnSessionChanged;
        }

        _session = session;

        if (_session is not null)
        {
            _session.Changed += OnSessionChanged;
        }

        _vim?.Refresh();
    }

    private void OnSessionChanged(object? sender, EventArgs e) => _vim?.Refresh();

    // The pane that takes the keyboard puts its own mode back on the status bar: the chip was showing
    // the mode of the pane that had it before.
    private void OnPanePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if ((e.PropertyName == nameof(EditorPaneViewModel.IsActive)) && (_pane is { IsActive: true }))
        {
            _vim?.Announce();
        }
    }

    private void OnCaretPositionChanged(object? sender, EventArgs e)
    {
        if (!ShowsCurrentTab)
        {
            return;
        }

        _current!.CaretOffset = Editor.CaretOffset;
        _current.CaretLine = Editor.TextArea.Caret.Line;
        _current.CaretColumn = Editor.TextArea.Caret.Column;
        RecordKeepsToEnd();

        ReportCaretToMinimap();
    }

    // A scroll, and each layout of the lines on screen: a wrapped line that has just been measured can put another line at
    // the top without a scroll.
    private void OnTextViewMoved(object? sender, EventArgs e)
    {
        AvaloniaEdit.Rendering.TextView view = Editor.TextArea.TextView;

        if (!ShowsCurrentTab || _isRestoringScroll || !ReferenceEquals(view.Document, Editor.Document))
        {
            return;
        }

        // The text view's own offset: when the caret is what moved the view, the editor's still says where it was before.
        Vector offset = view.ScrollOffset;
        int line = view.GetDocumentLineByVisualTop(offset.Y).LineNumber;

        _current!.VerticalScrollOffset = offset.Y;
        _current.HorizontalScrollOffset = offset.X;
        _current.TopLine = line;
        _current.TopLineOffset = Math.Max(0, offset.Y - view.GetVisualTopByDocumentLine(line));
    }

    // Both handlers also fire during a swap, while the control already shows the incoming text but
    // _current still names the outgoing tab: recording then would overwrite the outgoing tab's place
    // with the incoming document's.
    private bool ShowsCurrentTab
        => (_current is not null) && ReferenceEquals(_current.Document.Document, Editor.Document);

    /// <summary>
    /// Where the view stood when its file's new text arrived, and so what it does once the text is in.
    /// </summary>
    /// <param name="KeepsToEnd">Whether the caret goes to the end of the new text.</param>
    /// <param name="ScrollsToEnd">Whether the view goes there with it.</param>
    /// <param name="IsTouched">Whether the caret or the selection stands on text that changed, or is moved.</param>
    /// <param name="HeldCaret">Where the caret has to be found again, for a selection the change lies after.</param>
    private readonly record struct RefreshPlace(bool KeepsToEnd, bool ScrollsToEnd, bool IsTouched, int? HeldCaret);
}
