using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KepsLocker.WinUI.Models;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public enum LaunchMode
{
    Normal,
    StealthWithDashboard,
    StealthOnly
}

public enum MatchPhase
{
    Waiting,
    Pregame,
    Ingame,
    MatchEnd
}

public enum ToastSeverity
{
    Info,
    Success,
    Warning,
    Error
}

public sealed class AgentInfo
{
    public required string Name { get; init; }
    public required string Uuid { get; init; }
    public required string Role { get; init; }
    public required string IconUrl { get; init; }
}

public sealed class SkinCacheEntry
{
    public required string TrName { get; init; }
    public required string EnName { get; init; }
    public required string IconUrl { get; init; }
}

public sealed class WeaponDef
{
    public required string[] Prefixes { get; init; }
    public required string NameTr { get; init; }
    public required string NameEn { get; init; }
    public required string Category { get; init; }
    public required string CategoryNameTr { get; init; }
    public required string CategoryNameEn { get; init; }
}

public sealed class WeaponSkinEntry
{
    public required string WeaponNameTr { get; init; }
    public required string WeaponNameEn { get; init; }
    public required string Category { get; init; }
    public required string CategoryNameTr { get; init; }
    public required string CategoryNameEn { get; init; }
    public required string SkinNameTr { get; init; }
    public required string SkinNameEn { get; init; }
    public required string IconUrl { get; init; }
    public bool IsPremium { get; init; }
    public bool IsMelee => Category == "melee";
}

public sealed class QuickSkinSlot
{
    public required string WeaponKey { get; init; }
    public required string SkinName { get; init; }
    public required string IconUrl { get; init; }
    public bool IsLoading { get; init; }
}

public sealed class PlayerMatchInfo
{
    public string Puuid { get; set; } = "";
    public string NameTr { get; set; } = "Gizli";
    public string NameEn { get; set; } = "Hidden";
    public bool IsHiddenName { get; set; }
    public bool IsIncognito { get; set; }
    public bool HideLevel { get; set; }
    public bool IsMe { get; set; }
    public string Agent { get; set; } = "SELECTING";
    public string AgentUuid { get; set; } = "";
    public string AgentImageUrl { get; set; } = "";
    public bool IsLocked { get; set; }
    public int Level { get; set; }
    public int Tier { get; set; }
    public int Kp { get; set; }
    public string RankTr { get; set; } = "Unranked";
    public string RankEn { get; set; } = "Unranked";
    public string RankImageUrl { get; set; } = "";
    public int PeakTier { get; set; }
    public string PeakRankTr { get; set; } = "Unranked";
    public string PeakRankEn { get; set; } = "Unranked";
    public string PeakRankImageUrl { get; set; } = "";
    public string TeamId { get; set; } = "";
    public string PartyId { get; set; } = "";
    public string PartyLabel { get; set; } = "SOLO";
    public string PartyColor { get; set; } = "";
    public bool IsPremade { get; set; }
    public bool IsAlly { get; set; }
    public int PremiumCount { get; set; }
    public List<WeaponSkinEntry> AllWeapons { get; set; } = [];
    public Dictionary<string, (string Tr, string En, string Icon)> QuickSkins { get; set; } = new();
}

public sealed class LiveScoreInfo
{
    public int AllyScore { get; set; }
    public int EnemyScore { get; set; }
    public string MapName { get; set; } = "";
    public string QueueId { get; set; } = "";
    public bool IsCompetitive { get; set; }
}

public sealed class MatchSnapshot
{
    public bool IsConnected { get; init; }
    public string Region { get; init; } = "";
    public string Puuid { get; init; } = "";
    public MatchPhase Phase { get; init; } = MatchPhase.Waiting;
    public string MapName { get; init; } = "";
    public string MapSplashUrl { get; init; } = "";
    public LiveScoreInfo? LiveScore { get; init; }
    public List<PlayerMatchInfo> Allies { get; init; } = [];
    public List<PlayerMatchInfo> Enemies { get; init; } = [];
}
