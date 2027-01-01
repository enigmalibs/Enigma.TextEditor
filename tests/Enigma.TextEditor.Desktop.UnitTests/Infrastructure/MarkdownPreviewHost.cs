using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Core.Markdown;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The Markdown preview alone in a window, over an untitled document.
/// </summary>
internal sealed class MarkdownPreviewHost : IDisposable
{
    private readonly EditorHarness _harness = new();

    private MarkdownPreviewHost(string text, double width, double height, string? path)
    {
        Document = new DocumentViewModel(path, path is null ? "Untitled-1" : Path.GetFileName(path), new DocumentContent(text, TextFileFormat.Default), Indentation.Default);
        Preview = new MarkdownPreviewViewModel(_harness.Preferences, _harness.Links, _harness.StatusLine, _harness.Clock);
        View = new MarkdownPreviewView { DataContext = Preview };
        Window = new Window { Width = width, Height = height, Content = View };
    }

    public EditorPreferences Preferences => _harness.Preferences;

    public FakeLinkLauncher Links => _harness.Links;

    public string? Status => _harness.StatusLine.Current;

    public DocumentViewModel Document { get; }

    public MarkdownPreviewViewModel Preview { get; }

    public MarkdownPreviewView View { get; }

    public Window Window { get; }

    /// <summary>
    /// Shows a text, and waits until its blocks are on screen.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <param name="path">The file the text is said to be in; untitled when omitted.</param>
    public static async Task<MarkdownPreviewHost> ShowAsync(string text, double width = 600, double height = 800, string? path = null)
    {
        MarkdownPreviewHost host = new(text, width, height, path);
        host.Window.Show();
        host.Preview.Show();
        host.Preview.Follow(host.Document);
        await UiWait.UntilAsync(() => (host.Preview.Blocks.Count > 0) || (host.Preview.Message is not null), "the text was parsed");
        await UiWait.SettleAsync();

        return host;
    }

    /// <summary>
    /// Changes the text and lets the preview follow.
    /// </summary>
    public Task EditAsync(int offset, int length, string text)
    {
        Document.Document.Replace(offset, length, text);

        return FollowAsync();
    }

    /// <summary>
    /// Lets the preview follow a change of the text that has just been made, and is not followed yet.
    /// </summary>
    public async Task FollowAsync()
    {
        MarkdownBlock[] before = [.. Preview.Blocks.Select(block => block.Block)];
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(MarkdownPreviewViewModel.RefreshMilliseconds));
        await UiWait.UntilAsync(() => !Preview.Blocks.Select(block => block.Block).SequenceEqual(before), "the preview followed the edit");
        await UiWait.SettleAsync();
    }

    public IReadOnlyList<T> All<T>(string? styleClass = null)
        where T : Control
        => [.. View.GetVisualDescendants().OfType<T>().Where(control => (styleClass is null) || control.Classes.Contains(styleClass))];

    /// <summary>
    /// The text blocks on screen, top to bottom, as they read.
    /// </summary>
    public IReadOnlyList<string> Texts() => [.. All<SelectableTextBlock>().Select(TextOf)];

    public static string TextOf(SelectableTextBlock block)
        => block.Inlines is { Count: > 0 } inlines ? string.Concat(inlines.OfType<Run>().Select(run => run.Text)) : block.Text ?? string.Empty;

    public void Dispose()
    {
        Preview.Close();
        Preview.Follow(null);
        Window.Close();
        _harness.Dispose();
    }
}
