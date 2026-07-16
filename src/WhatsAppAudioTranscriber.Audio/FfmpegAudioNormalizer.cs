using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Audio;

public sealed class FfmpegAudioNormalizer(IProcessRunner runner, string ffmpegPath) : IAudioNormalizer
{
    public async Task<string> NormalizeAsync(
        string inputPath,
        string outputPath,
        CancellationToken ct)
    {
        var spec = new ProcessSpec(
            ffmpegPath,
            [
                "-nostdin", "-hide_banner", "-loglevel", "error", "-y",
                "-i", inputPath, "-vn", "-ac", "1", "-ar", "16000",
                "-c:a", "pcm_s16le", outputPath
            ],
            RedactArgumentsInLogs: true);

        var result = await runner.RunAsync(spec, ct);
        if (result.ExitCode != 0)
            throw new UserFacingException("Este audio nao pode ser convertido.");

        return outputPath;
    }
}
