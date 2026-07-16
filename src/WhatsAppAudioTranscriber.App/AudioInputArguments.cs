namespace WhatsAppAudioTranscriber.App;

public static class AudioInputArguments
{
    public static IReadOnlyList<string> Collect(IEnumerable<string> arguments)
        => arguments.Where(argument => !string.IsNullOrWhiteSpace(argument)).ToArray();
}
