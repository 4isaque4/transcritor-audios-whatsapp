using WhatsAppAudioTranscriber.Audio;
using WhatsAppAudioTranscriber.Core;
using System.Text.Json;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class WhisperCppTranscriberTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "WhatsAppAudioTranscriber.WhisperTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task TranscribeAsync_Uses_Portuguese_And_Retries_On_Cpu()
    {
        Directory.CreateDirectory(root);
        var wav = Path.Combine(root, "audio.wav");
        await File.WriteAllBytesAsync(wav, [0]);
        var runner = new ScriptedRunner(failFirst: true, transcript: "Teste de transcricao local");
        var paths = new WhisperPaths("C:/vendor/whisper-cli.exe", "C:/vendor/model.bin");
        var sut = new WhisperCppTranscriber(runner, paths, preferVulkan: true);

        var segments = await sut.TranscribeAsync(wav, CancellationToken.None);

        Assert.Equal("Teste de transcricao local", Assert.Single(segments).Text);
        Assert.Equal(2, runner.Invocations.Count);
        Assert.Contains("-l", runner.Invocations[0].Arguments);
        Assert.Contains("pt", runner.Invocations[0].Arguments);
        Assert.DoesNotContain("--no-gpu", runner.Invocations[0].Arguments);
        Assert.Contains("--no-gpu", runner.Invocations[1].Arguments);
        Assert.All(runner.Invocations, invocation => Assert.True(invocation.CaptureOutputWithoutLogging));
        Assert.False(File.Exists(Path.Combine(root, "audio.transcript.json")));
    }

    [Fact]
    public async Task TranscribeAsync_Reports_When_Both_Attempts_Fail()
    {
        Directory.CreateDirectory(root);
        var wav = Path.Combine(root, "audio.wav");
        await File.WriteAllBytesAsync(wav, [0]);
        var sut = new WhisperCppTranscriber(
            new AlwaysFailRunner(),
            new WhisperPaths("whisper-cli.exe", "model.bin"),
            preferVulkan: true);

        var error = await Assert.ThrowsAsync<UserFacingException>(
            () => sut.TranscribeAsync(wav, CancellationToken.None));

        Assert.Equal("Nao foi possivel transcrever este audio.", error.Message);
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task TranscribeAsync_Recognizes_Local_Portuguese_Fixture()
    {
        var repository = FindRepositoryRoot();
        var sut = new WhisperCppTranscriber(
            new ProcessRunner(),
            new WhisperPaths(
                Path.Combine(repository, "vendor", "whisper", "whisper-cli.exe"),
                Path.Combine(repository, "vendor", "models", "ggml-large-v3-turbo-q5_0.bin")),
            preferVulkan: false);

        var segments = await sut.TranscribeAsync(
            Path.Combine(repository, "tests", "fixtures", "synthetic-speech-pt-16k.wav"),
            CancellationToken.None);
        var text = string.Join(' ', segments.Select(segment => segment.Text));

        Assert.Contains("teste", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("transcri", text, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "WhatsAppAudioTranscriber.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class ScriptedRunner(bool failFirst, string transcript) : IProcessRunner
    {
        public List<ProcessSpec> Invocations { get; } = [];

        public async Task<ProcessResult> RunAsync(ProcessSpec spec, CancellationToken ct)
        {
            Invocations.Add(spec);
            if (failFirst && Invocations.Count == 1) return new ProcessResult(1, string.Empty, "gpu failed");

            var outputIndex = spec.Arguments.ToList().IndexOf("-of") + 1;
            var json = $$"""{"transcription":[{"offsets":{"from":0,"to":1000},"text":{{JsonSerializer.Serialize(transcript)}}}]}""";
            await File.WriteAllTextAsync(spec.Arguments[outputIndex] + ".json", json, ct);
            return new ProcessResult(0, string.Empty, string.Empty);
        }
    }

    private sealed class AlwaysFailRunner : IProcessRunner
    {
        public Task<ProcessResult> RunAsync(ProcessSpec spec, CancellationToken ct)
            => Task.FromResult(new ProcessResult(1, string.Empty, "failed"));
    }
}
