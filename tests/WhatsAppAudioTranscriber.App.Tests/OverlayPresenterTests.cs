using WhatsAppAudioTranscriber.App;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.App.Tests;

public sealed class OverlayPresenterTests
{
    [Theory]
    [InlineData(TranscriptionStage.Exporting, "Obtendo audio...")]
    [InlineData(TranscriptionStage.Normalizing, "Preparando audio...")]
    [InlineData(TranscriptionStage.Transcribing, "Transcrevendo...")]
    [InlineData(TranscriptionStage.Diarizing, "Separando as vozes...")]
    [InlineData(TranscriptionStage.Completed, "Concluido")]
    public async Task ReportAsync_Maps_Stages_To_Plain_Portuguese(
        TranscriptionStage stage,
        string expected)
    {
        var view = new FakeOverlayView();
        var sut = new OverlayPresenter(view, new FakeClipboard());

        await sut.ReportAsync(stage, null, CancellationToken.None);

        Assert.Equal(expected, view.Status);
        Assert.True(view.IsVisible);
    }

    [Fact]
    public async Task ReportAsync_Prefixes_Stage_With_Current_Batch_Item()
    {
        var view = new FakeOverlayView();
        var sut = new OverlayPresenter(view, new FakeClipboard());

        await sut.SetBatchItemAsync(2, 5, "reuniao.ogg", CancellationToken.None);
        await sut.ReportAsync(TranscriptionStage.Diarizing, null, CancellationToken.None);

        Assert.Equal("Áudio 2 de 5 — reuniao.ogg — Separando as vozes...", view.Status);
    }

    [Fact]
    public async Task ShowResultAsync_Displays_Text_And_Copy_Uses_Exact_Result()
    {
        var view = new FakeOverlayView();
        var clipboard = new FakeClipboard();
        var sut = new OverlayPresenter(view, clipboard);

        await sut.ShowResultAsync("texto reconhecido", TimeSpan.FromSeconds(2));
        sut.CopyResult();

        Assert.Equal("texto reconhecido", view.Text);
        Assert.Equal("texto reconhecido", clipboard.Text);
        Assert.Equal("Concluido em 2 s", view.Status);
    }

    [Fact]
    public async Task ShowErrorAsync_Displays_Message_Without_Transcript()
    {
        var view = new FakeOverlayView { Text = "texto anterior" };
        var sut = new OverlayPresenter(view, new FakeClipboard());

        await sut.ShowErrorAsync("Posicione o mouse sobre um audio.");

        Assert.Equal(string.Empty, view.Text);
        Assert.Equal("Posicione o mouse sobre um audio.", view.Status);
    }

    private sealed class FakeOverlayView : IOverlayView
    {
        public string Status { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool IsVisible { get; private set; }
        public void ShowOverlay() => IsVisible = true;
        public void HideOverlay() => IsVisible = false;
    }

    private sealed class FakeClipboard : IClipboardService
    {
        public string? Text { get; private set; }
        public void SetText(string text) => Text = text;
    }
}
