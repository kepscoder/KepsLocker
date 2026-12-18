using KepsLocker.WinUI.Helpers;
using KepsLocker.WinUI.Models;
using KepsLocker.WinUI.Services;
using KepsLocker.WinUI.Views;
using Microsoft.UI.Xaml;

namespace KepsLocker.WinUI;

public partial class App : Application
{
    public static ValorantAssetService AssetService { get; } = new();
    public static RiotClientService RiotService { get; } = new(AssetService);
    public static AutoLockService AutoLock { get; } = new(RiotService, AssetService);
    public static AntiAfkService AntiAfk { get; } = new();
    public static StealthEngineService StealthEngine { get; } = new();
    public static DiscordRpcService DiscordRpc { get; } = new();
    public static LocalizationService Localization { get; } = new();

    public static LaunchMode ActiveLaunchMode { get; private set; } = LaunchMode.Normal;

    private static LauncherWindow? _launcherWindow;
    private static MainWindow? _mainWindow;

    public App()
    {
        InitializeComponent();
        AppDomain.CurrentDomain.ProcessExit += (_, _) => CleanupAllServices();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _ = Task.Run(() => AssetService.InitializeAsync());

        var logoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.png");
        NativeLogoSplash.Show(logoPath);

        OpenLauncherWindow();
    }

    public static void OpenLauncherWindow()
    {
        _launcherWindow = new LauncherWindow();
        _launcherWindow.Activate();
    }

    public static void OpenMainDashboard(LaunchMode mode)
    {
        ActiveLaunchMode = mode;
        _mainWindow = new MainWindow();
        _mainWindow.Closed += (_, _) =>
        {
            CleanupAllServices();
            Environment.Exit(0);
        };
        _mainWindow.Activate();
    }

    public static void CleanupAllServices()
    {
        try { AutoLock.Dispose(); } catch { }
        try { AntiAfk.Dispose(); } catch { }
        try { StealthEngine.Dispose(); } catch { }
        try { DiscordRpc.Dispose(); } catch { }
        try { RiotService.Dispose(); } catch { }
    }
}
