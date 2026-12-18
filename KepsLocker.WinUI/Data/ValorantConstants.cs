using KepsLocker.WinUI.Models;

namespace KepsLocker.WinUI.Data;

public static class ValorantConstants
{
    public const string DiscordClientId = "1521660514139115610";
    public const string DiscordInviteUrl = "https://discord.gg/kxdthnYHUP";
    public const string GitHubRepoUrl = "https://github.com/kepscoder/KepsLocker";
    public const string LogoRemoteUrl = "https://raw.githubusercontent.com/kepscoder/KepsLocker/main/KepsLocker.WinUI/Assets/app.png";

    public const string DefaultMapSplashUrl = "https://media.valorant-api.com/maps/2c9d57ec-4431-9c5e-2939-8f9ef6dd5cba/splash.png";
    public const string MysteryAgentBustUrl = "https://media.valorant-api.com/agents/add6443a-4571-4c46-bd0a-ce87ee364b67/bustportrait.png";
    public const string MysteryAgentIconUrl = "https://media.valorant-api.com/agents/add6443a-4571-4c46-bd0a-ce87ee364b67/displayicon.png";
    public const string FallbackMeleeIconUrl = "https://media.valorant-api.com/weapons/2f59173c-4bed-4c60-ba37-647314299aa2/displayicon.png";

    public const string RiotUserAgent = "RiotClient/43.0.1.4393933.4384232 rso-auth (Windows;10;;Professional, x64)";
    public const string RiotClientPlatform = "ewogICAgInBsYXRmb3JtVHlwZSI6ICJQQyIsCiAgICAicGxhdGZvcm1PUyI6ICJXaW5kb3dzIiwKICAgICJwbGF0Zm9ybU9TVmVyc2lvbiI6ICIxMC4wLjI2MjAwLjEuMjU2LjY0Yml0IiwKICAgICJwbGF0Zm9ybUNoaXBzZXQiOiAiVW5rbm93biIKfQ==";

    public static readonly string[] PartyColorsPalette =
    [
        "#8b5cf6", "#06b6d4", "#f59e0b", "#ec4899", "#10b981", "#3b82f6"
    ];

