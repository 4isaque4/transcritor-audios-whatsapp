using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.Windows.Tests;

public sealed class TemporaryWorkspaceTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WhatsAppAudioTranscriber.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task DisposeAsync_Removes_The_Whole_Job_Directory()
    {
        var sut = await TemporaryWorkspace.CreateAsync(root, CancellationToken.None);
        await File.WriteAllTextAsync(sut.NewPath(".ogg"), "audio");

        await sut.DisposeAsync();

        Assert.False(Directory.Exists(sut.Root));
    }

    [Fact]
    public async Task NewPath_Uses_Unique_Random_Names_Inside_The_Job()
    {
        await using var sut = await TemporaryWorkspace.CreateAsync(root, CancellationToken.None);

        var first = sut.NewPath(".wav");
        var second = sut.NewPath(".wav");

        Assert.NotEqual(first, second);
        Assert.Equal(sut.Root, Path.GetDirectoryName(first));
        Assert.Equal(".wav", Path.GetExtension(first));
    }

    [Fact]
    public async Task CleanupStaleJobsAsync_Removes_Only_Jobs_Older_Than_One_Hour()
    {
        var jobsRoot = Path.Combine(root, "Temp");
        var stale = Directory.CreateDirectory(Path.Combine(jobsRoot, "stale")).FullName;
        var current = Directory.CreateDirectory(Path.Combine(jobsRoot, "current")).FullName;
        Directory.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-2));

        await TemporaryWorkspace.CleanupStaleJobsAsync(jobsRoot, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.False(Directory.Exists(stale));
        Assert.True(Directory.Exists(current));
    }

    [Fact]
    public async Task NewPath_Rejects_Extension_Without_Dot()
    {
        await using var sut = await TemporaryWorkspace.CreateAsync(root, CancellationToken.None);

        Assert.Throws<ArgumentException>(() => sut.NewPath("wav"));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }
}
