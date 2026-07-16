using System.Diagnostics;
using System.IO;

namespace WhatsAppAudioTranscriber.Core;

public sealed record BatchItemResult(string FileName, string? Text, string? Error);

public sealed record BatchTranscriptionResult(
    IReadOnlyList<BatchItemResult> Items,
    TimeSpan Elapsed);

public sealed class BatchTranscriptionCoordinator(
    IFileTranscriptionWorker worker,
    IBatchStatusSink status)
{
    public async Task<BatchTranscriptionResult> RunAsync(
        IReadOnlyList<string> paths,
        CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var items = new List<BatchItemResult>(paths.Count);

        for (var index = 0; index < paths.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            var path = paths[index];
            var fileName = Path.GetFileName(path);
            await status.SetBatchItemAsync(index + 1, paths.Count, fileName, ct);

            try
            {
                var result = await worker.RunFileAsync(path, ct);
                items.Add(new BatchItemResult(fileName, result.Text, null));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (UserFacingException ex)
            {
                items.Add(new BatchItemResult(fileName, null, ex.Message));
            }
            catch
            {
                items.Add(new BatchItemResult(fileName, null, "Não foi possível transcrever este arquivo."));
            }
        }

        return new BatchTranscriptionResult(items, Stopwatch.GetElapsedTime(started));
    }
}
