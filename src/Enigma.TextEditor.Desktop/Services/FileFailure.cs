using System;
using System.IO;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Says why something could not be done with a file, in words a user can act on.
/// </summary>
/// <remarks>
/// The framework's own sentences repeat the whole path, which the message around them has already named, and say nothing
/// of what to do. They are kept for what is not known here: an unusual failure is better shown raw than hidden. The
/// exception itself belongs in the log.
/// </remarks>
internal static class FileFailure
{
    // Windows' errors, as the HRESULTs .NET gives the exceptions it throws for them.
    private const int SharingViolation = unchecked((int)0x80070020);
    private const int LockViolation = unchecked((int)0x80070021);
    private const int HandleDiskFull = unchecked((int)0x80070027);
    private const int DiskFull = unchecked((int)0x80070070);

    // Elsewhere the system's error number is kept as it is: ENOSPC, and EDQUOT for a user's own share of the disk.
    private const int NoSpaceLeft = 28;
    private const int LinuxQuotaExceeded = 122;
    private const int MacQuotaExceeded = 69;

    /// <summary>
    /// Describes a failure.
    /// </summary>
    /// <param name="failure">What was caught.</param>
    /// <returns>One or two whole sentences, which do not name the file.</returns>
    public static string Describe(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return failure switch
        {
            FileNotFoundException => "It is not there any more.",
            DirectoryNotFoundException => "Its folder is not there any more.",
            PathTooLongException => "Its name, or the path to it, is too long.",
            UnauthorizedAccessException => "Access is denied. Check its permissions, and whether it is read-only.",
            ObjectDisposedException => "It was closed meanwhile.",
            ArgumentException or NotSupportedException => "This is not a valid path.",
            IOException when IsLockedByAnotherProgram(failure)
                => "Another program has it locked and lets no other program use it. Close it there, then try again.",
            IOException when IsDiskFull(failure) => "The disk is full. Make some room on it, then try again.",
            _ => failure.Message,
        };
    }

    // Elsewhere a lock between programs is advisory, taken only by other .NET programs, and reported with a raw error
    // number that says nothing for certain.
    private static bool IsLockedByAnotherProgram(Exception failure)
        => OperatingSystem.IsWindows() && (failure.HResult is SharingViolation or LockViolation);

    private static bool IsDiskFull(Exception failure)
        => OperatingSystem.IsWindows()
            ? failure.HResult is DiskFull or HandleDiskFull
            : (failure.HResult == NoSpaceLeft)
                || (failure.HResult == (OperatingSystem.IsMacOS() ? MacQuotaExceeded : LinuxQuotaExceeded));
}
