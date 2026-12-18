using System.Collections.ObjectModel;
using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Models;
using KepsLocker.WinUI.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using UiColorHelper = KepsLocker.WinUI.Helpers.ColorHelper;

namespace KepsLocker.WinUI.ViewModels;

public sealed class AgentTileViewModel : ObservableObject
{
    public required AgentInfo Info { get; init; }
    public string Name => Info.Name;
    public string Role => Info.Role;
    public string IconUrl => Info.IconUrl;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
            {
                OnPropertyChanged(nameof(TileBorderBrush));
                OnPropertyChanged(nameof(TileBackground));
                OnPropertyChanged(nameof(PortraitOpacity));
            }
        }
    }

    public Brush TileBorderBrush => IsSelected
        ? UiColorHelper.BrushFromHex("#FF4655")
        : UiColorHelper.BrushFromHex("#FFFFFF", 22);

    public Brush TileBackground => IsSelected
        ? UiColorHelper.BrushFromHex("#FF4655", 34)
        : UiColorHelper.BrushFromHex("#000000", 110);

    public double PortraitOpacity => IsSelected ? 1.0 : 0.78;
}

public sealed class ToastItem
{
    public required string Message { get; init; }
    public required Brush AccentBrush { get; init; }
}

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly DispatcherQueue _dispatcher;
    private readonly ValorantAssetService _assets;
    private readonly RiotClientService _riot;
    private readonly AutoLockService _autoLock;
    private readonly AntiAfkService _antiAfk;
    private readonly StealthEngineService _stealth;
    private readonly DiscordRpcService _discordRpc;

    public LocalizationService Loc { get; }

    private CancellationTokenSource? _pollCts;
    private MatchSnapshot? _lastSnapshot;
    private DateTime _lastRpcUpdate = DateTime.MinValue;
    private bool _wasInMatch;
    private bool _lockedNotifiedForCurrentMatch;

    public ObservableCollection<AgentTileViewModel> Agents { get; } = [];
    public ObservableCollection<PlayerItemViewModel> Allies { get; } = [];
    public ObservableCollection<PlayerItemViewModel> Enemies { get; } = [];
    public ObservableCollection<ToastItem> Toasts { get; } = [];

    private AgentTileViewModel? _selectedAgent;
    public AgentTileViewModel? SelectedAgent
    {
        get => _selectedAgent;
        set
        {
            if (_selectedAgent is not null) _selectedAgent.IsSelected = false;
            if (SetProperty(ref _selectedAgent, value))
            {
                if (_selectedAgent is not null) _selectedAgent.IsSelected = true;
                RefreshLockUiState();
            }
        }
    }

    private string _roleFilter = "ALL";
    public string RoleFilter
    {
        get => _roleFilter;
        set
        {
            if (SetProperty(ref _roleFilter, value))
                RebuildAgentGrid();
        }
    }

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        private set
        {
            if (SetProperty(ref _isConnected, value))
            {
                OnPropertyChanged(nameof(ConnectionStatusText));
                OnPropertyChanged(nameof(ConnectionDotBrush));
            }
        }
    }

    private MatchPhase _currentPhase = MatchPhase.Waiting;
    public MatchPhase CurrentPhase
    {
        get => _currentPhase;
        private set
        {
            if (SetProperty(ref _currentPhase, value))
                OnPropertyChanged(nameof(PhaseBadgeText));
        }
    }

    private string _currentMapName = "";
    public string CurrentMapName
    {
        get => _currentMapName;
        private set
        {
            if (SetProperty(ref _currentMapName, value))
            {
                OnPropertyChanged(nameof(MapBadgeVisible));
                OnPropertyChanged(nameof(MapDisplayText));
            }
        }
    }

    private string _mapSplashUrl = ValorantConstants.DefaultMapSplashUrl;
    public string MapSplashUrl
    {
        get => _mapSplashUrl;
        private set => SetProperty(ref _mapSplashUrl, value);
    }

    private string _liveScoreText = "";
    public string LiveScoreText
    {
        get => _liveScoreText;
        private set
        {
            if (SetProperty(ref _liveScoreText, value))
                OnPropertyChanged(nameof(LiveScoreVisible));
        }
    }

    private string _allySummaryText = "";
    public string AllySummaryText
    {
        get => _allySummaryText;
        private set => SetProperty(ref _allySummaryText, value);
    }

    private bool _isAfkActive;
    public bool IsAfkActive
    {
        get => _isAfkActive;
        set
        {
            if (SetProperty(ref _isAfkActive, value))
            {
                if (value)
                {
                    _antiAfk.Start();
                    PushToast(Loc.T("afk_on"), ToastSeverity.Success);
                }
                else
                {
                    _antiAfk.Stop();
                    PushToast(Loc.T("afk_off"), ToastSeverity.Info);
                }
            }
        }
    }

    private bool _isStealthActive;
    public bool IsStealthActive
    {
        get => _isStealthActive;
        private set
        {
            if (SetProperty(ref _isStealthActive, value))
            {
                OnPropertyChanged(nameof(StealthButtonText));
                OnPropertyChanged(nameof(StealthIndicatorVisible));
            }
        }
    }

    private bool _isStealthOnlyView;
    public bool IsStealthOnlyView
    {
        get => _isStealthOnlyView;
        set
        {
            if (SetProperty(ref _isStealthOnlyView, value))
            {
                OnPropertyChanged(nameof(DashboardVisibility));
                OnPropertyChanged(nameof(StealthOnlyVisibility));
                _discordRpc.UpdatePresence(_lastSnapshot, _isStealthOnlyView);
            }
        }
    }

    private bool _showLaunchPicker;
    public bool ShowLaunchPicker
    {
        get => _showLaunchPicker;
        set => SetProperty(ref _showLaunchPicker, value);
    }

    private bool _hasSelectedLaunchMode = true;

    private string _assetStatusText = "";
    public string AssetStatusText
    {
        get => _assetStatusText;
        private set => SetProperty(ref _assetStatusText, value);
    }

    private bool _isLockedInCurrentMatch;
    private string _lockedAgentInCurrentMatch = "";

    public string LockButtonText
    {
        get
        {
            if (_isLockedInCurrentMatch) return Loc.T("btn_locked");
            if (_autoLock.IsArmed) return $"{_autoLock.TargetAgent?.ToUpperInvariant()} • {Loc.T("btn_cancel_lock")}";
            if (SelectedAgent is not null) return $"{SelectedAgent.Name.ToUpperInvariant()} {Loc.T("btn_lock")}";
            return Loc.T("btn_lock");
        }
    }

    public bool CanClickLockButton => !_isLockedInCurrentMatch;

    public string LockStatusText
    {
        get
        {
            if (_isLockedInCurrentMatch)
                return $"{_lockedAgentInCurrentMatch.ToUpperInvariant()} {Loc.T("btn_locked")}!";
            if (_autoLock.IsArmed)
                return $"{_autoLock.TargetAgent?.ToUpperInvariant()} {Loc.T("locking")}";
            if (SelectedAgent is not null)
                return $"{SelectedAgent.Name} {Loc.T("ready_to_lock")}";
            return Loc.T("select_agent_prompt");
        }
    }

    public Brush LockStatusBrush => (_isLockedInCurrentMatch || SelectedAgent is not null)
        ? UiColorHelper.BrushFromHex(_autoLock.IsArmed ? "#FFB800" : "#00F591")
        : UiColorHelper.BrushFromHex("#6B7A8C");

    public Visibility LockSpinnerVisible => _autoLock.IsArmed && !_isLockedInCurrentMatch ? Visibility.Visible : Visibility.Collapsed;
    public Visibility LockAutoResetNoteVisible => _isLockedInCurrentMatch ? Visibility.Visible : Visibility.Collapsed;

    // Localized Header / Section Labels
    public string ConnectionStatusText => IsConnected ? Loc.T("system_active") : Loc.T("waiting_val");
    public Brush ConnectionDotBrush => IsConnected ? UiColorHelper.BrushFromHex("#00F591") : UiColorHelper.BrushFromHex("#444C56");
    public string PhaseBadgeText => IsConnected ? Loc.PhaseText(CurrentPhase) : "--:--";
    public string MapDisplayText => CurrentMapName.ToUpperInvariant();
    public Visibility MapBadgeVisible =>
        !string.IsNullOrWhiteSpace(CurrentMapName) && !CurrentMapName.Equals("Bilinmiyor", StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible
            : Visibility.Collapsed;
    public Visibility LiveScoreVisible => !string.IsNullOrEmpty(LiveScoreText) ? Visibility.Visible : Visibility.Collapsed;
    public Visibility AlliesEmptyVisible => Allies.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EnemiesEmptyVisible => Enemies.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility DashboardVisibility => IsStealthOnlyView ? Visibility.Collapsed : Visibility.Visible;
    public Visibility StealthOnlyVisibility => IsStealthOnlyView ? Visibility.Visible : Visibility.Collapsed;
    public Visibility StealthIndicatorVisible => IsStealthActive ? Visibility.Visible : Visibility.Collapsed;
    public string StealthButtonText => IsStealthActive ? Loc.T("stealth_stop_btn") : Loc.T("stealth_btn");

    // Localized static strings for binding
    public string AgentSelectionTitle => Loc.T("agent_selection");
    public string AllyTeamTitle => Loc.T("ally_team");
    public string EnemySquadTitle => Loc.T("enemy_squad");
    public string ScanningTitle => Loc.T("scanning");
    public string WaitingDataSubtitle => Loc.T("waiting_data");
    public string LockAutoResetNote => Loc.T("lock_auto_reset");
    public string StealthActiveBadge => Loc.T("stealth_active_badge");
    public string LangLabel => Loc.CurrentLanguage.ToUpperInvariant();

    public MainViewModel(
        DispatcherQueue dispatcher,
        ValorantAssetService assets,
        RiotClientService riot,
        AutoLockService autoLock,
        AntiAfkService antiAfk,
        StealthEngineService stealth,
        DiscordRpcService discordRpc,
        LocalizationService loc)
    {
        _dispatcher = dispatcher;
        _assets = assets;
        _riot = riot;
        _autoLock = autoLock;
        _antiAfk = antiAfk;
        _stealth = stealth;
        _discordRpc = discordRpc;
        Loc = loc;

        Loc.LanguageChanged += OnLanguageChanged;
        _autoLock.AgentLocked += OnAgentLockedFromWorker;

        RebuildAgentGrid();
    }

    public Task StartAsync()
    {
        if (_assets.IsLoaded)
        {
            RebuildAgentGrid();
            AssetStatusText = $"{_assets.SkinCache.Count} Skins • {_assets.Agents.Count} Agents";
        }
        else
        {
            AssetStatusText = Loc.T("assets_loading");
            _ = Task.Run(async () =>
            {
                await _assets.InitializeAsync().ConfigureAwait(false);
                _dispatcher.TryEnqueue(() =>
                {
                    RebuildAgentGrid();
                    AssetStatusText = $"{_assets.SkinCache.Count} Skins • {_assets.Agents.Count} Agents";
                });
            });
        }

        if (App.ActiveLaunchMode == LaunchMode.StealthWithDashboard)
        {
            IsStealthActive = _stealth.IsActive;
            PushToast(Loc.T("stealth_started"), ToastSeverity.Success);
        }

        _pollCts = new CancellationTokenSource();
        var token = _pollCts.Token;
        _ = Task.Run(() => PollLoopAsync(token), token);
        return Task.CompletedTask;
    }

    public void SelectLaunchMode(LaunchMode mode)
    {
        ShowLaunchPicker = false;
        _hasSelectedLaunchMode = true;

        if (mode == LaunchMode.Normal)
        {
            IsStealthOnlyView = false;
            return;
        }

        var started = _stealth.Start();
        IsStealthActive = started;

        if (started)
        {
            PushToast(Loc.T("stealth_started"), ToastSeverity.Success);
            if (mode == LaunchMode.StealthOnly)
                IsStealthOnlyView = true;
        }
        else
        {
            PushToast(Loc.T("stealth_error"), ToastSeverity.Error);
        }
    }

    public void ToggleStealthMode()
    {
        if (IsStealthActive)
        {
            _stealth.Stop();
            IsStealthActive = false;
            IsStealthOnlyView = false;
            PushToast(Loc.T("stealth_stopped"), ToastSeverity.Info);
        }
        else
        {
            var started = _stealth.Start();
            IsStealthActive = started;
            PushToast(started ? Loc.T("stealth_started") : Loc.T("stealth_error"),
                started ? ToastSeverity.Success : ToastSeverity.Error);
        }
    }

    public void HandleLockButtonClick()
    {
        if (_isLockedInCurrentMatch) return;

        if (_autoLock.IsArmed)
        {
            _autoLock.Cancel();
            PushToast(Loc.T("lock_cancelled"), ToastSeverity.Info);
            RefreshLockUiState();
            return;
        }

        if (SelectedAgent is null)
        {
            PushToast(Loc.T("select_agent_prompt"), ToastSeverity.Error);
            return;
        }

        _autoLock.Arm(SelectedAgent.Name);
        PushToast($"{SelectedAgent.Name} {Loc.T("at_lock_active")}", ToastSeverity.Success);
        RefreshLockUiState();
    }

    public async Task RefreshAllAsync()
    {
        _riot.ForceReconnect();
        AssetStatusText = Loc.T("assets_loading");
        await _assets.InitializeAsync().ConfigureAwait(false);
        _dispatcher.TryEnqueue(() =>
        {
            RebuildAgentGrid();
            AssetStatusText = $"{_assets.SkinCache.Count} Skins • {_assets.Agents.Count} Agents";
            PushToast("Sistem & varlık önbelleği yenilendi.", ToastSeverity.Info);
        });
    }

    private void RebuildAgentGrid()
    {
        var currentSelectedName = SelectedAgent?.Name;
        var filtered = _assets.Agents.AsEnumerable();
        if (_roleFilter != "ALL")
        {
            filtered = filtered.Where(a => MatchesRole(a.Role, _roleFilter));
        }

        var ordered = filtered.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
        Agents.Clear();
        AgentTileViewModel? toReselect = null;
        foreach (var ag in ordered)
        {
            var tile = new AgentTileViewModel { Info = ag };
            if (currentSelectedName is not null && ag.Name.Equals(currentSelectedName, StringComparison.OrdinalIgnoreCase))
                toReselect = tile;
            Agents.Add(tile);
        }

        if (toReselect is not null)
        {
            _selectedAgent = toReselect;
            toReselect.IsSelected = true;
            OnPropertyChanged(nameof(SelectedAgent));
        }
    }

    private static bool MatchesRole(string role, string filter) => filter switch
    {
        "DUELIST" => role.Contains("Düello", StringComparison.OrdinalIgnoreCase) || role.Contains("Duel", StringComparison.OrdinalIgnoreCase),
        "CONTROLLER" => role.Contains("Kontrol", StringComparison.OrdinalIgnoreCase) || role.Contains("Control", StringComparison.OrdinalIgnoreCase),
        "INITIATOR" => role.Contains("Öncü", StringComparison.OrdinalIgnoreCase) || role.Contains("Initiator", StringComparison.OrdinalIgnoreCase),
        "SENTINEL" => role.Contains("Gözcü", StringComparison.OrdinalIgnoreCase) || role.Contains("Sentinel", StringComparison.OrdinalIgnoreCase),
        _ => true
    };

    private async Task PollLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (!_hasSelectedLaunchMode)
                {
                    await Task.Delay(300, ct).ConfigureAwait(false);
                    continue;
                }

                if (!IsStealthOnlyView)
                {
                    var snapshot = await _riot.BuildMatchSnapshotAsync(ct).ConfigureAwait(false);
                    _lastSnapshot = snapshot;

                    _dispatcher.TryEnqueue(() => ApplySnapshot(snapshot));
                }

                if ((DateTime.UtcNow - _lastRpcUpdate).TotalSeconds >= 12)
                {
                    _lastRpcUpdate = DateTime.UtcNow;
                    _discordRpc.UpdatePresence(_lastSnapshot, IsStealthOnlyView);
                }

                if (IsStealthActive && !_stealth.IsActive)
                {
                    _dispatcher.TryEnqueue(() => IsStealthActive = false);
                }

                await Task.Delay(1800, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                try { await Task.Delay(2500, ct).ConfigureAwait(false); } catch { break; }
            }
        }
    }

    private void ApplySnapshot(MatchSnapshot snapshot)
    {
        IsConnected = snapshot.IsConnected;
        CurrentPhase = snapshot.Phase;
        CurrentMapName = snapshot.MapName;
        MapSplashUrl = string.IsNullOrEmpty(snapshot.MapSplashUrl)
            ? ValorantConstants.DefaultMapSplashUrl
            : snapshot.MapSplashUrl;

        if (snapshot.LiveScore is { IsCompetitive: true } sc && snapshot.Phase == MatchPhase.Ingame)
            LiveScoreText = $"{sc.AllyScore} - {sc.EnemyScore}";
        else
            LiveScoreText = "";

        var inMatch = snapshot.Phase is MatchPhase.Pregame or MatchPhase.Ingame;
        if (!inMatch && _wasInMatch)
        {
            // Automatically reset locked state when returning to lobby!
            _isLockedInCurrentMatch = false;
            _lockedAgentInCurrentMatch = "";
            _lockedNotifiedForCurrentMatch = false;
            RefreshLockUiState();
        }
        _wasInMatch = inMatch;

        var me = snapshot.Allies.FirstOrDefault(p => p.IsMe);
        if (me is not null && me.IsLocked && me.Agent is not ("SELECTING" or "UNKNOWN"))
        {
            _isLockedInCurrentMatch = true;
            _lockedAgentInCurrentMatch = me.Agent;
            RefreshLockUiState();
        }

        Allies.Clear();
        foreach (var a in snapshot.Allies)
            Allies.Add(new PlayerItemViewModel(a, Loc));

        Enemies.Clear();
        foreach (var e in snapshot.Enemies)
            Enemies.Add(new PlayerItemViewModel(e, Loc));

        OnPropertyChanged(nameof(AlliesEmptyVisible));
        OnPropertyChanged(nameof(EnemiesEmptyVisible));

        UpdateAllySummary(snapshot.Allies);
    }

    private void UpdateAllySummary(List<PlayerMatchInfo> allies)
    {
        if (allies.Count == 0)
        {
            AllySummaryText = "";
            return;
        }

        int solo = 0;
        var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in allies)
        {
            if (p.IsPremade && !string.IsNullOrEmpty(p.PartyLabel) && p.PartyLabel != "SOLO")
                groups.Add(p.PartyLabel);
            else
                solo++;
        }

        AllySummaryText = $"{groups.Count} {Loc.T("groups_label")} | {solo} {Loc.T("solo_label")}";
    }

    private void OnAgentLockedFromWorker(string agentName)
    {
        _dispatcher.TryEnqueue(() =>
        {
            _isLockedInCurrentMatch = true;
            _lockedAgentInCurrentMatch = agentName;
            RefreshLockUiState();
            if (!_lockedNotifiedForCurrentMatch)
            {
                _lockedNotifiedForCurrentMatch = true;
                PushToast($"{agentName.ToUpperInvariant()} {Loc.T("btn_locked")}!", ToastSeverity.Success);
            }
        });
    }

    private void OnLanguageChanged()
    {
        OnPropertyChanged(nameof(ConnectionStatusText));
        OnPropertyChanged(nameof(PhaseBadgeText));
        OnPropertyChanged(nameof(AgentSelectionTitle));
        OnPropertyChanged(nameof(AllyTeamTitle));
        OnPropertyChanged(nameof(EnemySquadTitle));
        OnPropertyChanged(nameof(ScanningTitle));
        OnPropertyChanged(nameof(WaitingDataSubtitle));
        OnPropertyChanged(nameof(LockAutoResetNote));
        OnPropertyChanged(nameof(StealthActiveBadge));
        OnPropertyChanged(nameof(StealthButtonText));
        OnPropertyChanged(nameof(LangLabel));
        RefreshLockUiState();

        if (_lastSnapshot is not null)
            ApplySnapshot(_lastSnapshot);
    }

    private void RefreshLockUiState()
    {
        OnPropertyChanged(nameof(LockButtonText));
        OnPropertyChanged(nameof(CanClickLockButton));
        OnPropertyChanged(nameof(LockStatusText));
        OnPropertyChanged(nameof(LockStatusBrush));
        OnPropertyChanged(nameof(LockSpinnerVisible));
        OnPropertyChanged(nameof(LockAutoResetNoteVisible));
    }

    public void PushToast(string message, ToastSeverity severity)
    {
        var brush = severity switch
        {
            ToastSeverity.Success => UiColorHelper.BrushFromHex("#00F591"),
            ToastSeverity.Error => UiColorHelper.BrushFromHex("#FF4655"),
            ToastSeverity.Warning => UiColorHelper.BrushFromHex("#FFB800"),
            _ => UiColorHelper.BrushFromHex("#38BDF8")
        };

        var item = new ToastItem { Message = message, AccentBrush = brush };
        Toasts.Add(item);
        while (Toasts.Count > 4)
            Toasts.RemoveAt(0);

        _ = Task.Run(async () =>
        {
            await Task.Delay(4200).ConfigureAwait(false);
            _dispatcher.TryEnqueue(() => Toasts.Remove(item));
        });
    }

    public void Dispose()
    {
        Loc.LanguageChanged -= OnLanguageChanged;
        _autoLock.AgentLocked -= OnAgentLockedFromWorker;
        try { _pollCts?.Cancel(); } catch { }
        _pollCts?.Dispose();
    }
}
