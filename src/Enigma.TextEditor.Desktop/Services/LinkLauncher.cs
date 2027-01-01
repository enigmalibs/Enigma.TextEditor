using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// The <see cref="ILinkLauncher"/> that asks the operating system.
/// </summary>
/// <param name="logger">Where a failure is logged.</param>
/// <remarks>
/// The address is handed over as one argument, through no command line: on Linux to <c>xdg-open</c>, on macOS to
/// <c>open</c>, on Windows to the shell's own open.
/// </remarks>
public sealed class LinkLauncher(ILogger<LinkLauncher> logger) : ILinkLauncher
{
    /// <inheritdoc />
    public Task<bool> OpenAsync(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);

        // Starting a process can take a while, and a browser that is not running yet longer.
        return Task.Run(() => Open(address));
    }

    private bool Open(Uri address)
    {
        try
        {
            using Process? process = Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });

            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or FileNotFoundException or InvalidOperationException or PlatformNotSupportedException)
        {
            // Not the address: what a document links to is the user's own business.
            logger.LogWarning(exception, "The system could not open a link of the {Scheme} scheme", address.Scheme);

            return false;
        }
    }
}
