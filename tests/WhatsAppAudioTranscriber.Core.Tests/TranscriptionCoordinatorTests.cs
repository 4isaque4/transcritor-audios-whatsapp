using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Core.Tests;

public sealed class TranscriptionCoordinatorTests
{
    [Fact]
    public async Task RunAsync_Exports_Normalizes_Transcribes_And_Cleans_Workspace()
    {
        var workspace = new FakeWorkspace();
        var status = new FakeStatusSink();
        var sut = new TranscriptionCoordinator(
            new FakeExporter(),
            new FakeWorkspaceFactory(workspace),
            new FakeNormalizer(),
            new FakeTranscriber("texto reconhecido"),
            new FakeDiarizer([new SpeakerInterval(TimeSpan.Zero, TimeSpan.FromSeconds(1), 4)]),
            status);

        var result = await sut.RunAsync(CancellationToken.None);

        Assert.Equal("Pessoa 1: texto reconhecido", result.Text);
        Assert.True(workspace.Disposed);
        Assert.Equal(
            [TranscriptionStage.Exporting, TranscriptionStage.Normalizing,
             TranscriptionStage.Transcribing, TranscriptionStage.Diarizing,
             TranscriptionStage.Completed],
            status.Stages);
    }

    [Fact]
    public async Task RunAsync_Cleans_Workspace_When_Transcription_Fails()
    {
        var workspace = new FakeWorkspace();
        var sut = new TranscriptionCoordinator(
            new FakeExporter(),
            new FakeWorkspaceFactory(workspace),
            new FakeNormalizer(),
            new FailingTranscriber(),
            new FakeDiarizer([]),
            new FakeStatusSink());

        await Assert.ThrowsAsync<UserFacingException>(() => sut.RunAsync(CancellationToken.None));

        Assert.True(workspace.Disposed);
    }

    [Fact]
    public async Task RunAsync_Preserves_Transcript_When_Diarization_Fails()
    {
        var sut = new TranscriptionCoordinator(
            new FakeExporter(),
            new FakeWorkspaceFactory(new FakeWorkspace()),
            new FakeNormalizer(),
            new FakeTranscriber("texto reconhecido"),
            new FailingDiarizer(),
            new FakeStatusSink());

        var result = await sut.RunAsync(CancellationToken.None);

        Assert.Contains("Aviso: não foi possível separar as vozes com segurança.", result.Text);
        Assert.Contains("Pessoa 1: texto reconhecido", result.Text);
    }

    private sealed class FakeExporter : IAudioExporter
    {
        public Task<string> ExportUnderPointerAsync(string destinationPath, CancellationToken ct)
            => Task.FromResult(destinationPath);
    }

    private sealed class FakeWorkspaceFactory(FakeWorkspace workspace) : ITemporaryWorkspaceFactory
    {
        public Task<ITemporaryWorkspace> CreateAsync(CancellationToken ct)
            => Task.FromResult<ITemporaryWorkspace>(workspace);
    }

    private sealed class FakeWorkspace : ITemporaryWorkspace
    {
        public string Root => "C:/temp/job";
        public bool Disposed { get; private set; }
        public string NewPath(string extension) => $"C:/temp/job/file{extension}";
        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeNormalizer : IAudioNormalizer
    {
        public Task<string> NormalizeAsync(string inputPath, string outputPath, CancellationToken ct)
            => Task.FromResult(outputPath);
    }

    private sealed class FakeTranscriber(string text) : ISpeechTranscriber
    {
        public Task<IReadOnlyList<TimedTextSegment>> TranscribeAsync(string wavPath, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<TimedTextSegment>>(
                [new TimedTextSegment(TimeSpan.Zero, TimeSpan.FromSeconds(1), text)]);
    }

    private sealed class FailingTranscriber : ISpeechTranscriber
    {
        public Task<IReadOnlyList<TimedTextSegment>> TranscribeAsync(string wavPath, CancellationToken ct)
            => throw new UserFacingException("falhou");
    }

    private sealed class FakeDiarizer(IReadOnlyList<SpeakerInterval> intervals) : ISpeakerDiarizer
    {
        public Task<IReadOnlyList<SpeakerInterval>> DiarizeAsync(string wavPath, CancellationToken ct)
            => Task.FromResult(intervals);
    }

    private sealed class FailingDiarizer : ISpeakerDiarizer
    {
        public Task<IReadOnlyList<SpeakerInterval>> DiarizeAsync(string wavPath, CancellationToken ct)
            => throw new UserFacingException("falhou");
    }

    private sealed class FakeStatusSink : IStatusSink
    {
        public List<TranscriptionStage> Stages { get; } = [];
        public Task ReportAsync(TranscriptionStage stage, string? detail, CancellationToken ct)
        {
            Stages.Add(stage);
            return Task.CompletedTask;
        }
    }
}
