using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Hex;
using Enigma.TextEditor.Core.Markdown;
using Enigma.TextEditor.Desktop.UnitTests.Infrastructure;
using Enigma.TextEditor.Desktop.ViewModels;
using Xunit;

namespace Enigma.TextEditor.Desktop.UnitTests.ViewModels;

/// <summary>
/// When the Markdown preview works, what it works on, and what it says when it has nothing to show.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MarkdownPreviewViewModelTests(HeadlessAvaloniaFixture fixture)
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(MarkdownPreviewViewModel.RefreshMilliseconds);

    [Fact]
    public void Nothing_IsParsed_BeforeTheViewIsShown_OrOnceItIsHidden()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel document = Document("one");

            preview.Follow(document);
            await UiWait.SettleAsync();
            Assert.Empty(preview.Blocks);

            preview.Show();
            await UiWait.UntilAsync(() => preview.Blocks.Count == 1);

            preview.Hide();
            document.Document.Insert(0, "zero\n\n");
            harness.Clock.Advance(Interval * 5);
            await UiWait.SettleAsync();

            // What it showed is still there for when it comes back, and then it is brought up to date at once.
            MarkdownBlockViewModel kept = Assert.Single(preview.Blocks);
            preview.Show();
            await UiWait.UntilAsync(() => preview.Blocks.Count == 2);
            Assert.Same(kept, preview.Blocks[1]);
            Assert.Equal(6, kept.Start);
        });

    [Fact]
    public void Typing_IsFollowedOnce_AfterTheInterval()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel document = Document("one\n\ntwo\n\nthree");
            preview.Show();
            preview.Follow(document);
            await UiWait.UntilAsync(() => preview.Blocks.Count == 3);
            MarkdownBlockViewModel[] before = [.. preview.Blocks];
            int changes = 0;
            preview.Blocks.CollectionChanged += (_, _) => Assert.Fail("An edit in a block is no change of the list.");
            before[1].PropertyChanged += (_, _) => changes++;

            foreach (char typed in "abc")
            {
                document.Document.Insert(5, typed.ToString());
            }

            await UiWait.SettleAsync();
            Assert.Equal(0, changes);

            harness.Clock.Advance(Interval);
            await UiWait.UntilAsync(() => changes > 0, "the edit was followed");
            await UiWait.SettleAsync();

            Assert.Equal(1, changes);
            Assert.Equal("cbatwo", preview.Blocks[1].Block.Source);
            Assert.Equal(before, preview.Blocks);
            Assert.Equal(13, preview.Blocks[2].Start);

            // And the next edit is followed in its turn.
            document.Document.Insert(0, "# ");
            harness.Clock.Advance(Interval);
            await UiWait.UntilAsync(() => preview.Blocks[0].Block.Source == "# one");
        });

    [Fact]
    public void AnotherDocument_IsShownAtOnce_AndTheLeftOneIsNotFollowedAnyMore()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel first = Document("first");
            DocumentViewModel second = Document("second\n\nmore");
            preview.Show();
            preview.Follow(first);

            // Before the first one's result is in: it must not land on the second.
            preview.Follow(second);
            await UiWait.UntilAsync(() => preview.Blocks.Count > 0);
            await UiWait.SettleAsync();
            Assert.Equal(["second", "more"], preview.Blocks.Select(block => block.Block.Source));

            first.Document.Insert(0, "changed ");
            harness.Clock.Advance(Interval);
            await UiWait.SettleAsync();
            Assert.Equal(["second", "more"], preview.Blocks.Select(block => block.Block.Source));
        });

    [Fact]
    public void Blocks_AreAddedAndRemoved_WhereTheyAre()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel document = Document("a\n\nb\n\nc\n\nd");
            preview.Show();
            preview.Follow(document);
            await UiWait.UntilAsync(() => preview.Blocks.Count == 4);
            MarkdownBlockViewModel last = preview.Blocks[3];

            await EditAsync(() => document.Document.Replace(3, 6, string.Empty), "a", "d");
            await EditAsync(() => document.Document.Insert(3, "x\n\ny\n\nz\n\n"), "a", "x", "y", "z", "d");
            Assert.Same(last, preview.Blocks[4]);
            Assert.All(preview.Blocks, block => Assert.Equal(block.Block.Source, document.Document.GetText(block.Start, block.Block.Source.Length)));

            async Task EditAsync(Action edit, params string[] expected)
            {
                edit();
                harness.Clock.Advance(Interval);
                await UiWait.UntilAsync(() => preview.Blocks.Select(block => block.Block.Source).SequenceEqual(expected));
            }
        });

    [Fact]
    public void WhatHasNoPreview_SaysWhy()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel code = Document("class A;");
            code.ChooseLanguage(harness.Languages.Find("csharp")!);
            DocumentViewModel hex = new("/a.bin", "Untitled-1", new DocumentContent(string.Empty, TextFileFormat.Default), Indentation.Default, new HexDocument(new MemoryByteSource(new byte[4])));
            preview.Show();
            Assert.Equal("No document is open.", preview.Message);

            preview.Follow(code);
            Assert.Equal("The preview is for Markdown and plain text. This document is C#.", preview.Message);
            Assert.False(MarkdownPreviewViewModel.CanShow(code));

            preview.Follow(hex);
            Assert.Contains("bytes", preview.Message, StringComparison.Ordinal);
            Assert.False(MarkdownPreviewViewModel.CanShow(hex));

            preview.Follow(Document(string.Empty));
            await UiWait.UntilAsync(() => preview.Message == "There is nothing to preview yet.");

            preview.Follow(Document(new string('a', MarkdownText.MaximumLength + 1)));
            await UiWait.UntilAsync(() => preview.Message?.Contains("too long", StringComparison.Ordinal) == true);
            Assert.Empty(preview.Blocks);
        });

    [Fact]
    public void AChangeOfLanguage_IsFollowed()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            DocumentViewModel document = Document("# Head");
            preview.Show();
            preview.Follow(document);
            await UiWait.UntilAsync(() => preview.Blocks.Count == 1);

            document.ChooseLanguage(harness.Languages.Find("json")!);
            Assert.Empty(preview.Blocks);
            Assert.NotNull(preview.Message);

            document.ChooseLanguage(harness.Languages.Find("markdown")!);
            await UiWait.UntilAsync(() => preview.Blocks.Count == 1);
            Assert.Null(preview.Message);
        });

    [Fact]
    public void Closing_ForgetsWhatWasShown()
        => fixture.RunAsync(async () =>
        {
            using EditorHarness harness = new();
            MarkdownPreviewViewModel preview = new(harness.Preferences, harness.Links, harness.StatusLine, harness.Clock);
            preview.Show();
            preview.Follow(Document("text"));
            await UiWait.UntilAsync(() => preview.Blocks.Count == 1);

            preview.Close();
            await UiWait.SettleAsync();

            Assert.False(preview.IsShown);
            Assert.Empty(preview.Blocks);
        });

    private static DocumentViewModel Document(string text)
        => new(null, "Untitled-1", new DocumentContent(text, TextFileFormat.Default), Indentation.Default);
}
