namespace WhatsAppAudioTranscriber.Core;

public enum TranscriptionStage
{
    Exporting,
    Normalizing,
    Transcribing,
    Diarizing,
    Completed,
    Failed
}

public sealed class UserFacingException(string message, Exception? innerException = null)
    : Exception(message, innerException);

public interface IAudioExporter
{
    Task<string> ExportUnderPointerAsync(string destinationPath, CancellationToken ct);
}

public interface ITemporaryWorkspace : IAsyncDisposable
{
    string Root { get; }
    string NewPath(string extension);
}

public interface ITemporaryWorkspaceFactory
{
    Task<ITemporaryWorkspace> CreateAsync(CancellationToken ct);
}

public interface IAudioNormalizer
{
    Task<string> NormalizeAsync(string inputPath, string outputPath, CancellationToken ct);
}

public interface ISpeechTranscriber
{
    Task<IReadOnlyList<TimedTextSegment>> TranscribeAsync(string wavPath, CancellationToken ct);
}

public interface ISpeakerDiarizer
{
    Task<IReadOnlyList<SpeakerInterval>> DiarizeAsync(string wavPath, CancellationToken ct);
}

public interface IFileTranscriptionWorker
{
    Task<TranscriptionResult> RunFileAsync(string sourcePath, CancellationToken ct);
}

public interface IBatchStatusSink
{
    Task SetBatchItemAsync(int index, int total, string fileName, CancellationToken ct);
}

public interface IStatusSink
{
    Task ReportAsync(TranscriptionStage stage, string? detail, CancellationToken ct);
}
