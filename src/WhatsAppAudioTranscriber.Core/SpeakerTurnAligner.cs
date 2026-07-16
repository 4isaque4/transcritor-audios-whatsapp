namespace WhatsAppAudioTranscriber.Core;

public static class SpeakerTurnAligner
{
    public static IReadOnlyList<SpeakerTurn> Align(
        IReadOnlyList<TimedTextSegment> textSegments,
        IReadOnlyList<SpeakerInterval> speakerIntervals)
    {
        var labels = new Dictionary<int, string>();
        var turns = new List<SpeakerTurn>();

        foreach (var segment in textSegments.Where(segment => !string.IsNullOrWhiteSpace(segment.Text)))
        {
            var speaker = SelectSpeaker(segment, speakerIntervals);
            if (!labels.TryGetValue(speaker, out var label))
            {
                label = $"Pessoa {labels.Count + 1}";
                labels.Add(speaker, label);
            }

            var text = segment.Text.Trim();
            if (turns.Count > 0 && turns[^1].Label == label)
                turns[^1] = turns[^1] with { Text = $"{turns[^1].Text} {text}" };
            else
                turns.Add(new SpeakerTurn(label, text));
        }

        return turns;
    }

    private static int SelectSpeaker(
        TimedTextSegment text,
        IReadOnlyList<SpeakerInterval> speakers)
    {
        if (speakers.Count == 0) return 0;

        var byOverlap = speakers
            .Select(speaker => (Speaker: speaker, Overlap: Overlap(text, speaker)))
            .OrderByDescending(candidate => candidate.Overlap)
            .First();
        if (byOverlap.Overlap > 0) return byOverlap.Speaker.Speaker;

        return speakers
            .OrderBy(speaker => MidpointDistance(text, speaker))
            .First()
            .Speaker;
    }

    private static double Overlap(TimedTextSegment text, SpeakerInterval speaker)
    {
        var start = text.Start > speaker.Start ? text.Start : speaker.Start;
        var end = text.End < speaker.End ? text.End : speaker.End;
        return Math.Max(0, (end - start).TotalMilliseconds);
    }

    private static double MidpointDistance(TimedTextSegment text, SpeakerInterval speaker)
    {
        var textMid = text.Start + TimeSpan.FromTicks((text.End - text.Start).Ticks / 2);
        var speakerMid = speaker.Start + TimeSpan.FromTicks((speaker.End - speaker.Start).Ticks / 2);
        return Math.Abs((textMid - speakerMid).TotalMilliseconds);
    }
}
