using WhatsAppAudioTranscriber.Audio;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class SherpaSpeakerDiarizerTests
{
    [Fact]
    [Trait("Category", "Integration")]
    public async Task DiarizeAsync_Produces_Valid_Intervals_For_Local_Speech()
    {
        var repository = FindRepositoryRoot();
        using var sut = new SherpaSpeakerDiarizer(new DiarizationPaths(
            Path.Combine(repository, "vendor", "diarization", "segmentation", "model.onnx"),
            Path.Combine(repository, "vendor", "diarization", "embedding", "3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx")));

        var intervals = await sut.DiarizeAsync(
            Path.Combine(repository, "tests", "fixtures", "synthetic-speech-pt-16k.wav"),
            CancellationToken.None);

        Assert.NotEmpty(intervals);
        Assert.All(intervals, interval =>
        {
            Assert.True(interval.End > interval.Start);
            Assert.True(interval.Speaker >= 0);
        });
    }

    [Fact]
    [Trait("Category", "ManualIntegration")]
    public async Task DiarizeAsync_Detects_Multiple_Speakers_In_Reference_Audio()
    {
        var fixture = Environment.GetEnvironmentVariable("DIARIZATION_MULTI_SPEAKER_FIXTURE");
        if (string.IsNullOrWhiteSpace(fixture)) return;

        var repository = FindRepositoryRoot();
        using var sut = new SherpaSpeakerDiarizer(new DiarizationPaths(
            Path.Combine(repository, "vendor", "diarization", "segmentation", "model.onnx"),
            Path.Combine(repository, "vendor", "diarization", "embedding", "3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx")));

        var intervals = await sut.DiarizeAsync(fixture, CancellationToken.None);

        Assert.True(intervals.Select(interval => interval.Speaker).Distinct().Count() >= 2);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "WhatsAppAudioTranscriber.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
