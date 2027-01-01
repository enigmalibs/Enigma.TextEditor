using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.VisualTree;
using Enigma.TextEditor.Core.Documents;
using Enigma.TextEditor.Desktop.ViewModels;
using Enigma.TextEditor.Desktop.Views;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The Markdown preview alone in a window, over an untitled document.
/// </summary>
internal sealed class MarkdownPreviewHost : IDisposable
{
    private readonly EditorHarness _harness = new();

    private MarkdownPreviewHost(string text, double width, double height)
    {
        Document = new DocumentViewModel(null, "Untitled-1", new DocumentContent(text, TextFileFormat.Default), Indentation.Default);
        Preview = new MarkdownPreviewViewModel(_harness.Preferences, _harness.Clock);
        View = new MarkdownPreviewView { DataContext = Preview };
        Window = new Window { Width = width, Height = height, Content = View };
    }

    public EditorPreferences Preferences => _harness.Preferences;

    public DocumentViewModel Document { get; }

    public MarkdownPreviewViewModel Preview { get; }

    public MarkdownPreviewView View { get; }

    public Window Window { get; }

    /// <summary>
    /// Shows a text, and waits until its blocks are on screen.
    /// </summary>
    public static async Task<MarkdownPreviewHost> ShowAsync(string text, double width = 600, double height = 800)
    {
        MarkdownPreviewHost host = new(text, width, height);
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
    public async Task EditAsync(int offset, int length, string text)
    {
        object before = Preview.Blocks.ToArray();
        Document.Document.Replace(offset, length, text);
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(MarkdownPreviewViewModel.RefreshMilliseconds));
        await UiWait.UntilAsync(() => !Preview.Blocks.SequenceEqual((IEnumerable<MarkdownBlockViewModel>)before), "the preview followed the edit");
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
