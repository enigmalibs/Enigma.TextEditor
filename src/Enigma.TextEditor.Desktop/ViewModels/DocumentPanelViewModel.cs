using System;
using System.ComponentModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.TextEditor.Desktop.Extensions;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// A view of the active document that is worked out from its text, and follows it as it changes.
/// </summary>
/// <typeparam name="TResult">What is worked out.</typeparam>
/// <remarks>
/// <para>
/// The work runs on the thread pool, over a snapshot of the text, so typing never waits for it. A change is picked up
/// <see cref="RefreshMilliseconds"/> after it came, with all those that came meanwhile, and never while the work of an
/// earlier one is still running. Another document is shown at once.
/// </para>
/// <para>
/// Nothing is worked out while the view is not shown. A result that is no longer wanted — the document is another one,
/// or the view was put away — is dropped.
/// </para>
/// <para>
/// UI thread only, but for the work itself.
/// </para>
/// </remarks>
public abstract class DocumentPanelViewModel<TResult> : ObservableObject
{
    /// <summary>
    /// How long after a change the view follows it, in milliseconds.
    /// </summary>
    internal const int RefreshMilliseconds = 200;

    private readonly TimeProvider _time;

    // Moves on whenever what is being worked out stops being what should be shown.
    private int _generation;
    private bool _working;
    private bool _changedMeanwhile;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentPanelViewModel{TResult}"/> class.
    /// </summary>
    /// <param name="time">The clock a change is waited for on.</param>
    protected DocumentPanelViewModel(TimeProvider time)
        => _time = time ?? throw new ArgumentNullException(nameof(time));

    /// <summary>
    /// Gets the document shown, or <see langword="null"/> when there is none.
    /// </summary>
    public DocumentViewModel? Document { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the view is on screen, and so follows the document.
    /// </summary>
    public bool IsShown { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets what is said in the view's place when it has nothing to show, or <see langword="null"/> when it has.
    /// </summary>
    public string? Message { get; protected set => SetProperty(ref field, value); }

    /// <summary>
    /// Goes over to another document.
    /// </summary>
    /// <param name="document">The document, or <see langword="null"/> for none.</param>
    public void Follow(DocumentViewModel? document)
    {
        if (ReferenceEquals(document, Document))
        {
            return;
        }

        if (Document is { } left)
        {
            left.PropertyChanged -= OnDocumentPropertyChanged;
            left.Document.TextChanged -= OnTextChanged;
        }

        Document = document;

        if (document is not null)
        {
            document.PropertyChanged += OnDocumentPropertyChanged;
            document.Document.TextChanged += OnTextChanged;
        }

        Forget();
        Restart();
    }

    /// <summary>
    /// Puts the view on screen: it shows the document as it is now.
    /// </summary>
    public void Show()
    {
        if (!IsShown)
        {
            IsShown = true;
            Restart();
        }
    }

    /// <summary>
    /// Takes the view off screen, keeping what it shows for when it comes back.
    /// </summary>
    public void Hide()
    {
        IsShown = false;
        Restart();
    }

    /// <summary>
    /// Takes the view off screen and forgets what it showed.
    /// </summary>
    public void Close()
    {
        Hide();
        Forget();
    }

    /// <summary>
    /// Says why the view has nothing to show for a document, whatever its text.
    /// </summary>
    /// <param name="document">The document, or <see langword="null"/> for none.</param>
    /// <returns>A sentence for the user, or <see langword="null"/> when the document can be shown.</returns>
    protected abstract string? RefusalOf(DocumentViewModel? document);

    /// <summary>
    /// Whether what is shown depends on a property of the document, besides its text.
    /// </summary>
    /// <param name="propertyName">The property that changed.</param>
    /// <returns>Whether it does.</returns>
    protected abstract bool DependsOn(string? propertyName);

    /// <summary>
    /// Takes from a document what the work needs.
    /// </summary>
    /// <param name="document">The document, one not refused.</param>
    /// <returns>The work, which is run on the thread pool.</returns>
    protected abstract Func<Task<TResult>> Prepare(DocumentViewModel document);

    /// <summary>
    /// Shows what was worked out.
    /// </summary>
    /// <param name="result">The result.</param>
    protected abstract void Apply(TResult result);

    /// <summary>
    /// Lets go of what is shown.
    /// </summary>
    protected abstract void Clear();

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (DependsOn(e.PropertyName))
        {
            Restart();
        }
    }

    private void OnTextChanged(object? sender, EventArgs e)
    {
        if (!IsShown || (RefusalOf(Document) is not null))
        {
            return;
        }

        if (_working)
        {
            _changedMeanwhile = true;
            return;
        }

        FollowAsync(Document!, _generation, atOnce: false).Forget();
    }

    private void Forget()
    {
        Clear();
        Message = null;
    }

    private void Restart()
    {
        _generation++;
        _working = false;
        _changedMeanwhile = false;

        if (!IsShown)
        {
            return;
        }

        if (RefusalOf(Document) is { } refusal)
        {
            Clear();
            Message = refusal;
            return;
        }

        FollowAsync(Document!, _generation, atOnce: true).Forget();
    }

    private async Task FollowAsync(DocumentViewModel document, int generation, bool atOnce)
    {
        _working = true;

        try
        {
            do
            {
                if (!atOnce)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(RefreshMilliseconds), _time);

                    if (generation != _generation)
                    {
                        return;
                    }
                }

                atOnce = false;
                _changedMeanwhile = false;

                TResult result = await Task.Run(Prepare(document));

                if (generation != _generation)
                {
                    return;
                }

                Apply(result);
            }
            while (_changedMeanwhile);
        }
        finally
        {
            // A later generation does its own counting. This one, failed or done, leaves the way free for the next change.
            if (generation == _generation)
            {
                _working = false;
            }
        }
    }
}
