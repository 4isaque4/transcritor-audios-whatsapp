namespace WhatsAppAudioTranscriber.Core;

public static class DiarizedTranscriptFormatter
{
    public static string Format(IReadOnlyList<SpeakerTurn> turns)
        => string.Join(Environment.NewLine, turns.Select(turn => $"{turn.Label}: {turn.Text}"));
}
