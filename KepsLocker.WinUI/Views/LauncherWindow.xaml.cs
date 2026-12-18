using KepsLocker.WinUI.Helpers;
using KepsLocker.WinUI.Models;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using WinRT.Interop;
using UiColorHelper = KepsLocker.WinUI.Helpers.ColorHelper;

namespace KepsLocker.WinUI.Views;

public sealed partial class LauncherWindow : Window
{
    private bool _introPlayed;
    private bool _navigatingToMain;

    public LauncherWindow()
    {
        InitializeComponent();
        ConfigureWindowChrome();

        UiAnimator.PrepareHidden(ModeCard);

        App.Localization.LanguageChanged += RefreshLocalizedStrings;
        RefreshLocalizedStrings();

        RootGrid.Loaded += RootGrid_Loaded;
        Closed += (_, _) =>
        {
            App.Localization.LanguageChanged -= RefreshLocalizedStrings;
            if (!_navigatingToMain)
            {
                App.CleanupAllServices();
                Environment.Exit(0);
            }
        };
    }

    private void ConfigureWindowChrome()
    {
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(LauncherTitleBar);

        var hwnd = WindowNative.GetWindowHandle(this);
        var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = AppWindow.GetFromWindowId(windowId);

        appWindow.Title = "KEPSLOCKER // BAŞLATMA MODU";

        const int width = 760;
        const int height = 620;
        var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
        var workArea = displayArea.WorkArea;
        var x = workArea.X + (workArea.Width - width) / 2;
        var y = workArea.Y + (workArea.Height - height) / 2;
        appWindow.MoveAndResize(new RectInt32(x, y, width, height));

        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(iconPath))
            appWindow.SetIcon(iconPath);

        if (AppWindowTitleBar.IsCustomizationSupported())
        {
            var tb = appWindow.TitleBar;
            tb.ButtonBackgroundColor = Colors.Transparent;
            tb.ButtonInactiveBackgroundColor = Colors.Transparent;
            tb.ButtonForegroundColor = Colors.White;
            tb.ButtonHoverBackgroundColor = UiColorHelper.FromHex("#22FFFFFF");
            tb.ButtonHoverForegroundColor = Colors.White;
        }
    }

    private void RefreshLocalizedStrings()
    {
        var loc = App.Localization;
        LangToggleText.Text = loc.CurrentLanguage.ToUpperInvariant();
        ModeDialogTitle.Text = loc.T("mode_dialog_title");
        Mode1Title.Text = $"[1] {loc.T("mode_normal_title")}";
        Mode1Desc.Text = loc.T("mode_normal_desc");
        Mode2Title.Text = $"[2] {loc.T("mode_stealth_dash_title")}";
        Mode2Desc.Text = loc.T("mode_stealth_dash_desc");
        Mode3Title.Text = $"[3] {loc.T("mode_stealth_only_title")}";
        Mode3Desc.Text = loc.T("mode_stealth_only_desc");
        StealthWarningTitle.Text = loc.T("stealth_warning_title");
        StealthWarningBody.Text = loc.T("stealth_warning_body");

        StealthActiveBadgeText.Text = loc.T("stealth_active_badge");
        StealthOnlyDescText.Text = loc.IsEnglish
            ? "Your friends list sees you completely offline. Enjoy your match!"
            : "Arkadaşlarınız sizi tamamen çevrimdışı görüyor. Oyunun tadını çıkarın!";
        OpenPanelBtnText.Text = loc.IsEnglish ? "Open Dashboard" : "Ana Paneli Aç";
        StopStealthBtnText.Text = loc.T("stealth_stop_btn");
    }

    private void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (_introPlayed) return;
        _introPlayed = true;

        UiAnimator.AnimateScaleIn(ModeCard, durationMs: 360, delayMs: 0, fromScale: 0.94f, fromY: 14f);
    }

    private void ToggleLanguage_Click(object sender, RoutedEventArgs e)
        => App.Localization.CurrentLanguage = App.Localization.IsTurkish ? "en" : "tr";

    private void SelectNormalMode_Click(object sender, RoutedEventArgs e)
        => LaunchMainDashboard(withStealth: false);

    private void SelectStealthDashMode_Click(object sender, RoutedEventArgs e)
    {
        if (!App.StealthEngine.Start())
        {
            StealthStatusNotice.Text = App.Localization.T("stealth_error");
            StealthStatusNotice.Visibility = Visibility.Visible;
            return;
        }
        LaunchMainDashboard(withStealth: true);
    }

    private async void SelectStealthOnlyMode_Click(object sender, RoutedEventArgs e)
    {
        if (!App.StealthEngine.Start())
        {
            StealthStatusNotice.Text = App.Localization.T("stealth_error");
            StealthStatusNotice.Visibility = Visibility.Visible;
            return;
        }

        App.DiscordRpc.UpdatePresence(null, stealthOnlyMode: true);
        await UiAnimator.CloseOverlayAsync(ModeSelectionLayer, ModeCard, 180);
        UiAnimator.OpenOverlay(StealthOnlyLayer, StealthOnlyCard);
    }

    private void OpenDashboardFromStealth_Click(object sender, RoutedEventArgs e)
        => LaunchMainDashboard(withStealth: true);

    private async void StopStealthAndReturn_Click(object sender, RoutedEventArgs e)
    {
        App.StealthEngine.Stop();
        App.DiscordRpc.UpdatePresence(null, stealthOnlyMode: false);
        await UiAnimator.CloseOverlayAsync(StealthOnlyLayer, StealthOnlyCard, 180);
        UiAnimator.OpenOverlay(ModeSelectionLayer, ModeCard);
    }

    private void LaunchMainDashboard(bool withStealth)
    {
        _navigatingToMain = true;
        App.OpenMainDashboard(withStealth ? LaunchMode.StealthWithDashboard : LaunchMode.Normal);
        Close();
    }
}
