using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using WhatsAppAudioTranscriber.Audio;
using WhatsAppAudioTranscriber.Core;
using WhatsAppAudioTranscriber.Windows;

namespace WhatsAppAudioTranscriber.App;

public partial class App : System.Windows.Application
{
    private Mutex? instanceMutex;
    private OverlayWindow? overlay;
    private OverlayPresenter? presenter;
    private TranscriptionCoordinator? coordinator;
    private BatchTranscriptionCoordinator? batchCoordinator;
    private SherpaSpeakerDiarizer? diarizer;
    private HotkeyService? hotkey;
    private HwndSource? messageSource;
    private TrayIconService? tray;
    private CancellationTokenSource? currentRun;
    private IReadOnlyList<string> directFilePaths = [];
    private int running;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        directFilePaths = AudioInputArguments.Collect(e.Args);
        if (directFilePaths.Count == 0)
        {
            instanceMutex = new Mutex(initiallyOwned: true, "Local\\WhatsAppAudioTranscriber.Singleton", out var createdNew);
            if (!createdNew)
            {
                Shutdown();
                return;
            }
        }

        overlay = new OverlayWindow();
        presenter = new OverlayPresenter(overlay, new WpfClipboardService());
        overlay.CopyRequested += presenter.CopyResult;
        overlay.RetryRequested += () => _ = directFilePaths.Count == 0
            ? TriggerAsync()
            : TriggerFilesAsync(directFilePaths);
        if (directFilePaths.Count > 0)
            overlay.CloseRequested += () =>
            {
                currentRun?.Cancel();
                Dispatcher.Invoke(Shutdown);
            };

        try
        {
            var dependencies = NativeDependencyPaths.Resolve(AppContext.BaseDirectory);
            dependencies.Validate();

            var jobsRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WhatsAppAudioTranscriber",
                "Temp");
            await TemporaryWorkspace.CleanupStaleJobsAsync(jobsRoot, DateTimeOffset.UtcNow, CancellationToken.None);

            var processRunner = new ProcessRunner();
            var exporter = new WhatsAppAudioExporter(
                new WhatsAppWindowGuard(new Win32WindowProbe()),
                new UiAutomationDriver(),
                new StableFileWaiter());
            var normalizer = new FfmpegAudioNormalizer(processRunner, dependencies.Ffmpeg);
            var transcriber = new WhisperCppTranscriber(
                processRunner,
                new WhisperPaths(dependencies.WhisperCli, dependencies.WhisperModel),
                preferVulkan: true);
            diarizer = new SherpaSpeakerDiarizer(
                new DiarizationPaths(
                    dependencies.DiarizationSegmentation,
                    dependencies.DiarizationEmbedding));

            coordinator = new TranscriptionCoordinator(
                exporter,
                new TemporaryWorkspaceFactory(jobsRoot),
                normalizer,
                transcriber,
                diarizer,
                presenter);
            batchCoordinator = new BatchTranscriptionCoordinator(coordinator, presenter);

            if (directFilePaths.Count > 0)
            {
                await TriggerFilesAsync(directFilePaths);
                return;
            }

            var handle = new WindowInteropHelper(overlay).EnsureHandle();
            messageSource = HwndSource.FromHwnd(handle);
            messageSource.AddHook(WindowMessageHook);
            hotkey = new HotkeyService(new Win32HotkeyNative());
            hotkey.Register(handle, () => _ = TriggerAsync());

            tray = new TrayIconService(CancelCurrent, ExitApplication);
            tray.ShowReadyMessage();
        }
        catch (Exception ex) when (ex is UserFacingException or FileNotFoundException)
        {
            await presenter.ShowErrorAsync(ex.Message);
            if (directFilePaths.Count == 0)
                tray = new TrayIconService(CancelCurrent, ExitApplication);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        currentRun?.Cancel();
        currentRun?.Dispose();
        hotkey?.Dispose();
        messageSource?.RemoveHook(WindowMessageHook);
        tray?.Dispose();
        diarizer?.Dispose();
        overlay?.CloseForShutdown();
        instanceMutex?.ReleaseMutex();
        instanceMutex?.Dispose();
        base.OnExit(e);
    }

    private async Task TriggerAsync()
    {
        if (coordinator is null || presenter is null) return;
        if (Interlocked.Exchange(ref running, 1) == 1) return;

        currentRun = new CancellationTokenSource();
        try
        {
            var result = await coordinator.RunAsync(currentRun.Token);
            await presenter.ShowResultAsync(result.Text, result.Elapsed);
        }
        catch (UserFacingException ex)
        {
            await presenter.ShowErrorAsync(ex.Message);
        }
        catch (OperationCanceledException)
        {
            await presenter.ShowErrorAsync("Transcricao cancelada.");
        }
        catch
        {
            await presenter.ShowErrorAsync("Nao foi possivel concluir a transcricao.");
        }
        finally
        {
            currentRun.Dispose();
            currentRun = null;
            Volatile.Write(ref running, 0);
        }
    }

    private async Task TriggerFilesAsync(IReadOnlyList<string> paths)
    {
        if (batchCoordinator is null || presenter is null) return;
        if (Interlocked.Exchange(ref running, 1) == 1) return;

        currentRun = new CancellationTokenSource();
        try
        {
            var result = await batchCoordinator.RunAsync(paths, currentRun.Token);
            await presenter.ShowResultAsync(
                BatchTranscriptFormatter.Format(result.Items),
                result.Elapsed);
        }
        catch (UserFacingException ex)
        {
            await presenter.ShowErrorAsync(ex.Message);
        }
        catch (OperationCanceledException)
        {
            await presenter.ShowErrorAsync("Transcricao cancelada.");
        }
        catch
        {
            await presenter.ShowErrorAsync("Nao foi possivel concluir a transcricao.");
        }
        finally
        {
            currentRun.Dispose();
            currentRun = null;
            Volatile.Write(ref running, 0);
        }
    }

    private nint WindowMessageHook(
        nint hwnd,
        int message,
        nint wParam,
        nint lParam,
        ref bool handled)
    {
        hotkey?.HandleMessage(message, wParam);
        if (message == HotkeyService.WmHotkey && wParam == HotkeyService.HotkeyId) handled = true;
        return nint.Zero;
    }

    private void CancelCurrent() => currentRun?.Cancel();

    private void ExitApplication()
        => Dispatcher.Invoke(Shutdown);
}
