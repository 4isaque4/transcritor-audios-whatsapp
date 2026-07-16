using System.Diagnostics;
using System.IO;
using WhatsAppAudioTranscriber.Core;

namespace WhatsAppAudioTranscriber.Windows;

public sealed class WhatsAppWindowGuard(IWindowProbe probe) : IWhatsAppWindowGuard
{
    public static bool IsOfficialWhatsApp(string processName, string executablePath)
    {
        var normalizedName = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? Path.GetFileNameWithoutExtension(processName)
            : processName;
        return normalizedName.Equals("WhatsApp.Root", StringComparison.OrdinalIgnoreCase)
            && executablePath.Contains(
                @"\WindowsApps\5319275A.WhatsAppDesktop_",
                StringComparison.OrdinalIgnoreCase)
            && executablePath.EndsWith(@"\WhatsApp.Root.exe", StringComparison.OrdinalIgnoreCase);
    }

    public WindowIdentity ValidateWindowUnderPointer()
    {
        var identity = probe.GetWindowUnderPointer();
        if (!IsOfficialWhatsApp(identity.ProcessName, identity.ExecutablePath))
            throw new UserFacingException("Posicione o mouse sobre um audio no WhatsApp.");

        return identity;
    }
}

public sealed class Win32WindowProbe : IWindowProbe
{
    public WindowIdentity GetWindowUnderPointer()
    {
        if (!NativeMethods.GetCursorPos(out var nativePoint))
            throw new UserFacingException("Nao foi possivel localizar o ponteiro do mouse.");

        var child = NativeMethods.WindowFromPoint(nativePoint);
        var root = NativeMethods.GetAncestor(child, NativeMethods.GetAncestorRoot);
        _ = NativeMethods.GetWindowThreadProcessId(root, out var processId);
        if (root == nint.Zero || processId == 0)
            throw new UserFacingException("Posicione o mouse sobre um audio no WhatsApp.");

        try
        {
            using var process = Process.GetProcessById((int)processId);
            var executable = process.MainModule?.FileName ?? string.Empty;
            return new WindowIdentity(
                root,
                (int)processId,
                new ScreenPoint(nativePoint.X, nativePoint.Y),
                process.ProcessName,
                executable);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new UserFacingException("Nao foi possivel confirmar a janela do WhatsApp.", ex);
        }
    }
}
