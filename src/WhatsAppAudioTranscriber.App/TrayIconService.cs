using System.Drawing;
using System.Windows.Forms;

namespace WhatsAppAudioTranscriber.App;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon icon;

    public TrayIconService(Action cancel, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Aponte o audio e pressione Ctrl+Alt+T") { Enabled = false });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Cancelar transcricao", null, (_, _) => cancel());
        menu.Items.Add("Sair", null, (_, _) => exit());

        icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Transcritor do WhatsApp — Ctrl+Alt+T",
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    public void ShowReadyMessage()
        => icon.ShowBalloonTip(
            4000,
            "Transcritor do WhatsApp",
            "Aponte para um audio e pressione Ctrl+Alt+T.",
            ToolTipIcon.Info);

    public void Dispose()
    {
        icon.Visible = false;
        icon.ContextMenuStrip?.Dispose();
        icon.Dispose();
    }
}
