using System;

namespace Enigma.TextEditor.Core.Documents;

/// <summary>
/// What a file looked like on the disk when it was last looked at: enough to tell that it was written since, without
/// opening it.
/// </summary>
/// <param name="Length">Its size, in bytes.</param>
/// <param name="LastWriteTimeUtc">When it was last written, in UTC.</param>
public readonly record struct FileStamp(long Length, DateTime LastWriteTimeUtc);
