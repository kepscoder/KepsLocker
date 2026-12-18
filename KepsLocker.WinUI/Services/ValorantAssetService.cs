using System.Collections.Concurrent;
using System.Net.Http;
using System.Text.Json;
using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Models;

namespace KepsLocker.WinUI.Services;

public sealed class ValorantAssetService
{
    private readonly HttpClient _http;

    public ConcurrentDictionary<string, SkinCacheEntry> SkinCache { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<int, string> RankAssets { get; } = new();
    public ConcurrentDictionary<string, string> AgentAssets { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> WeaponAssets { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> MapSplashAssets { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<AgentInfo> Agents { get; private set; } = ValorantConstants.DefaultPlayableAgents;
    public IReadOnlyDictionary<string, string> AgentNameToUuid { get; private set; } =
        ValorantConstants.DefaultPlayableAgents.ToDictionary(a => a.Name, a => a.Uuid, StringComparer.OrdinalIgnoreCase);

    public bool IsLoaded { get; private set; }

    public ValorantAssetService()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await Task.WhenAll(
            FetchDualLanguageSkinsAsync(ct),
            FetchWeaponAssetsAsync(ct),
            FetchRankAssetsAsync(ct),
            FetchAgentsAsync(ct),
            FetchMapAssetsAsync(ct)
        ).ConfigureAwait(false);

        IsLoaded = true;
    }

    private async Task FetchDualLanguageSkinsAsync(CancellationToken ct)
    {
        try
        {
            var trTask = _http.GetStringAsync("https://valorant-api.com/v1/weapons/skins?language=tr-TR", ct);
            var enTask = _http.GetStringAsync("https://valorant-api.com/v1/weapons/skins?language=en-US", ct);
            await Task.WhenAll(trTask, enTask).ConfigureAwait(false);

            using var trDoc = JsonDocument.Parse(trTask.Result);
            using var enDoc = JsonDocument.Parse(enTask.Result);

            var enMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (enDoc.RootElement.TryGetProperty("data", out var enData))
            {
                foreach (var skin in enData.EnumerateArray())
                {
                    var uuid = skin.TryGetProperty("uuid", out var u) ? u.GetString() : null;
                    var name = skin.TryGetProperty("displayName", out var n) ? n.GetString() : null;
                    if (!string.IsNullOrEmpty(uuid) && !string.IsNullOrEmpty(name))
                        enMap[uuid] = name;
                }
            }

            if (trDoc.RootElement.TryGetProperty("data", out var trData))
            {
                foreach (var skinTr in trData.EnumerateArray())
                {
                    var uuid = skinTr.TryGetProperty("uuid", out var u) ? u.GetString() : null;
                    if (string.IsNullOrEmpty(uuid)) continue;

                    var nameTr = skinTr.TryGetProperty("displayName", out var nt) ? nt.GetString() ?? "Standart" : "Standart";
                    var nameEn = enMap.TryGetValue(uuid, out var ne) ? ne : nameTr;

                    var icon = ValorantConstants.HealUrl(skinTr.TryGetProperty("displayIcon", out var di) ? di.GetString() : null);

                    if (string.IsNullOrEmpty(icon) && skinTr.TryGetProperty("levels", out var levelsForIcon))
                    {
                        foreach (var lvl in levelsForIcon.EnumerateArray())
                        {
                            var lvlIcon = lvl.TryGetProperty("displayIcon", out var ldi) ? ldi.GetString() : null;
                            if (string.IsNullOrEmpty(lvlIcon) && lvl.TryGetProperty("fullRender", out var lfr))
                                lvlIcon = lfr.GetString();
                            icon = ValorantConstants.HealUrl(lvlIcon);
                            if (!string.IsNullOrEmpty(icon)) break;
                        }
                    }

                    var baseEntry = new SkinCacheEntry { TrName = nameTr, EnName = nameEn, IconUrl = icon };
                    SkinCache[uuid] = baseEntry;

                    if (skinTr.TryGetProperty("levels", out var levels))
                    {
                        foreach (var lvl in levels.EnumerateArray())
                        {
                            var lUuid = lvl.TryGetProperty("uuid", out var lu) ? lu.GetString() : null;
                            if (string.IsNullOrEmpty(lUuid)) continue;
                            var lIcon = ValorantConstants.HealUrl(lvl.TryGetProperty("displayIcon", out var ldi) ? ldi.GetString() : null);
                            SkinCache[lUuid] = new SkinCacheEntry
                            {
                                TrName = nameTr,
                                EnName = nameEn,
                                IconUrl = string.IsNullOrEmpty(lIcon) ? icon : lIcon
                            };
                        }
                    }

                    if (skinTr.TryGetProperty("chromas", out var chromas))
                    {
                        foreach (var chr in chromas.EnumerateArray())
                        {
                            var cUuid = chr.TryGetProperty("uuid", out var cu) ? cu.GetString() : null;
                            if (string.IsNullOrEmpty(cUuid)) continue;
                            var cIcon = ValorantConstants.HealUrl(chr.TryGetProperty("displayIcon", out var cdi) ? cdi.GetString() : null);
                            if (string.IsNullOrEmpty(cIcon) && chr.TryGetProperty("fullRender", out var cfr))
                                cIcon = ValorantConstants.HealUrl(cfr.GetString());
                            SkinCache[cUuid] = new SkinCacheEntry
                            {
                                TrName = nameTr,
                                EnName = nameEn,
                                IconUrl = string.IsNullOrEmpty(cIcon) ? icon : cIcon
                            };
                        }
                    }
                }
            }
        }
        catch
        {
            // Fallback gracefully if offline or rate-limited
        }
    }

    private async Task FetchWeaponAssetsAsync(CancellationToken ct)
    {
        try
        {
            var json = await _http.GetStringAsync("https://valorant-api.com/v1/weapons", ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data)) return;

            foreach (var w in data.EnumerateArray())
            {
                var uuid = w.TryGetProperty("uuid", out var u) ? u.GetString() : null;
                var icon = ValorantConstants.HealUrl(w.TryGetProperty("displayIcon", out var di) ? di.GetString() : null);
                if (!string.IsNullOrEmpty(uuid) && uuid.Length >= 8 && !string.IsNullOrEmpty(icon))
                {
                    WeaponAssets[uuid[..8]] = icon;
                }
            }
        }
        catch { }
    }

    private async Task FetchRankAssetsAsync(CancellationToken ct)
    {
        try
        {
            var json = await _http.GetStringAsync("https://valorant-api.com/v1/competitivetiers", ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data)) return;

            var episodes = data.EnumerateArray().ToList();
            for (int i = episodes.Count - 1; i >= 0; i--)
            {
                if (!episodes[i].TryGetProperty("tiers", out var tiers)) continue;
                var tierList = tiers.EnumerateArray().ToList();
                if (tierList.Count <= 5) continue;

                foreach (var tier in tierList)
                {
                    if (!tier.TryGetProperty("tier", out var tProp) || !tProp.TryGetInt32(out int tierId))
                        continue;

                    var icon = tier.TryGetProperty("largeIcon", out var li) ? li.GetString() : null;
                    if (string.IsNullOrEmpty(icon) && tier.TryGetProperty("smallIcon", out var si))
                        icon = si.GetString();

                    if (!string.IsNullOrEmpty(icon))
                        RankAssets[tierId] = icon;
                }
                break;
            }
        }
        catch { }
    }

    private async Task FetchAgentsAsync(CancellationToken ct)
    {
        try
        {
            var json = await _http.GetStringAsync("https://valorant-api.com/v1/agents?language=tr-TR&isPlayableCharacter=true", ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data)) return;

            var loaded = new List<AgentInfo>();
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var agent in data.EnumerateArray())
            {
                var rawName = agent.TryGetProperty("displayName", out var dn) ? dn.GetString() : null;
                var uuid = agent.TryGetProperty("uuid", out var u) ? u.GetString() : null;
                var icon = ValorantConstants.HealUrl(agent.TryGetProperty("displayIcon", out var di) ? di.GetString() : null);
                var role = "Diğer";
                if (agent.TryGetProperty("role", out var rObj) && rObj.ValueKind == JsonValueKind.Object &&
                    rObj.TryGetProperty("displayName", out var rn))
                {
                    role = rn.GetString() ?? "Diğer";
                }

                if (string.IsNullOrWhiteSpace(rawName) || string.IsNullOrWhiteSpace(uuid)) continue;

                var cleanName = rawName.Equals("KAY/O", StringComparison.OrdinalIgnoreCase)
                    ? "KAY/O"
                    : System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(rawName.ToLowerInvariant());

                if (!map.ContainsKey(cleanName))
                {
                    loaded.Add(new AgentInfo
                    {
                        Name = cleanName,
                        Uuid = uuid,
                        Role = role,
                        IconUrl = icon
                    });
                    map[cleanName] = uuid;
                    AgentAssets[cleanName] = icon;
                }
            }

            if (loaded.Count > 0)
            {
                Agents = loaded.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase).ToList();
                AgentNameToUuid = map;
            }
        }
        catch
        {
            foreach (var a in ValorantConstants.DefaultPlayableAgents)
                AgentAssets.TryAdd(a.Name, a.IconUrl);
        }
    }

    private async Task FetchMapAssetsAsync(CancellationToken ct)
    {
        try
        {
            var json = await _http.GetStringAsync("https://valorant-api.com/v1/maps", ct).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data)) return;

            foreach (var m in data.EnumerateArray())
            {
                var name = m.TryGetProperty("displayName", out var dn) ? dn.GetString() : null;
                var splash = m.TryGetProperty("splash", out var sp) ? sp.GetString() : null;
                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(splash))
                {
                    MapSplashAssets[name] = splash;
                }
            }
        }
        catch { }
    }

    public string GetMapSplash(string? mapName)
    {
        if (!string.IsNullOrWhiteSpace(mapName))
        {
            var clean = mapName.Replace(" (TDM)", "", StringComparison.OrdinalIgnoreCase).Trim();
            if (MapSplashAssets.TryGetValue(clean, out var url) && !string.IsNullOrEmpty(url))
                return url;
        }
        return ValorantConstants.DefaultMapSplashUrl;
    }

    public string UuidToAgentName(string? uuid)
    {
        if (string.IsNullOrWhiteSpace(uuid)) return "SELECTING";
        foreach (var kv in AgentNameToUuid)
        {
            if (kv.Value.Equals(uuid, StringComparison.OrdinalIgnoreCase))
                return kv.Key;
        }
        return "UNKNOWN";
    }
}
