using WhatsAppAudioTranscriber.Audio;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio.Tests;

public sealed class WhisperJsonParserTests
{
    [Fact]
    public void Parse_Reads_Offsets_In_Milliseconds_And_Trims_Text()
    {
        const string json = """
            {"transcription":[
              {"offsets":{"from":250,"to":1750},"text":" Olá "},
              {"offsets":{"from":1750,"to":3000},"text":" tudo bem? "}
            ]}
            """;

        var result = WhisperJsonParser.Parse(json);

        Assert.Equal(
            [
                new TimedTextSegment(TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(1750), "Olá"),
                new TimedTextSegment(TimeSpan.FromMilliseconds(1750), TimeSpan.FromMilliseconds(3000), "tudo bem?")
            ],
            result);
    }

    [Fact]
    public void Parse_Ignores_Empty_Segments()
    {
        const string json = """{"transcription":[{"offsets":{"from":0,"to":100},"text":"   "}]}""";

        Assert.Empty(WhisperJsonParser.Parse(json));
    }
}
