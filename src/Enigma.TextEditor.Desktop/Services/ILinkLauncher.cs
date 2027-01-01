using System;
using System.Threading.Tasks;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Opens an address in the program the system has for it: the browser, or the mail program.
/// </summary>
public interface ILinkLauncher
{
    /// <summary>
    /// Opens an address.
    /// </summary>
    /// <param name="address">The address, whose scheme the caller has made sure of.</param>
    /// <returns>Whether the system had something to open it with.</returns>
    Task<bool> OpenAsync(Uri address);
}
