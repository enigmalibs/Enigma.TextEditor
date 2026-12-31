using System;
using System.IO;
using Enigma.TextEditor.Desktop.Services;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.Services;

/// <summary>
/// What the user reads when something could not be done with a file.
/// </summary>
public sealed class FileFailureTests
{
    public static TheoryData<Exception, string> Known => new()
    {
        { new FileNotFoundException(null, "/home/me/notes.txt"), "It is not there any more." },
        { new DirectoryNotFoundException("Could not find a part of the path '/home/me/notes.txt'."), "Its folder is not there any more." },
        { new PathTooLongException("The path '/home/me/notes.txt' is too long."), "Its name, or the path to it, is too long." },
        {
            new UnauthorizedAccessException("Access to the path '/home/me/notes.txt' is denied."),
            "Access is denied. Check its permissions, and whether it is read-only."
        },
        { new ObjectDisposedException("Microsoft.Win32.SafeHandles.SafeFileHandle"), "It was closed meanwhile." },
        { new ArgumentException("Null character in path. (Parameter 'path')"), "This is not a valid path." },
        {
            new IOException("No space left on device : '/home/me/notes.txt'", OperatingSystem.IsWindows() ? unchecked((int)0x80070070) : 28),
            "The disk is full. Make some room on it, then try again."
        },
    };

    [Theory]
    [MemberData(nameof(Known), DisableDiscoveryEnumeration = true)]
    public void AKnownFailure_IsSaidInTheEditorsWords(Exception failure, string expected)
        => Assert.Equal(expected, FileFailure.Describe(failure));

    [Theory]
    [InlineData(0x20)]
    [InlineData(0x21)]
    public void AFileAnotherProgramHasLocked_IsNamedAsSuch_WhereTheErrorIsCertain(int error)
    {
        IOException failure = new("The process cannot access the file.", unchecked((int)0x80070000) | error);

        Assert.Equal(
            OperatingSystem.IsWindows()
                ? "Another program has it locked and lets no other program use it. Close it there, then try again."
                : "The process cannot access the file.",
            FileFailure.Describe(failure));
    }

    [Fact]
    public void AnUnknownFailure_KeepsItsOwnMessage()
        => Assert.Equal("The device is not ready.", FileFailure.Describe(new IOException("The device is not ready.")));
}
