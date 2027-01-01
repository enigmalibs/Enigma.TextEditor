using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Records the addresses it is asked to open, and opens nothing.
/// </summary>
internal sealed class FakeLinkLauncher : ILinkLauncher
{
    /// <summary>
    /// Gets or sets whether the system has something to open an address with.
    /// </summary>
    public bool Answer { get; set; } = true;

    /// <summary>
    /// Gets every address, in order.
    /// </summary>
    public List<string> Opened { get; } = [];

    public Task<bool> OpenAsync(Uri address)
    {
        Opened.Add(address.AbsoluteUri);

        return Task.FromResult(Answer);
    }
}
