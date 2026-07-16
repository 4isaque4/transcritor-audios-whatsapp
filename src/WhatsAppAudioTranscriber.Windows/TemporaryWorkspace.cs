using System.IO;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class TemporaryWorkspace : ITemporaryWorkspace
{
    private bool disposed;

    private TemporaryWorkspace(string root)
    {
        Root = root;
    }

    public string Root { get; }

    public static Task<TemporaryWorkspace> CreateAsync(string jobsRoot, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Directory.CreateDirectory(jobsRoot);
        var jobRoot = Path.Combine(jobsRoot, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(jobRoot);
        return Task.FromResult(new TemporaryWorkspace(jobRoot));
    }

    public string NewPath(string extension)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (string.IsNullOrWhiteSpace(extension) || !extension.StartsWith('.'))
            throw new ArgumentException("Extension must start with a dot.", nameof(extension));

        return Path.Combine(Root, $"{Guid.NewGuid():N}{extension}");
    }

    public ValueTask DisposeAsync()
    {
        if (disposed) return ValueTask.CompletedTask;
        disposed = true;
        if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        return ValueTask.CompletedTask;
    }

    public static Task CleanupStaleJobsAsync(
        string jobsRoot,
        DateTimeOffset now,
        CancellationToken ct)
    {
        if (!Directory.Exists(jobsRoot)) return Task.CompletedTask;

        var cutoff = now.UtcDateTime.AddHours(-1);
        foreach (var directory in Directory.EnumerateDirectories(jobsRoot))
        {
            ct.ThrowIfCancellationRequested();
            if (Directory.GetLastWriteTimeUtc(directory) < cutoff)
                Directory.Delete(directory, recursive: true);
        }

        return Task.CompletedTask;
    }
}

public sealed class TemporaryWorkspaceFactory(string jobsRoot) : ITemporaryWorkspaceFactory
{
    public async Task<ITemporaryWorkspace> CreateAsync(CancellationToken ct)
        => await TemporaryWorkspace.CreateAsync(jobsRoot, ct);
}
