using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.App;

public interface IOverlayView
{
    string Status { get; set; }
    string Text { get; set; }
    void ShowOverlay();
    void HideOverlay();
}

public interface IClipboardService
{
    void SetText(string text);
}

public sealed class WpfClipboardService : IClipboardService
{
    public void SetText(string text) => System.Windows.Clipboard.SetText(text);
}

public sealed class OverlayPresenter(
    IOverlayView view,
    IClipboardService clipboard) : IStatusSink, IBatchStatusSink
{
    private string currentText = string.Empty;
    private int? batchIndex;
    private int batchTotal;
    private string? batchFileName;

    public Task ReportAsync(TranscriptionStage stage, string? detail, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var stageText = stage switch
        {
            TranscriptionStage.Exporting => "Obtendo audio...",
            TranscriptionStage.Normalizing => "Preparando audio...",
            TranscriptionStage.Transcribing => "Transcrevendo...",
            TranscriptionStage.Diarizing => "Separando as vozes...",
            TranscriptionStage.Completed => "Concluido",
            TranscriptionStage.Failed => detail ?? "Nao foi possivel concluir.",
            _ => string.Empty
        };
        view.Status = batchIndex is null
            ? stageText
            : $"Áudio {batchIndex} de {batchTotal} — {batchFileName} — {stageText}";
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public Task SetBatchItemAsync(
        int index,
        int total,
        string fileName,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        batchIndex = index;
        batchTotal = total;
        batchFileName = fileName;
        view.Status = $"Áudio {index} de {total} — {fileName}";
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public Task ShowResultAsync(string text, TimeSpan elapsed)
    {
        ClearBatchContext();
        currentText = text;
        view.Text = text;
        view.Status = $"Concluido em {Math.Max(1, Math.Round(elapsed.TotalSeconds)):0} s";
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public Task ShowErrorAsync(string message)
    {
        ClearBatchContext();
        currentText = string.Empty;
        view.Text = string.Empty;
        view.Status = message;
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public void CopyResult()
    {
        if (!string.IsNullOrWhiteSpace(currentText)) clipboard.SetText(currentText);
    }

    private void ClearBatchContext()
    {
        batchIndex = null;
        batchTotal = 0;
        batchFileName = null;
    }
}
