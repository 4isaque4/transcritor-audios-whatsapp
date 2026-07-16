using WhatsAppAudioTranscriber.App;

namespace WhatsAppAudioTranscriber.App.Tests;

public sealed class AudioInputArgumentsTests
{
    [Fact]
    public void Collect_Preserves_All_Nonempty_Arguments_In_Order()
    {
        var result = AudioInputArguments.Collect(["a.ogg", " ", "b.mp3", "c.wav"]);

        Assert.Equal(["a.ogg", "b.mp3", "c.wav"], result);
    }
}
