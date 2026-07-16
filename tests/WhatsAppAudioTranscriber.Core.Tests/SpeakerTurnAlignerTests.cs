using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Core.Tests;

public sealed class SpeakerTurnAlignerTests
{
    [Fact]
    public void Align_Uses_Greatest_Overlap_And_Merges_Consecutive_Turns()
    {
        TimedTextSegment[] text =
        [
            new(TimeSpan.Zero, TimeSpan.FromSeconds(2), "Bom dia."),
            new(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), "Vamos começar."),
            new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6), "Pode sim.")
        ];
        SpeakerInterval[] speakers =
        [
            new(TimeSpan.Zero, TimeSpan.FromSeconds(4), 7),
            new(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(6), 3)
        ];

        var turns = SpeakerTurnAligner.Align(text, speakers);

        Assert.Equal(
            [
                new SpeakerTurn("Pessoa 1", "Bom dia. Vamos começar."),
                new SpeakerTurn("Pessoa 2", "Pode sim.")
            ],
            turns);
    }

    [Fact]
    public void Align_Without_Speaker_Intervals_Returns_One_Person()
    {
        var turns = SpeakerTurnAligner.Align(
            [new TimedTextSegment(TimeSpan.Zero, TimeSpan.FromSeconds(1), "Teste")],
            []);

        Assert.Equal([new SpeakerTurn("Pessoa 1", "Teste")], turns);
    }

    [Fact]
    public void Align_Uses_Nearest_Speaker_When_No_Interval_Overlaps()
    {
        var turns = SpeakerTurnAligner.Align(
            [new TimedTextSegment(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(4), "Teste")],
            [
                new SpeakerInterval(TimeSpan.Zero, TimeSpan.FromSeconds(1), 8),
                new SpeakerInterval(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(6), 2)
            ]);

        Assert.Equal([new SpeakerTurn("Pessoa 1", "Teste")], turns);
    }
}
