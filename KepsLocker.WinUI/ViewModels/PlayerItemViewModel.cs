using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Models;
using KepsLocker.WinUI.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using UiColorHelper = KepsLocker.WinUI.Helpers.ColorHelper;

namespace KepsLocker.WinUI.ViewModels;

public sealed class QuickSkinItemViewModel
{
    public string WeaponKey { get; init; } = "";
    public string SkinName { get; init; } = "-";
    public string IconUrl { get; init; } = "";
    public bool HasIcon => !string.IsNullOrEmpty(IconUrl) && SkinName != "-";
}

public sealed class WeaponCardViewModel
{
    public required string WeaponName { get; init; }
    public required string Category { get; init; }
    public required string CategoryName { get; init; }
    public required string SkinName { get; init; }
    public required string IconUrl { get; init; }
    public required string BadgeText { get; init; }
    public bool IsMelee { get; init; }
    public bool IsPremium { get; init; }

    public Brush BorderBrush => IsMelee
        ? UiColorHelper.BrushFromHex("#FFB100", 110)
        : IsPremium
            ? UiColorHelper.BrushFromHex("#00F591", 95)
            : UiColorHelper.BrushFromHex("#FFFFFF", 20);

    public Brush AccentStripBrush => IsMelee
        ? UiColorHelper.BrushFromHex("#FFB100")
        : IsPremium
            ? UiColorHelper.BrushFromHex("#00F591")
            : UiColorHelper.BrushFromHex("#FFFFFF", 40);

    public Brush CardBackground => IsMelee
        ? UiColorHelper.BrushFromHex("#FFB100", 16)
        : IsPremium
            ? UiColorHelper.BrushFromHex("#00F591", 12)
            : UiColorHelper.BrushFromHex("#FFFFFF", 8);

    public Brush BadgeBackground => IsMelee
        ? UiColorHelper.BrushFromHex("#FFB100", 45)
        : IsPremium
            ? UiColorHelper.BrushFromHex("#00F591", 38)
            : UiColorHelper.BrushFromHex("#FFFFFF", 14);

    public Brush BadgeForeground => IsMelee
        ? UiColorHelper.BrushFromHex("#FFB100")
        : IsPremium
            ? UiColorHelper.BrushFromHex("#00F591")
            : UiColorHelper.BrushFromHex("#8899AA");
}

public sealed class PlayerItemViewModel
{
    public PlayerMatchInfo Source { get; }
    private readonly LocalizationService _loc;

    public PlayerItemViewModel(PlayerMatchInfo source, LocalizationService loc)
    {
        Source = source;
        _loc = loc;
        BuildQuickDeck();
    }

    public string Puuid => Source.Puuid;
    public bool IsMe => Source.IsMe;
    public bool IsAlly => Source.IsAlly;
    public bool IsLocked => Source.IsLocked;
    public bool IsSelecting => Source.Agent == "SELECTING";

    public string DisplayName
    {
        get
        {
            var raw = _loc.IsEnglish ? Source.NameEn : Source.NameTr;
            if (Source.IsHiddenName) return _loc.T("hidden_player");
            var idx = raw.IndexOf('#');
            return idx > 0 ? raw[..idx] : raw;
        }
    }

    public string TagLine
    {
        get
        {
            if (Source.IsHiddenName) return "";
            var raw = _loc.IsEnglish ? Source.NameEn : Source.NameTr;
            var idx = raw.IndexOf('#');
            return idx >= 0 ? raw[idx..] : "";
        }
    }

    public string FullDisplayName => string.IsNullOrEmpty(TagLine) ? DisplayName : $"{DisplayName}{TagLine}";

    public string AgentDisplayName =>
        Source.Agent is "SELECTING" or "UNKNOWN" ? _loc.T("selecting_agent") : Source.Agent.ToUpperInvariant();

    public string AgentImageUrl =>
        IsSelecting || string.IsNullOrEmpty(Source.AgentImageUrl)
            ? ValorantConstants.MysteryAgentIconUrl
            : Source.AgentImageUrl;

    public Visibility MysteryVisible => IsSelecting ? Visibility.Visible : Visibility.Collapsed;
    public Visibility AgentImageVisible => IsSelecting ? Visibility.Collapsed : Visibility.Visible;

    public string RankName => _loc.IsEnglish ? Source.RankEn : Source.RankTr;
    public string RankImageUrl => Source.RankImageUrl;
    public bool HasRankImage => !string.IsNullOrEmpty(Source.RankImageUrl);
    public Visibility RankImageVisible => HasRankImage ? Visibility.Visible : Visibility.Collapsed;

    public string KpText => RankName != "Unranked" ? $"{Source.Kp} KP" : "";
    public Visibility KpVisible => !string.IsNullOrEmpty(KpText) ? Visibility.Visible : Visibility.Collapsed;
    public Brush KpBrush => (Source.Tier >= 24)
        ? UiColorHelper.BrushFromHex("#FFB100")
        : UiColorHelper.BrushFromHex("#8896A6");

