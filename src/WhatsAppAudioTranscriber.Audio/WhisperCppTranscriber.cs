using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public sealed record WhisperPaths(string WhisperCli, string Model);

public sealed class WhisperCppTranscriber(
    IProcessRunner runner,
    WhisperPaths paths,
    bool preferVulkan) : ISpeechTranscriber
{
    public async Task<IReadOnlyList<TimedTextSegment>> TranscribeAsync(string wavPath, CancellationToken ct)
    {
        if (preferVulkan)
        {
            var accelerated = await RunAttemptAsync(wavPath, cpuOnly: false, ct);
            if (accelerated is not null) return accelerated;
        }

        var cpu = await RunAttemptAsync(wavPath, cpuOnly: true, ct);
        if (cpu is not null) return cpu;

        throw new UserFacingException("Nao foi possivel transcrever este audio.");
    }

    private async Task<IReadOnlyList<TimedTextSegment>?> RunAttemptAsync(string wavPath, bool cpuOnly, CancellationToken ct)
    {
        var outputPrefix = Path.Combine(
            Path.GetDirectoryName(wavPath) ?? string.Empty,
            Path.GetFileNameWithoutExtension(wavPath) + ".transcript");
        var outputFile = outputPrefix + ".json";
        if (File.Exists(outputFile)) File.Delete(outputFile);

        var arguments = new List<string>
        {
            "-m", paths.Model,
            "-f", wavPath,
            "-l", "pt",
            "-oj",
            "-of", outputPrefix,
            "-np"
        };
        if (cpuOnly) arguments.Add("--no-gpu");

        var result = await runner.RunAsync(
            new ProcessSpec(
                paths.WhisperCli,
                arguments,
                RedactArgumentsInLogs: true,
                CaptureOutputWithoutLogging: true),
            ct);

        if (result.ExitCode != 0 || !File.Exists(outputFile)) return null;
        try
        {
            var segments = WhisperJsonParser.Parse(await File.ReadAllTextAsync(outputFile, ct));
            return segments.Count == 0 ? null : segments;
        }
        finally
        {
            File.Delete(outputFile);
        }
    }
}
