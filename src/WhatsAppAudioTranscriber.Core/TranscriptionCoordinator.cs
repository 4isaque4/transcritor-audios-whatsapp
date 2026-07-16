using System.Diagnostics;

namespace WhatsAppAudioTranscriber.Core;

public sealed class TranscriptionCoordinator(
    IAudioExporter exporter,
    ITemporaryWorkspaceFactory workspaceFactory,
    IAudioNormalizer normalizer,
    ISpeechTranscriber transcriber,
    IStatusSink status)
{
    public async Task<TranscriptionResult> RunAsync(CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        await using var workspace = await workspaceFactory.CreateAsync(ct);

        await status.ReportAsync(TranscriptionStage.Exporting, null, ct);
        var source = await exporter.ExportUnderPointerAsync(workspace.NewPath(".ogg"), ct);

        await status.ReportAsync(TranscriptionStage.Normalizing, null, ct);
        var wav = await normalizer.NormalizeAsync(source, workspace.NewPath(".wav"), ct);

        await status.ReportAsync(TranscriptionStage.Transcribing, null, ct);
        var text = await transcriber.TranscribeAsync(wav, ct);

        await status.ReportAsync(TranscriptionStage.Completed, null, ct);
        return new TranscriptionResult(text.Trim(), Stopwatch.GetElapsedTime(started));
    }
}
