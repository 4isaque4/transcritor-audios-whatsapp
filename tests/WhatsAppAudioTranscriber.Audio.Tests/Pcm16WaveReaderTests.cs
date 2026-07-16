using WhatsAppAudioTranscriber.Audio;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class Pcm16WaveReaderTests
{
    [Fact]
    public void Read_Loads_Normalized_Mono_Fixture()
    {
        var repository = FindRepositoryRoot();

        var wave = Pcm16WaveReader.Read(
            Path.Combine(repository, "tests", "fixtures", "synthetic-speech-pt-16k.wav"));

        Assert.Equal(16000, wave.SampleRate);
        Assert.NotEmpty(wave.Samples);
        Assert.All(wave.Samples, sample => Assert.InRange(sample, -1F, 1F));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "WhatsAppAudioTranscriber.slnx")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
