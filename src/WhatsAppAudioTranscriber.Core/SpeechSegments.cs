namespace WhatsAppAudioTranscriber.Core;

public sealed record TimedTextSegment(TimeSpan Start, TimeSpan End, string Text);

public sealed record SpeakerInterval(TimeSpan Start, TimeSpan End, int Speaker);

public sealed record SpeakerTurn(string Label, string Text);
