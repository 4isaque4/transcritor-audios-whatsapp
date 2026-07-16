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
    IClipboardService clipboard) : IStatusSink
{
    private string currentText = string.Empty;

    public Task ReportAsync(TranscriptionStage stage, string? detail, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        view.Status = stage switch
        {
            TranscriptionStage.Exporting => "Obtendo audio...",
            TranscriptionStage.Normalizing => "Preparando audio...",
            TranscriptionStage.Transcribing => "Transcrevendo...",
            TranscriptionStage.Completed => "Concluido",
            TranscriptionStage.Failed => detail ?? "Nao foi possivel concluir.",
            _ => string.Empty
        };
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public Task ShowResultAsync(string text, TimeSpan elapsed)
    {
        currentText = text;
        view.Text = text;
        view.Status = $"Concluido em {Math.Max(1, Math.Round(elapsed.TotalSeconds)):0} s";
        view.ShowOverlay();
        return Task.CompletedTask;
    }

    public Task ShowErrorAsync(string message)
    {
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
}
