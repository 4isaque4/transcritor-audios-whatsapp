namespace WhatsAppAudioTranscriber.Audio;

public sealed record NativeDependencyPaths(
    string Ffmpeg,
    string WhisperCli,
    string WhisperModel)
{
    public static NativeDependencyPaths Resolve(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);
        while (directory is not null)
        {
            var candidate = FromAppDirectory(directory.FullName);
            if (File.Exists(candidate.Ffmpeg)
                && File.Exists(candidate.WhisperCli)
                && File.Exists(candidate.WhisperModel))
                return candidate;

            directory = directory.Parent;
        }

        return FromAppDirectory(startDirectory);
    }

    public static NativeDependencyPaths FromAppDirectory(string appDirectory)
        => new(
            Path.Combine(appDirectory, "vendor", "ffmpeg", "ffmpeg.exe"),
            Path.Combine(appDirectory, "vendor", "whisper", "whisper-cli.exe"),
            Path.Combine(appDirectory, "vendor", "models", "ggml-large-v3-turbo-q5_0.bin"));

    public void Validate()
    {
        var missing = new[] { Ffmpeg, WhisperCli, WhisperModel }.Where(path => !File.Exists(path)).ToArray();
        if (missing.Length > 0)
            throw new FileNotFoundException($"Dependencias locais ausentes: {string.Join(", ", missing.Select(Path.GetFileName))}");
    }
}
