using System;
using Avalonia.Controls;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// The checkbox of a task in the Markdown preview. It knows where in its block the task's marker is.
/// </summary>
/// <param name="distance">How far into the block the marker starts, in characters.</param>
internal sealed class MarkdownTaskBox(int distance) : CheckBox
{
    /// <summary>
    /// Gets how far into the block the marker starts, in characters.
    /// </summary>
    public int Distance { get; } = distance;

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(CheckBox);
}
