using System.IO;

namespace WhatsAppAudioTranscriber.Core;

public static class LocalAudioFile
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".ogg", ".opus", ".mp3", ".m4a", ".wav"
        };

    public static string Validate(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath) || new FileInfo(fullPath).Length == 0)
            throw new UserFacingException("O arquivo de audio nao foi encontrado ou esta vazio.");

        if (!SupportedExtensions.Contains(Path.GetExtension(fullPath)))
            throw new UserFacingException("Escolha um arquivo OGG, OPUS, MP3, M4A ou WAV.");

        return fullPath;
    }
}
