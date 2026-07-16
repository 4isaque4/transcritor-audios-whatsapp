using System.Text.Json;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public static class WhisperJsonParser
{
    public static IReadOnlyList<TimedTextSegment> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new List<TimedTextSegment>();
        foreach (var item in document.RootElement.GetProperty("transcription").EnumerateArray())
        {
            var text = item.GetProperty("text").GetString()?.Trim();
            if (string.IsNullOrWhiteSpace(text)) continue;

            var offsets = item.GetProperty("offsets");
            result.Add(new TimedTextSegment(
                TimeSpan.FromMilliseconds(offsets.GetProperty("from").GetInt64()),
                TimeSpan.FromMilliseconds(offsets.GetProperty("to").GetInt64()),
                text));
        }

        return result;
    }
}
