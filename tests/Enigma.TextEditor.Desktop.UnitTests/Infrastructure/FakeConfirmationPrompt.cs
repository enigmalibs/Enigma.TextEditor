using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.TextEditor.Desktop.Services;

namespace Enigma.TextEditor.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Answers confirmations from a script; an unscripted question is declined, the answer that loses
/// nothing.
/// </summary>
internal sealed class FakeConfirmationPrompt : IConfirmationPrompt
{
    public Queue<bool> Answers { get; } = new();

    public List<string> Asked { get; } = [];

    /// <summary>
    /// Gets or sets what happens while the question is up, before it is answered.
    /// </summary>
    public Func<Task>? WhileAsked { get; set; }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        Asked.Add(title);

        if (WhileAsked is { } meanwhile)
        {
            await meanwhile();
        }

        return Answers.Count > 0 && Answers.Dequeue();
    }
}
