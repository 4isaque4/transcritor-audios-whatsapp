using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Core.Tests;

public sealed class LocalAudioFileTests
{
    [Theory]
    [InlineData(".ogg")]
    [InlineData(".opus")]
    [InlineData(".mp3")]
    [InlineData(".m4a")]
    [InlineData(".wav")]
    public void Validate_Accepts_A_Supported_Nonempty_File(string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"audio-{Guid.NewGuid():N}{extension}");
        try
        {
            File.WriteAllBytes(path, [1]);
            Assert.Equal(Path.GetFullPath(path), LocalAudioFile.Validate(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Validate_Rejects_An_Unsupported_File()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audio-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllText(path, "not audio");
            var error = Assert.Throws<UserFacingException>(() => LocalAudioFile.Validate(path));
            Assert.Equal("Escolha um arquivo OGG, OPUS, MP3, M4A ou WAV.", error.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
