using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Helpers;
using KepsLocker.WinUI.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;
using UiColorHelper = KepsLocker.WinUI.Helpers.ColorHelper;

namespace KepsLocker.WinUI.Views;

public sealed partial class DashboardPage : Page
{
    public MainViewModel ViewModel { get; }
    public UIElement TitleBarElement => AppTitleBar;

    private PlayerItemViewModel? _currentModalPlayer;
    private string _currentWeaponFilter = "all";
    private bool _enteredAnimated;

    public DashboardPage()
    {
        ViewModel = new MainViewModel(
            DispatcherQueue,
            App.AssetService,
            App.RiotService,
            App.AutoLock,
            App.AntiAfk,
            App.StealthEngine,
            App.DiscordRpc,
            App.Localization);

        InitializeComponent();

        App.Localization.LanguageChanged += RefreshLocalizedOverlayStrings;
        RefreshLocalizedOverlayStrings();

        Loaded += DashboardPage_Loaded;
        Unloaded += (_, _) =>
        {
            App.Localization.LanguageChanged -= RefreshLocalizedOverlayStrings;
            ViewModel.Dispose();
        };

        _ = ViewModel.StartAsync();
    }

    private void DashboardPage_Loaded(object sender, RoutedEventArgs e)
    {
        if (_enteredAnimated) return;
        _enteredAnimated = true;
        UiAnimator.AnimateFadeIn(DashboardViewGrid, durationMs: 320, slideY: 12f);
    }

    private void RefreshLocalizedOverlayStrings()
    {
        var loc = App.Localization;
        AfkModalTitle.Text = loc.T("afk_modal_title");
        AfkCard1Title.Text = loc.T("afk_card1_title");
        AfkCard1Desc.Text = loc.T("afk_card1_desc");
        AfkCard2Title.Text = loc.T("afk_card2_title");
        AfkCard2Desc.Text = loc.T("afk_card2_desc");
        AfkCard3Title.Text = loc.T("afk_card3_title");
        AfkCard3Desc.Text = loc.T("afk_card3_desc");

        WepFilterAll.Content = loc.T("filter_all");
        WepFilterPrem.Content = loc.T("filter_premium");
        WepFilterMelee.Content = loc.T("filter_melee");
        WepFilterRifle.Content = loc.T("filter_rifles");
        WepFilterSidearm.Content = loc.T("filter_sidearms");

        if (_currentModalPlayer is not null && PlayerSkinsModal.Visibility == Visibility.Visible)
            PopulatePlayerModal(_currentModalPlayer);
    }

