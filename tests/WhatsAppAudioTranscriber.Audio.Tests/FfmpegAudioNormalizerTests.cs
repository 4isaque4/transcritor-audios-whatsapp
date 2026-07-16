using WhatsAppAudioTranscriber.Audio;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class FfmpegAudioNormalizerTests
{
    [Fact]
    public async Task NormalizeAsync_Requests_Mono_16Khz_Pcm_Output()
    {
        var runner = new FakeProcessRunner(new ProcessResult(0, string.Empty, string.Empty));
        var sut = new FfmpegAudioNormalizer(runner, "C:/vendor/ffmpeg.exe");

        var result = await sut.NormalizeAsync("C:/input/audio.ogg", "C:/temp/audio.wav", CancellationToken.None);

        Assert.Equal("C:/temp/audio.wav", result);
        Assert.NotNull(runner.Spec);
        Assert.Equal("C:/vendor/ffmpeg.exe", runner.Spec.FileName);
        Assert.Equal(
            ["-nostdin", "-hide_banner", "-loglevel", "error", "-y", "-i", "C:/input/audio.ogg",
             "-vn", "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", "C:/temp/audio.wav"],
            runner.Spec.Arguments);
        Assert.True(runner.Spec.RedactArgumentsInLogs);
    }

    [Fact]
    public async Task NormalizeAsync_Reports_Unsupported_Audio_When_Ffmpeg_Fails()
    {
        var runner = new FakeProcessRunner(new ProcessResult(1, string.Empty, "invalid data"));
        var sut = new FfmpegAudioNormalizer(runner, "C:/vendor/ffmpeg.exe");

        var error = await Assert.ThrowsAsync<UserFacingException>(
            () => sut.NormalizeAsync("bad.ogg", "output.wav", CancellationToken.None));

        Assert.Equal("Este audio nao pode ser convertido.", error.Message);
    }

    [Fact]
    public async Task NormalizeAsync_Converts_Real_Opus_To_16Khz_Mono_Wav()
    {
        var repository = FindRepositoryRoot();
        var input = Path.Combine(repository, "tests", "fixtures", "synthetic-tone.ogg");
        var output = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
        var ffmpeg = Path.Combine(repository, "vendor", "ffmpeg", "ffmpeg.exe");
        try
        {
            var sut = new FfmpegAudioNormalizer(new ProcessRunner(), ffmpeg);
            await sut.NormalizeAsync(input, output, CancellationToken.None);

            using var stream = File.OpenRead(output);
            using var reader = new BinaryReader(stream);
            Assert.Equal("RIFF", new string(reader.ReadChars(4)));
            stream.Position = 22;
            Assert.Equal(1, reader.ReadInt16());
            Assert.Equal(16000, reader.ReadInt32());
        }
        finally
        {
            if (File.Exists(output)) File.Delete(output);
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "WhatsAppAudioTranscriber.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class FakeProcessRunner(ProcessResult result) : IProcessRunner
    {
        public ProcessSpec? Spec { get; private set; }
        public Task<ProcessResult> RunAsync(ProcessSpec spec, CancellationToken ct)
        {
            Spec = spec;
            return Task.FromResult(result);
        }
    }
}
