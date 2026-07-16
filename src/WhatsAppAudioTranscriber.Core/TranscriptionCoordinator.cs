using System.Diagnostics;
using System.IO;

namespace WhatsAppAudioTranscriber.Core;

public sealed class TranscriptionCoordinator(
    IAudioExporter exporter,
    ITemporaryWorkspaceFactory workspaceFactory,
    IAudioNormalizer normalizer,
    ISpeechTranscriber transcriber,
    ISpeakerDiarizer diarizer,
    IStatusSink status) : IFileTranscriptionWorker
{
    public async Task<TranscriptionResult> RunAsync(CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        await using var workspace = await workspaceFactory.CreateAsync(ct);

        await status.ReportAsync(TranscriptionStage.Exporting, null, ct);
        var source = await exporter.ExportUnderPointerAsync(workspace.NewPath(".ogg"), ct);

        return await TranscribeSourceAsync(source, workspace, started, ct);
    }

    public async Task<TranscriptionResult> RunFileAsync(string sourcePath, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        var validatedPath = LocalAudioFile.Validate(sourcePath);
        await using var workspace = await workspaceFactory.CreateAsync(ct);

        await status.ReportAsync(TranscriptionStage.Exporting, null, ct);
        var source = workspace.NewPath(Path.GetExtension(validatedPath));
        File.Copy(validatedPath, source, overwrite: false);

        return await TranscribeSourceAsync(source, workspace, started, ct);
    }

    private async Task<TranscriptionResult> TranscribeSourceAsync(
        string source,
        ITemporaryWorkspace workspace,
        long started,
        CancellationToken ct)
    {
        await status.ReportAsync(TranscriptionStage.Normalizing, null, ct);
        var wav = await normalizer.NormalizeAsync(source, workspace.NewPath(".wav"), ct);

        await status.ReportAsync(TranscriptionStage.Transcribing, null, ct);
        var segments = await transcriber.TranscribeAsync(wav, ct);

        IReadOnlyList<SpeakerInterval> speakerIntervals;
        var diarizationWarning = false;
        await status.ReportAsync(TranscriptionStage.Diarizing, null, ct);
        try
        {
            speakerIntervals = await diarizer.DiarizeAsync(wav, ct);
            diarizationWarning = speakerIntervals.Count == 0;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            speakerIntervals = [];
            diarizationWarning = true;
        }

        var text = DiarizedTranscriptFormatter.Format(SpeakerTurnAligner.Align(segments, speakerIntervals));
        if (diarizationWarning)
            text = $"Aviso: não foi possível separar as vozes com segurança.{Environment.NewLine}{Environment.NewLine}{text}";

        await status.ReportAsync(TranscriptionStage.Completed, null, ct);
        return new TranscriptionResult(text, Stopwatch.GetElapsedTime(started));
    }
}
