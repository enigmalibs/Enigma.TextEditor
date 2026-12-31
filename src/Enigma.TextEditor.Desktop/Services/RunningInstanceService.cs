using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.TextEditor.Core.Instances;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.TextEditor.Desktop.Services;

/// <summary>
/// Runs this instance's <see cref="RunningInstance"/> for as long as the host runs.
/// </summary>
/// <remarks>
/// Hosted, so that the host stops it before anything is disposed: no launch hands files to a window that is going. The
/// host starts before there is a window, and until one has called <see cref="HandFilesTo"/> a launch is told that its
/// files were not taken, and opens them in an instance of its own.
/// </remarks>
public sealed class RunningInstanceService : IHostedService
{
    private readonly string _pointerFile;
    private readonly InstanceEndpoint _endpoint;
    private readonly ILogger<RunningInstance> _logger;
    private RunningInstance? _instance;
    private volatile Func<IReadOnlyList<string>, bool>? _onFiles;

    /// <summary>
    /// Initializes a new instance of the <see cref="RunningInstanceService"/> class.
    /// </summary>
    /// <param name="pointerFile">The file naming the instance used last.</param>
    /// <param name="endpoint">This instance's pipe and process.</param>
    /// <param name="logger">Where requests and failures are logged.</param>
    public RunningInstanceService(string pointerFile, InstanceEndpoint endpoint, ILogger<RunningInstance> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pointerFile);

        _pointerFile = pointerFile;
        _endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Says where files handed over by another launch go, now that there is a window to open them in.
    /// </summary>
    /// <param name="onFiles">
    /// Takes the files, as full paths, on a background thread; returns whether it took them.
    /// </param>
    public void HandFilesTo(Func<IReadOnlyList<string>, bool> onFiles)
        => _onFiles = onFiles ?? throw new ArgumentNullException(nameof(onFiles));

    /// <summary>
    /// Names this instance as the one in use, off the calling thread: its window has just been activated.
    /// </summary>
    /// <returns>A task that completes once that is written, or has failed and been logged; at once when not running.</returns>
    public Task MarkActiveAsync() => _instance?.MarkActiveAsync() ?? Task.CompletedTask;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _instance = RunningInstance.Start(_pointerFile, _endpoint, files => _onFiles?.Invoke(files) ?? false, _logger);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _instance, null) is { } instance)
        {
            // Without the caller's context, which can be a UI thread blocked on the end of this.
            await instance.DisposeAsync().ConfigureAwait(false);
        }
    }
}
