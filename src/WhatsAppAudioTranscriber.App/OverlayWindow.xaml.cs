using System.ComponentModel;
using System.Windows;

namespace WhatsAppAudioTranscriber.App;

public partial class OverlayWindow : Window, IOverlayView
{
    private bool allowClose;

    public OverlayWindow() => InitializeComponent();

    public event Action? CopyRequested;
    public event Action? RetryRequested;
    public event Action? CloseRequested;

    public string Status
    {
        get => StatusText.Text;
        set => StatusText.Text = value;
    }

    public string Text
    {
        get => TranscriptText.Text;
        set => TranscriptText.Text = value;
    }

    public void ShowOverlay()
    {
        PositionNearWorkArea();
        if (!IsVisible) Show();
    }

    public void HideOverlay() => Hide();

    public void CloseForShutdown()
    {
        allowClose = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!allowClose)
        {
            e.Cancel = true;
            Hide();
        }
        base.OnClosing(e);
    }

    private void PositionNearWorkArea()
    {
        var workArea = SystemParameters.WorkArea;
        Left = Math.Max(workArea.Left + 16, workArea.Right - Width - 16);
        Top = Math.Max(workArea.Top + 16, workArea.Bottom - ActualHeight - 96);
    }

    private void Copy_Click(object sender, RoutedEventArgs e) => CopyRequested?.Invoke();
    private void Retry_Click(object sender, RoutedEventArgs e) => RetryRequested?.Invoke();
    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (CloseRequested is null) Hide();
        else CloseRequested.Invoke();
    }
}
