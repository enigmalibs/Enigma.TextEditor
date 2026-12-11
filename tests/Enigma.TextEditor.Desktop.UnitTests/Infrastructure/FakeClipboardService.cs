using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A clipboard that records what it is given — without touching the developer's own — or refuses it, as a clipboard
/// another program holds open would.
/// </summary>
internal sealed class FakeClipboardService : IClipboardService
{
    /// <summary>
    /// Gets or sets what the next copy throws; none, it works.
    /// </summary>
    public Exception? Throws { get; set; }

    /// <summary>
    /// Gets every text copied, in order.
    /// </summary>
    public List<string> Texts { get; } = [];

    /// <summary>
    /// Gets the last text copied, or <see langword="null"/> for none.
    /// </summary>
    public string? Text => Texts.Count == 0 ? null : Texts[^1];

    public Task SetTextAsync(string text)
    {
        if (Throws is { } failure)
        {
            return Task.FromException(failure);
        }

        Texts.Add(text);

        return Task.CompletedTask;
    }
}
