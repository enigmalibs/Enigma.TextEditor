using System;
using Enigma.TextEditor.Core.Documents;

namespace Enigma.TextEditor.Desktop.ViewModels;

/// <summary>
/// What a buffer's text takes from its file, for the views that show it.
/// </summary>
/// <param name="change">The run of the text that is replaced.</param>
public sealed class DiskRefreshEventArgs(TextSplice change) : EventArgs
{
    /// <summary>
    /// Gets the run of the text that is replaced, in the text as it was before.
    /// </summary>
    public TextSplice Change { get; } = change;
}
