using System.Security.Cryptography;
using WhatsAppAudioTranscriber.Audio;
using WhatsAppAudioTranscriber.Core;
using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.App.Tests;

public sealed class RealBatchPipelineTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task RunAsync_Transcribes_Two_Files_Without_Changing_Originals()
    {
        var repository = FindRepositoryRoot();
        var paths = new[]
        {
            Path.Combine(repository, "tests", "fixtures", "synthetic-speech-pt.wav"),
            Path.Combine(repository, "tests", "fixtures", "synthetic-speech-pt-16k.wav")
        };
        var hashesBefore = paths.Select(Sha256).ToArray();
        var dependencies = NativeDependencyPaths.FromAppDirectory(repository);
        dependencies.Validate();
        var jobsRoot = Path.Combine(Path.GetTempPath(), "WhatsAppAudioTranscriber.BatchIntegration", Guid.NewGuid().ToString("N"));
        var status = new NullStatusSink();
        var runner = new ProcessRunner();

        using var diarizer = new SherpaSpeakerDiarizer(new DiarizationPaths(
            dependencies.DiarizationSegmentation,
            dependencies.DiarizationEmbedding));
        var worker = new TranscriptionCoordinator(
            new UnusedExporter(),
            new TemporaryWorkspaceFactory(jobsRoot),
            new FfmpegAudioNormalizer(runner, dependencies.Ffmpeg),
            new WhisperCppTranscriber(
                runner,
                new WhisperPaths(dependencies.WhisperCli, dependencies.WhisperModel),
                preferVulkan: false),
            diarizer,
            status);
        var batch = new BatchTranscriptionCoordinator(worker, status);

        var result = await batch.RunAsync(paths, CancellationToken.None);
        var document = BatchTranscriptFormatter.Format(result.Items);

        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, item =>
        {
            Assert.Null(item.Error);
            Assert.Contains("Pessoa 1:", item.Text);
        });
        Assert.Contains("=== synthetic-speech-pt.wav ===", document);
        Assert.Contains("=== synthetic-speech-pt-16k.wav ===", document);
        Assert.Equal(hashesBefore, paths.Select(Sha256));
    }

    private static string Sha256(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "WhatsAppAudioTranscriber.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class UnusedExporter : IAudioExporter
    {
        public Task<string> ExportUnderPointerAsync(string destinationPath, CancellationToken ct)
            => throw new InvalidOperationException("The direct-file flow does not export from WhatsApp.");
    }

    private sealed class NullStatusSink : IStatusSink, IBatchStatusSink
    {
        public Task ReportAsync(TranscriptionStage stage, string? detail, CancellationToken ct)
            => Task.CompletedTask;

        public Task SetBatchItemAsync(int index, int total, string fileName, CancellationToken ct)
            => Task.CompletedTask;
    }
}