    public string PeakRankName => _loc.IsEnglish ? Source.PeakRankEn : Source.PeakRankTr;
    public string PeakRankImageUrl => Source.PeakRankImageUrl;
    public bool HasPeakRank => !string.IsNullOrWhiteSpace(PeakRankName) &&
                               PeakRankName is not ("Unranked" or "Bilinmiyor" or "Unknown");
    public Visibility PeakVisible => HasPeakRank ? Visibility.Visible : Visibility.Collapsed;
    public Visibility PeakImageVisible => HasPeakRank && !string.IsNullOrEmpty(PeakRankImageUrl) ? Visibility.Visible : Visibility.Collapsed;
    public string ModalPeakText => $"{_loc.T("peak_rank")}: {PeakRankName}";

    public bool IsLevelHidden => Source.Level <= 0 || Source.HideLevel;
    public string LevelText => IsLevelHidden ? "-" : Source.Level.ToString();
    public string ModalLevelText => IsLevelHidden ? $"LVL {_loc.T("hidden_level")}" : $"LVL {Source.Level}";

    public bool ShowPartyTag => Source.IsAlly && Source.IsPremade && !string.IsNullOrEmpty(Source.PartyLabel) && Source.PartyLabel != "SOLO";
    public Visibility PartyTagVisible => ShowPartyTag ? Visibility.Visible : Visibility.Collapsed;
    public string PartyLabel => Source.PartyLabel;
    public Brush PartyForeground => UiColorHelper.BrushFromHex(Source.PartyColor);
    public Brush PartyBackground => UiColorHelper.BrushFromHex(Source.PartyColor, 26);
    public Brush PartyBorder => UiColorHelper.BrushFromHex(Source.PartyColor, 95);

    public string ModalPartyText => ShowPartyTag
        ? $"{_loc.T("party_group")} ({Source.PartyLabel})"
        : _loc.T("party_solo");

    public string ModalRankText => RankName != "Unranked" ? $"{RankName} ({Source.Kp} KP)" : RankName;
    public string ModalPremiumText => $"★ {Source.PremiumCount} {_loc.T("special_skins")}";
    public string InspectHintText => _loc.T("inspect_hint");

    public Brush RowAccentBrush => Source.IsAlly
        ? UiColorHelper.BrushFromHex("#00F591")
        : UiColorHelper.BrushFromHex("#FF4655");

    public Brush RowBackground => Source.IsAlly
        ? UiColorHelper.BrushFromHex("#00F591", Source.IsMe ? (byte)26 : (byte)15)
        : UiColorHelper.BrushFromHex("#FF4655", (byte)15);

    public Thickness RowLeftAccentThickness => Source.IsMe ? new Thickness(5, 0, 0, 0) : new Thickness(3, 0, 0, 0);

    public Brush NameBrush => Source.IsMe
        ? UiColorHelper.BrushFromHex("#FF4655")
        : Source.IsHiddenName
            ? UiColorHelper.BrushFromHex("#94A3B8")
            : new SolidColorBrush(Colors.White);

    public List<QuickSkinItemViewModel> QuickDeck { get; private set; } = [];

    private void BuildQuickDeck()
    {
        var keys = new[] { "Vandal", "Phantom", "Ghost", "Operator", "Sheriff" };
        var list = new List<QuickSkinItemViewModel>(5);
        foreach (var k in keys)
        {
            if (Source.QuickSkins.TryGetValue(k, out var val))
            {
                list.Add(new QuickSkinItemViewModel
                {
                    WeaponKey = k,
                    SkinName = _loc.IsEnglish ? val.En : val.Tr,
                    IconUrl = val.Icon
                });
            }
            else
            {
                list.Add(new QuickSkinItemViewModel { WeaponKey = k, SkinName = "-" });
            }
        }
        QuickDeck = list;
    }

    public List<WeaponCardViewModel> BuildWeaponCards(string filter)
    {
        var items = Source.AllWeapons.AsEnumerable();
        items = filter switch
        {
            "premium" => items.Where(w => w.IsPremium || w.IsMelee),
            "melee" => items.Where(w => w.IsMelee),
            "rifle" => items.Where(w => w.Category == "rifle"),
            "sidearm" => items.Where(w => w.Category == "sidearm"),
            _ => items
        };

        return items.Select(w => new WeaponCardViewModel
        {
            WeaponName = (_loc.IsEnglish ? w.WeaponNameEn : w.WeaponNameTr).ToUpperInvariant(),
            Category = w.Category,
            CategoryName = _loc.IsEnglish ? w.CategoryNameEn : w.CategoryNameTr,
            SkinName = _loc.IsEnglish ? w.SkinNameEn : w.SkinNameTr,
            IconUrl = string.IsNullOrEmpty(w.IconUrl) ? ValorantConstants.FallbackMeleeIconUrl : w.IconUrl,
            IsMelee = w.IsMelee,
            IsPremium = w.IsPremium,
            BadgeText = w.IsMelee
                ? _loc.T("badge_knife")
                : w.IsPremium
                    ? _loc.T("badge_premium")
                    : _loc.T("badge_standard")
        }).ToList();
    }
}
