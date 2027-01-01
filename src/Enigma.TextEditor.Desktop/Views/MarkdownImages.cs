using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using SkiaSharp;

namespace Enigma.TextEditor.Desktop.Views;

/// <summary>
/// Reads the images of the Markdown preview from the disk, and keeps the last ones.
/// </summary>
/// <remarks>
/// <para>
/// Called on the UI thread, which never waits for the disk. An image is read again when its file changed.
/// </para>
/// <para>
/// A text can come from anywhere, and a small file can hold a picture of billions of pixels: the size is read before the
/// picture is, and what is kept is no wider than a panel gets.
/// </para>
/// </remarks>
internal sealed class MarkdownImages
{
    private const long MaximumFileLength = 32 * 1024 * 1024;
    private const int MaximumSide = 16_384;
    private const long MaximumPixels = 64_000_000;

    // Wider than this, a picture is scaled down as it is read.
    private const int MaximumWidth = 1_600;

    // What is kept in all: 64 MB of pixels.
    private const long MaximumKeptPixels = 16_000_000;

    // The most recent last.
    private readonly List<Entry> _kept = [];

    // Two pictures at a time: reading one can take a lot of memory for a moment.
    private readonly SemaphoreSlim _gate = new(2);

    /// <summary>
    /// The image a file held when it was last read.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The image, or <see langword="null"/> when the file has not been read, or holds none.</returns>
    public Bitmap? Find(string path) => EntryOf(path)?.Image;

    /// <summary>
    /// Reads the image in a file, unless it is the one already kept.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The image, or <see langword="null"/> when there is none that can be shown.</returns>
    public async Task<Bitmap?> LoadAsync(string path)
    {
        await _gate.WaitAsync();

        try
        {
            Entry? known = EntryOf(path);
            Entry entry = await Task.Run(() => Read(path, known));

            _kept.RemoveAll(kept => kept.Path == path);
            _kept.Add(entry);

            while ((_kept.Count > 1) && (_kept.Sum(kept => kept.Pixels) > MaximumKeptPixels))
            {
                // Not disposed: it can still be on screen.
                _kept.RemoveAt(0);
            }

            return entry.Image;
        }
        finally
        {
            _gate.Release();
        }
    }

    private Entry? EntryOf(string path) => _kept.Find(kept => kept.Path == path);

    private static Entry Read(string path, Entry? known)
    {
        try
        {
            FileInfo file = new(path);

            // A device or a pipe says it is empty, and would never end.
            if (!file.Exists || (file.Length is 0 or > MaximumFileLength))
            {
                return new Entry(path, default, 0, null);
            }

            if ((known is not null) && (known.Written == file.LastWriteTimeUtc) && (known.Length == file.Length))
            {
                return known;
            }

            return new Entry(path, file.LastWriteTimeUtc, file.Length, Decode(Bytes(file)));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return new Entry(path, default, 0, null);
        }
    }

    // No more than the length it had, should it be growing.
    private static byte[] Bytes(FileInfo file)
    {
        using FileStream stream = new(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        byte[] bytes = new byte[file.Length];
        int read = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);

        return read == bytes.Length ? bytes : bytes[..read];
    }

    private static Bitmap? Decode(byte[] bytes)
    {
        using SKData data = SKData.CreateCopy(bytes);
        using SKCodec? codec = SKCodec.Create(data);

        if (codec is null)
        {
            return null;
        }

        SKImageInfo size = codec.Info;

        if ((size.Width is <= 0 or > MaximumSide) || (size.Height is <= 0 or > MaximumSide) || (((long)size.Width * size.Height) > MaximumPixels))
        {
            return null;
        }

        try
        {
            using MemoryStream stream = new(bytes);

            return size.Width > MaximumWidth ? Bitmap.DecodeToWidth(stream, MaximumWidth) : new Bitmap(stream);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NullReferenceException)
        {
            // How the decoder says that the rest of the picture is not what its start announced.
            return null;
        }
    }

    private sealed record Entry(string Path, DateTime Written, long Length, Bitmap? Image)
    {
        public long Pixels => Image is { } image ? (long)image.PixelSize.Width * image.PixelSize.Height : 0;
    }
}
