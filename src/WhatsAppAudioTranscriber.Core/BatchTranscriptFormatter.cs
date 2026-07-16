namespace WhatsAppAudioTranscriber.Core;

public static class BatchTranscriptFormatter
{
    public static string Format(IReadOnlyList<BatchItemResult> items)
        => string.Join(
            Environment.NewLine + Environment.NewLine,
            items.Select(item =>
                $"=== {item.FileName} ==={Environment.NewLine}{Environment.NewLine}" +
                (item.Error is null ? item.Text : $"Erro: {item.Error}")));
}