    private void AgentTile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: AgentTileViewModel tile })
            ViewModel.SelectedAgent = tile;
    }

    private void RoleFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string filter) return;
        ViewModel.RoleFilter = filter;

        var buttons = new[] { FilterAllBtn, FilterDuelBtn, FilterCtrlBtn, FilterInitBtn, FilterSentBtn };
        foreach (var b in buttons)
        {
            bool active = ReferenceEquals(b, btn);
            b.Background = active ? UiColorHelper.BrushFromHex("#33FF4655") : UiColorHelper.BrushFromHex("#14FFFFFF");
            b.BorderBrush = active ? UiColorHelper.BrushFromHex("#FF4655") : UiColorHelper.BrushFromHex("#24FFFFFF");
        }
    }

    private void LockButton_Click(object sender, RoutedEventArgs e) => ViewModel.HandleLockButtonClick();

    private void ToggleLanguage_Click(object sender, RoutedEventArgs e)
        => App.Localization.CurrentLanguage = App.Localization.IsTurkish ? "en" : "tr";

    private async void LogoRefresh_Click(object sender, RoutedEventArgs e)
        => await ViewModel.RefreshAllAsync();

    private async void OpenDiscord_Click(object sender, RoutedEventArgs e)
        => await Launcher.LaunchUriAsync(new Uri(ValorantConstants.DiscordInviteUrl));

    private async void OpenGitHub_Click(object sender, RoutedEventArgs e)
        => await Launcher.LaunchUriAsync(new Uri(ValorantConstants.GitHubRepoUrl));

    private void OpenAfkModal_Click(object sender, RoutedEventArgs e)
        => UiAnimator.OpenOverlay(AfkInfoModal, AfkInfoCard);

    private async void CloseAfkModal_Click(object sender, RoutedEventArgs e)
        => await UiAnimator.CloseOverlayAsync(AfkInfoModal, AfkInfoCard);

    private void OpenInfoModal_Click(object sender, RoutedEventArgs e)
        => UiAnimator.OpenOverlay(ProjectInfoModal, ProjectInfoCard);

    private async void CloseInfoModal_Click(object sender, RoutedEventArgs e)
        => await UiAnimator.CloseOverlayAsync(ProjectInfoModal, ProjectInfoCard);

    private void PlayerRow_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: PlayerItemViewModel player })
        {
            _currentModalPlayer = player;
            _currentWeaponFilter = "all";
            UpdateWeaponFilterTabVisuals(WepFilterAll);
            PopulatePlayerModal(player);
            UiAnimator.OpenOverlay(PlayerSkinsModal, PlayerSkinsCard);
        }
    }

    private void PopulatePlayerModal(PlayerItemViewModel player)
    {
        ModalPlayerName.Text = player.DisplayName;
        ModalPlayerTag.Text = player.TagLine;
        ModalAgentImg.Source = new BitmapImage(new Uri(player.AgentImageUrl));

        if (player.HasRankImage && Uri.TryCreate(player.RankImageUrl, UriKind.Absolute, out var rUri))
        {
            var bmp = new BitmapImage(rUri);
            ModalRankCornerImg.Source = bmp;
            ModalBadgeRankImg.Source = bmp;
            ModalRankCornerImg.Visibility = Visibility.Visible;
            ModalBadgeRankImg.Visibility = Visibility.Visible;
        }
        else
        {
            ModalRankCornerImg.Visibility = Visibility.Collapsed;
            ModalBadgeRankImg.Visibility = Visibility.Collapsed;
        }

        ModalRankText.Text = player.ModalRankText;
        ModalLevelText.Text = player.ModalLevelText;
        ModalPartyText.Text = player.ModalPartyText;
        ModalPremiumText.Text = player.ModalPremiumText;

        if (player.HasPeakRank)
        {
            ModalPeakBadge.Visibility = Visibility.Visible;
            ModalPeakText.Text = player.ModalPeakText;
            if (!string.IsNullOrEmpty(player.PeakRankImageUrl) && Uri.TryCreate(player.PeakRankImageUrl, UriKind.Absolute, out var pUri))
            {
                ModalPeakImg.Source = new BitmapImage(pUri);
                ModalPeakImg.Visibility = Visibility.Visible;
            }
            else
            {
                ModalPeakImg.Visibility = Visibility.Collapsed;
            }
        }
        else
        {
            ModalPeakBadge.Visibility = Visibility.Collapsed;
        }

        if (player.ShowPartyTag)
        {
            ModalPartyText.Foreground = player.PartyForeground;
            ModalPartyBadge.Background = player.PartyBackground;
            ModalPartyBadge.BorderBrush = player.PartyBorder;
        }
        else
        {
            ModalPartyText.Foreground = UiColorHelper.BrushFromHex("#38BDF8");
            ModalPartyBadge.Background = UiColorHelper.BrushFromHex("#38BDF8", 30);
            ModalPartyBadge.BorderBrush = UiColorHelper.BrushFromHex("#38BDF8", 76);
        }

        ModalWeaponsRepeater.ItemsSource = player.BuildWeaponCards(_currentWeaponFilter);
    }

    private void WeaponFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string filter) return;
        _currentWeaponFilter = filter;
        UpdateWeaponFilterTabVisuals(btn);
        if (_currentModalPlayer is not null)
            ModalWeaponsRepeater.ItemsSource = _currentModalPlayer.BuildWeaponCards(filter);
    }

    private void UpdateWeaponFilterTabVisuals(Button activeBtn)
    {
        var tabs = new[] { WepFilterAll, WepFilterPrem, WepFilterMelee, WepFilterRifle, WepFilterSidearm };
        foreach (var tab in tabs)
        {
            bool active = ReferenceEquals(tab, activeBtn);
            tab.Background = active ? UiColorHelper.BrushFromHex("#FF4655") : UiColorHelper.BrushFromHex("#10FFFFFF");
            tab.BorderBrush = active ? UiColorHelper.BrushFromHex("#FF4655") : UiColorHelper.BrushFromHex("#1AFFFFFF");
            tab.Foreground = new SolidColorBrush(active ? Microsoft.UI.Colors.White : UiColorHelper.FromHex("#AAAAAA"));
        }
    }

    private async void ClosePlayerModal_Click(object sender, RoutedEventArgs e)
    {
        await UiAnimator.CloseOverlayAsync(PlayerSkinsModal, PlayerSkinsCard);
        _currentModalPlayer = null;
    }

    private async void ModalBackdrop_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(sender, PlayerSkinsModal))
        {
            await UiAnimator.CloseOverlayAsync(PlayerSkinsModal, PlayerSkinsCard);
            _currentModalPlayer = null;
        }
        else if (ReferenceEquals(sender, AfkInfoModal))
        {
            await UiAnimator.CloseOverlayAsync(AfkInfoModal, AfkInfoCard);
        }
        else if (ReferenceEquals(sender, ProjectInfoModal))
        {
            await UiAnimator.CloseOverlayAsync(ProjectInfoModal, ProjectInfoCard);
        }
    }

    private void ModalContent_PointerPressed(object sender, PointerRoutedEventArgs e)
        => e.Handled = true;

    private async void RootGrid_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape)
        {
            if (PlayerSkinsModal.Visibility == Visibility.Visible)
            {
                await UiAnimator.CloseOverlayAsync(PlayerSkinsModal, PlayerSkinsCard);
                _currentModalPlayer = null;
            }
            if (AfkInfoModal.Visibility == Visibility.Visible)
                await UiAnimator.CloseOverlayAsync(AfkInfoModal, AfkInfoCard);
            if (ProjectInfoModal.Visibility == Visibility.Visible)
                await UiAnimator.CloseOverlayAsync(ProjectInfoModal, ProjectInfoCard);
            e.Handled = true;
        }
    }
}
