using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// The bytes the hex panel shows: the file's while nothing is unsaved, and exactly what a save would write otherwise.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class HexPanelViewModelTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void AFile_IsShownAsItIs_ThenAsASaveWouldWriteIt_ThenAsItWasWritten()
        => fixture.RunAsync(async () =>
        {
            // Both kinds of line endings, which the text alone would not tell.
            byte[] bytes = Encoding.UTF8.GetBytes("one\r\ntwo\r\nthree\nfour é");
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", bytes);
            DocumentViewModel document = (await harness.Workspace.OpenAsync(path))!.Document;
            HexPanelViewModel panel = Show(harness, document);
            await UiWait.UntilAsync(() => Shown(panel).SequenceEqual(bytes), "the file was shown");
            Assert.Equal($"On disk, {bytes.Length} bytes", panel.Caption);
            Assert.Null(panel.Message);

            document.Document.Insert(0, "zero\n");
            await FollowAsync(harness, panel, "Not saved yet");
            Assert.Equal(DocumentFile.Encode(document.Document.Text, document.Format), Shown(panel));
            Assert.Equal("zero\r\none\r\n", Encoding.UTF8.GetString(Shown(panel))[..11]);

            await harness.Workspace.SaveAsync(document);
            await FollowAsync(harness, panel, "On disk");
            Assert.Equal(File.ReadAllBytes(path), Shown(panel));

            // Typed and taken back: the file's again.
            document.Document.Insert(0, "x");
            await FollowAsync(harness, panel, "Not saved yet");
            document.Document.UndoStack.Undo();
            await FollowAsync(harness, panel, "On disk");
            Assert.Equal(File.ReadAllBytes(path), Shown(panel));
        });

    [Fact]
    public void AnUntitledDocument_IsShownAsItWouldBeSaved()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            harness.Workspace.NewDocument();
            DocumentViewModel document = harness.Workspace.ActiveTab!.Document;
            HexPanelViewModel panel = Show(harness, document);
            await UiWait.UntilAsync(() => panel.Message is not null, "the empty document was seen");
            Assert.Equal("This document is empty: it has no bytes.", panel.Message);

            document.Document.Text = "a\nb";
            await FollowAsync(harness, panel, "Not saved yet");

            // The empty document had that caption already: the message is what tells the new bytes from it.
            await UiWait.UntilAsync(() => panel.Message is null, "the bytes of the text took the message's place");
            Assert.Equal(DocumentFile.Encode("a\nb", document.Format), Shown(panel));

            string path = harness.Folder.PathOf("saved.txt");
            harness.Prompts.SavePaths.Enqueue(path);
            await harness.Workspace.SaveAsync(document);
            await FollowAsync(harness, panel, "On disk");
            Assert.Equal(File.ReadAllBytes(path), Shown(panel));
        });

    [Fact]
    public void EveryEncoding_AndLineEnding_IsFollowed()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            harness.Workspace.NewDocument();
            DocumentViewModel document = harness.Workspace.ActiveTab!.Document;
            document.Document.Text = "a\nb";
            HexPanelViewModel panel = Show(harness, document);

            foreach (TextEncoding encoding in TextEncodings.All)
            {
                foreach (LineEndingStyle style in Enum.GetValues<LineEndingStyle>())
                {
                    document.ChangeEncoding(encoding);
                    document.ChangeLineEndings(style);
                    byte[] expected = DocumentFile.Encode("a\nb", document.Format);
                    await UiWait.UntilAsync(() => Shown(panel).SequenceEqual(expected), $"{encoding.Label} with {style} was shown");
                }
            }
        });

    [Fact]
    public void ACharacterTheEncodingLacks_IsSaid_AndThePlaceIsKept()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            harness.Workspace.NewDocument();
            DocumentViewModel document = harness.Workspace.ActiveTab!.Document;
            document.Document.Text = new string('a', 100);
            document.ChangeEncoding(TextEncodings.All.Single(encoding => encoding.Label == "ISO-8859-1"));
            HexPanelViewModel panel = Show(harness, document);
            await UiWait.UntilAsync(() => Shown(panel).Length == 100);
            panel.Hex.Row = 3;
            panel.Hex.Selection = HexSelection.At(50, HexColumn.Hex);

            document.Document.Insert(0, "€");
            harness.Clock.Advance(TimeSpan.FromMilliseconds(HexPanelViewModel.RefreshMilliseconds));
            await UiWait.UntilAsync(() => panel.Message is not null, "the character was refused");
            Assert.StartsWith("'€' on line 1, column 1", panel.Message, StringComparison.Ordinal);
            Assert.Empty(panel.Caption);

            document.Document.Remove(0, 1);
            harness.Clock.Advance(TimeSpan.FromMilliseconds(HexPanelViewModel.RefreshMilliseconds));
            await UiWait.UntilAsync(() => panel.Message is null, "the bytes were back");
            Assert.Equal(3, panel.Hex.Row);
            Assert.Equal(HexSelection.At(50, HexColumn.Hex), panel.Hex.Selection);
        });

    [Fact]
    public void AnotherProgramsChange_IsFollowed_AndAFileGoneIsSaid()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            string path = harness.Folder.Write("a.txt", "one\ntwo\n");
            DocumentViewModel document = (await harness.Workspace.OpenAsync(path))!.Document;
            HexPanelViewModel panel = Show(harness, document);
            await UiWait.UntilAsync(() => Shown(panel).Length == 8);

            // The text stays the same, and the bytes do not.
            byte[] bytes = Encoding.UTF8.GetBytes("one\r\ntwo\r\n");
            File.WriteAllBytes(path, bytes);
            document.ApplyDiskChange(await DocumentFile.ReadAsync(path, cancellationToken: TestContext.Current.CancellationToken), default);
            await UiWait.UntilAsync(() => Shown(panel).SequenceEqual(bytes), "the new bytes were shown");

            File.Delete(path);
            panel.Close();
            panel.Show();
            await UiWait.UntilAsync(() => panel.Message is not null, "the file was missed");
            Assert.Equal("The file could not be read. It is not there any more.", panel.Message);
        });

    [Fact]
    public void AFileStillToCome_IsShownAsItWouldBeSaved()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            DocumentViewModel document = new(harness.Folder.PathOf("new.txt"), "Untitled-1", new DocumentContent(string.Empty, TextFileFormat.Default), Indentation.Default);
            HexPanelViewModel panel = Show(harness, document);

            await UiWait.UntilAsync(() => panel.Message is not null, "the document was seen");
            Assert.Equal("This document is empty: it has no bytes.", panel.Message);
        });

    [Fact]
    public void AHexTab_IsRefused()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            DocumentViewModel document = (await harness.Workspace.OpenHexAsync(harness.Folder.Write("a.bin", [1, 2, 3])))!.Document;
            HexPanelViewModel panel = Show(harness, document);

            Assert.False(HexPanelViewModel.CanShow(document));
            Assert.Equal("This tab already shows the bytes of its file.", panel.Message);
            panel.Follow(null);
            Assert.Equal("No document is open.", panel.Message);
        });

    private static HexPanelViewModel Show(EditorHarness harness, DocumentViewModel document)
    {
        HexPanelViewModel panel = new(harness.Preferences, harness.Clock);
        panel.Follow(document);
        panel.Show();

        return panel;
    }

    private static byte[] Shown(HexPanelViewModel panel)
        => panel.Hex.Document is { } hex ? hex.Read(0, (int)hex.Length) : [];

    private static async Task FollowAsync(EditorHarness harness, HexPanelViewModel panel, string caption)
    {
        harness.Clock.Advance(TimeSpan.FromMilliseconds(HexPanelViewModel.RefreshMilliseconds));
        await UiWait.UntilAsync(() => panel.Caption.StartsWith(caption, StringComparison.Ordinal), $"the bytes were '{caption}'");
    }
}