    public static readonly IReadOnlyList<AgentInfo> DefaultPlayableAgents =
    [
        new() { Name = "Jett", Uuid = "add6443a-41bd-e414-f6ad-e58d267f4e95", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/add6443a-41bd-e414-f6ad-e58d267f4e95/displayicon.png" },
        new() { Name = "Reyna", Uuid = "a3bfb853-43b2-7238-a4f1-ad90e9e46bcc", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/a3bfb853-43b2-7238-a4f1-ad90e9e46bcc/displayicon.png" },
        new() { Name = "Raze", Uuid = "f94c3b30-42be-e959-889c-5aa313dba261", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/f94c3b30-42be-e959-889c-5aa313dba261/displayicon.png" },
        new() { Name = "Phoenix", Uuid = "eb93336a-449b-9c1b-0a54-a891f7921d69", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/eb93336a-449b-9c1b-0a54-a891f7921d69/displayicon.png" },
        new() { Name = "Yoru", Uuid = "7f94d92c-4234-0a36-9646-3a87eb8b5c89", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/7f94d92c-4234-0a36-9646-3a87eb8b5c89/displayicon.png" },
        new() { Name = "Neon", Uuid = "bb2a4828-46eb-8cd1-e765-15848195d751", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/bb2a4828-46eb-8cd1-e765-15848195d751/displayicon.png" },
        new() { Name = "Iso", Uuid = "0e38b510-41a8-5780-5e8f-568b2a4f2d6c", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/0e38b510-41a8-5780-5e8f-568b2a4f2d6c/displayicon.png" },
        new() { Name = "Waylay", Uuid = "df1cb487-4902-002e-5c17-d28e83e78588", Role = "Düellocu", IconUrl = "https://media.valorant-api.com/agents/df1cb487-4902-002e-5c17-d28e83e78588/displayicon.png" },
        new() { Name = "Omen", Uuid = "8e253930-4c05-31dd-1b6c-968525494517", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/8e253930-4c05-31dd-1b6c-968525494517/displayicon.png" },
        new() { Name = "Clove", Uuid = "1dbf2edd-4729-0984-3115-daa5eed44993", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/1dbf2edd-4729-0984-3115-daa5eed44993/displayicon.png" },
        new() { Name = "Brimstone", Uuid = "9f0d8ba9-4140-b941-57d3-a7ad57c6b417", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/9f0d8ba9-4140-b941-57d3-a7ad57c6b417/displayicon.png" },
        new() { Name = "Viper", Uuid = "707eab51-4836-f488-046a-cda6bf494859", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/707eab51-4836-f488-046a-cda6bf494859/displayicon.png" },
        new() { Name = "Astra", Uuid = "41fb69c1-4189-7b37-f117-bcaf1e96f1bf", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/41fb69c1-4189-7b37-f117-bcaf1e96f1bf/displayicon.png" },
        new() { Name = "Harbor", Uuid = "95b78ed7-4637-86d9-7e41-71ba8c293152", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/95b78ed7-4637-86d9-7e41-71ba8c293152/displayicon.png" },
        new() { Name = "Miks", Uuid = "7c8a4701-4de6-9355-b254-e09bc2a34b72", Role = "Kontrol Uzmanı", IconUrl = "https://media.valorant-api.com/agents/7c8a4701-4de6-9355-b254-e09bc2a34b72/displayicon.png" },
        new() { Name = "Sova", Uuid = "320b2a48-4d9b-a075-30f1-1f93a9b638fa", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/320b2a48-4d9b-a075-30f1-1f93a9b638fa/displayicon.png" },
        new() { Name = "Fade", Uuid = "dade69b4-4f5a-8528-247b-219e5a1facd6", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/dade69b4-4f5a-8528-247b-219e5a1facd6/displayicon.png" },
        new() { Name = "Breach", Uuid = "5f8d3a7f-467b-97f3-062c-13acf203c006", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/5f8d3a7f-467b-97f3-062c-13acf203c006/displayicon.png" },
        new() { Name = "Skye", Uuid = "6f2a04ca-43e0-be17-7f36-b3908627744d", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/6f2a04ca-43e0-be17-7f36-b3908627744d/displayicon.png" },
        new() { Name = "KAY/O", Uuid = "601dbbe7-43ce-be57-2a40-4abd24953621", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/601dbbe7-43ce-be57-2a40-4abd24953621/displayicon.png" },
        new() { Name = "Gekko", Uuid = "e370fa57-4757-3604-3648-499e1f642d3f", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/e370fa57-4757-3604-3648-499e1f642d3f/displayicon.png" },
        new() { Name = "Tejo", Uuid = "b444168c-4e35-8076-db47-ef9bf368f384", Role = "Öncü", IconUrl = "https://media.valorant-api.com/agents/b444168c-4e35-8076-db47-ef9bf368f384/displayicon.png" },
        new() { Name = "Killjoy", Uuid = "1e58de9c-4950-5125-93e9-a0aee9f98746", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/1e58de9c-4950-5125-93e9-a0aee9f98746/displayicon.png" },
        new() { Name = "Cypher", Uuid = "117ed9e3-49f3-6512-3ccf-0cada7e3823b", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/117ed9e3-49f3-6512-3ccf-0cada7e3823b/displayicon.png" },
        new() { Name = "Sage", Uuid = "569fdd95-4d10-43ab-ca70-79becc718b46", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/569fdd95-4d10-43ab-ca70-79becc718b46/displayicon.png" },
        new() { Name = "Chamber", Uuid = "22697a3d-45bf-8dd7-4fec-84a9e28c69d7", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/22697a3d-45bf-8dd7-4fec-84a9e28c69d7/displayicon.png" },
        new() { Name = "Deadlock", Uuid = "cc8b64c8-4b25-4ff9-6e7f-37b4da43d235", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/cc8b64c8-4b25-4ff9-6e7f-37b4da43d235/displayicon.png" },
        new() { Name = "Vyse", Uuid = "efba5359-4016-a1e5-7626-b1ae76895940", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/efba5359-4016-a1e5-7626-b1ae76895940/displayicon.png" },
        new() { Name = "Veto", Uuid = "92eeef5d-43b5-1d4a-8d03-b3927a09034b", Role = "Gözcü", IconUrl = "https://media.valorant-api.com/agents/92eeef5d-43b5-1d4a-8d03-b3927a09034b/displayicon.png" }
    ];

    public static readonly Dictionary<string, string> ValMaps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/Game/Maps/Ascent/Ascent"] = "Ascent",
        ["/Game/Maps/Bonsai/Bonsai"] = "Split",
        ["/Game/Maps/Duality/Duality"] = "Bind",
        ["/Game/Maps/Foxtrot/Foxtrot"] = "Breeze",
        ["/Game/Maps/Canyon/Canyon"] = "Fracture",
        ["/Game/Maps/Triad/Triad"] = "Haven",
        ["/Game/Maps/Port/Port"] = "Icebox",
        ["/Game/Maps/Jam/Jam"] = "Lotus",
        ["/Game/Maps/Pitt/Pitt"] = "Pearl",
        ["/Game/Maps/Duality/Split"] = "Split",
        ["/Game/Maps/Jungle/Sunset"] = "Sunset",
        ["/Game/Maps/Jungle/Jungle"] = "Sunset",
        ["/Game/Maps/Jungle/Juliet"] = "Sunset",
        ["/Game/Maps/Juliet/Juliet"] = "Sunset",
        ["/Game/Maps/Juliet/Sunset"] = "Sunset",
        ["Juliet"] = "Sunset",
        ["Juliett"] = "Sunset",
        ["Jungle"] = "Sunset",
        ["/Game/Maps/Juliett/Juliett"] = "Sunset",
        ["/Game/Maps/Rook/Rook"] = "Corrode",
        ["/Game/Maps/Infinity/Infinity"] = "Abyss",
        ["/Game/Maps/Extraction/Abyss"] = "Abyss",
        ["/Game/Maps/Corrode/Corrode"] = "Abyss",
        ["/Game/Maps/Plummet/Plummet"] = "Summit",
        ["/Game/Maps/Plummet/Summit"] = "Summit",
        ["Plummet"] = "Summit",
        ["Summit"] = "Summit",
        ["/Game/Maps/HURM/HURM_P/HURM_P"] = "District (TDM)",
        ["/Game/Maps/HURM/HURM_Q/HURM_Q"] = "Piazza (TDM)",
        ["/Game/Maps/HURM/HURM_R/HURM_R"] = "Kasbah (TDM)",
        ["/Game/Maps/HURM/HURM_S/HURM_S"] = "Drift (TDM)",
        ["/Game/Maps/HURM/HURM_T/HURM_T"] = "Corrode (TDM)"
    };

    public static readonly Dictionary<int, string> RankNamesTr = new()
    {
        [0] = "Unranked", [1] = "Unranked", [2] = "Unranked",
        [3] = "Demir 1", [4] = "Demir 2", [5] = "Demir 3",
        [6] = "Bronz 1", [7] = "Bronz 2", [8] = "Bronz 3",
        [9] = "Gümüş 1", [10] = "Gümüş 2", [11] = "Gümüş 3",
        [12] = "Altın 1", [13] = "Altın 2", [14] = "Altın 3",
        [15] = "Platin 1", [16] = "Platin 2", [17] = "Platin 3",
        [18] = "Elmas 1", [19] = "Elmas 2", [20] = "Elmas 3",
        [21] = "Yüce 1", [22] = "Yüce 2", [23] = "Yüce 3",
        [24] = "İmmo 1", [25] = "İmmo 2", [26] = "İmmo 3",
        [27] = "Radyant"
    };

    public static readonly Dictionary<int, string> RankNamesEn = new()
    {
        [0] = "Unranked", [1] = "Unranked", [2] = "Unranked",
        [3] = "Iron 1", [4] = "Iron 2", [5] = "Iron 3",
        [6] = "Bronze 1", [7] = "Bronze 2", [8] = "Bronze 3",
        [9] = "Silver 1", [10] = "Silver 2", [11] = "Silver 3",
        [12] = "Gold 1", [13] = "Gold 2", [14] = "Gold 3",
        [15] = "Platinum 1", [16] = "Platinum 2", [17] = "Platinum 3",
        [18] = "Diamond 1", [19] = "Diamond 2", [20] = "Diamond 3",
        [21] = "Ascendant 1", [22] = "Ascendant 2", [23] = "Ascendant 3",
        [24] = "Immortal 1", [25] = "Immortal 2", [26] = "Immortal 3",
        [27] = "Radiant"
    };

    public static readonly IReadOnlyList<WeaponDef> AllWeaponsDef =
    [
        new() { Prefixes = ["2f59173c"], NameTr = "Bıçak", NameEn = "Melee", Category = "melee", CategoryNameTr = "Yakın Dövüş", CategoryNameEn = "Melee" },
        new() { Prefixes = ["9c82e19d"], NameTr = "Vandal", NameEn = "Vandal", Category = "rifle", CategoryNameTr = "Tüfek", CategoryNameEn = "Rifle" },
        new() { Prefixes = ["ee8e8d15"], NameTr = "Phantom", NameEn = "Phantom", Category = "rifle", CategoryNameTr = "Tüfek", CategoryNameEn = "Rifle" },
        new() { Prefixes = ["8db0a1bf"], NameTr = "Warden", NameEn = "Warden", Category = "rifle", CategoryNameTr = "Tüfek", CategoryNameEn = "Rifle" },
        new() { Prefixes = ["ae3de142"], NameTr = "Bulldog", NameEn = "Bulldog", Category = "rifle", CategoryNameTr = "Tüfek", CategoryNameEn = "Rifle" },
        new() { Prefixes = ["4ade7faa"], NameTr = "Guardian", NameEn = "Guardian", Category = "rifle", CategoryNameTr = "Tüfek", CategoryNameEn = "Rifle" },
        new() { Prefixes = ["29a0cfab"], NameTr = "Classic", NameEn = "Classic", Category = "sidearm", CategoryNameTr = "Tabanca", CategoryNameEn = "Sidearm" },
        new() { Prefixes = ["1baa85b4"], NameTr = "Ghost", NameEn = "Ghost", Category = "sidearm", CategoryNameTr = "Tabanca", CategoryNameEn = "Sidearm" },
        new() { Prefixes = ["e336c6b8"], NameTr = "Sheriff", NameEn = "Sheriff", Category = "sidearm", CategoryNameTr = "Tabanca", CategoryNameEn = "Sidearm" },
        new() { Prefixes = ["44d4e95c", "44d4a956"], NameTr = "Frenzy", NameEn = "Frenzy", Category = "sidearm", CategoryNameTr = "Tabanca", CategoryNameEn = "Sidearm" },
        new() { Prefixes = ["42da8ccc", "42da8cee"], NameTr = "Shorty", NameEn = "Shorty", Category = "sidearm", CategoryNameTr = "Tabanca", CategoryNameEn = "Sidearm" },
        new() { Prefixes = ["a03b24d3"], NameTr = "Operator", NameEn = "Operator", Category = "sniper", CategoryNameTr = "Keskin Nişancı", CategoryNameEn = "Sniper" },
        new() { Prefixes = ["5f0aaf7a", "5f0aaf3a"], NameTr = "Outlaw", NameEn = "Outlaw", Category = "sniper", CategoryNameTr = "Keskin Nişancı", CategoryNameEn = "Sniper" },
        new() { Prefixes = ["c4883e50"], NameTr = "Marshal", NameEn = "Marshal", Category = "sniper", CategoryNameTr = "Keskin Nişancı", CategoryNameEn = "Sniper" },
        new() { Prefixes = ["462080d1", "46982852"], NameTr = "Spectre", NameEn = "Spectre", Category = "smg", CategoryNameTr = "Hafif Makineli", CategoryNameEn = "SMG" },
        new() { Prefixes = ["f7e1b454"], NameTr = "Stinger", NameEn = "Stinger", Category = "smg", CategoryNameTr = "Hafif Makineli", CategoryNameEn = "SMG" },
        new() { Prefixes = ["ec845bf4", "ec84293c"], NameTr = "Judge", NameEn = "Judge", Category = "shotgun", CategoryNameTr = "Pompalı", CategoryNameEn = "Shotgun" },
        new() { Prefixes = ["910be174"], NameTr = "Bucky", NameEn = "Bucky", Category = "shotgun", CategoryNameTr = "Pompalı", CategoryNameEn = "Shotgun" },
        new() { Prefixes = ["63e6c2b6"], NameTr = "Odin", NameEn = "Odin", Category = "heavy", CategoryNameTr = "Ağır Silah", CategoryNameEn = "Heavy" },
        new() { Prefixes = ["55d8a0f4"], NameTr = "Ares", NameEn = "Ares", Category = "heavy", CategoryNameTr = "Ağır Silah", CategoryNameEn = "Heavy" }
    ];

    public static string ResolveMapName(string? mapId)
    {
        if (string.IsNullOrWhiteSpace(mapId)) return "";
        if (ValMaps.TryGetValue(mapId, out var mapped)) return mapped;
        return mapId.Contains('/') ? mapId.Split('/')[^1] : mapId;
    }

    public static string HealUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        if (url.Contains("valorant-api.com", StringComparison.OrdinalIgnoreCase) &&
            !url.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return (url.EndsWith('/') ? url : url + "/") + "displayicon.png";
        }
        return url;
    }
}
