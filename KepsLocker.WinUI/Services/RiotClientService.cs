using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Models;

namespace KepsLocker.WinUI.Services;

public sealed partial class RiotClientService : IDisposable
{
    private readonly ValorantAssetService _assets;
    private readonly HttpClient _http;

    private string? _port;
    private string? _password;
    private string? _baseUrl;
    private string? _basicAuth;

    public string? Puuid { get; private set; }
    private string? _accessToken;
    private string? _entitlements;
    private string? _version;
    public string Shard { get; private set; } = "eu";
    public string Region { get; private set; } = "eu";
    public bool IsConnected { get; private set; }

    private readonly ConcurrentDictionary<string, string> _nameCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _tierCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _kpCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _peakTierCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, int> _levelCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Dictionary<string, string>> _matchPartiesCache = new(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> InvalidNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Bilinmiyor", "#", "?#?", "None#None", "Unknown", "", "Gizli"
    };

    [GeneratedRegex(@"\s*\(?(\d+\.\s*)?([Ss]eviye|[Ll]evel|[Aa]şama)\s*\d*\)?")]
    private static partial Regex LevelSuffixRegex();

    public RiotClientService(ValorantAssetService assets)
    {
        _assets = assets;
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        _http = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    public void Dispose() => _http.Dispose();

    public static (string Port, string Password)? ReadLockfile()
    {
        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData)) return null;
            var path = Path.Combine(localAppData, "Riot Games", "Riot Client", "Config", "lockfile");
            if (!File.Exists(path)) return null;

            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sr = new StreamReader(fs, Encoding.UTF8);
            var parts = sr.ReadToEnd().Trim().Split(':');
            if (parts.Length >= 4)
                return (parts[2], parts[3]);
        }
        catch { }
        return null;
    }

    public async Task<bool> EnsureConnectedAsync(CancellationToken ct = default)
    {
        var lockfile = ReadLockfile();
        if (lockfile is null)
        {
            ResetConnection();
            return false;
        }

        if (IsConnected && _port == lockfile.Value.Port && !string.IsNullOrEmpty(Puuid))
            return true;

        _port = lockfile.Value.Port;
        _password = lockfile.Value.Password;
        _baseUrl = $"https://127.0.0.1:{_port}";
        _basicAuth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"riot:{_password}"));

        return await ConnectInternalAsync(ct).ConfigureAwait(false);
    }

    public void ForceReconnect()
    {
        _port = null;
        IsConnected = false;
    }

    private void ResetConnection()
    {
        _port = null;
        _password = null;
        _baseUrl = null;
        _basicAuth = null;
        Puuid = null;
        _accessToken = null;
        _entitlements = null;
        IsConnected = false;
    }

    private async Task<bool> ConnectInternalAsync(CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_baseUrl) || string.IsNullOrEmpty(_basicAuth))
            return false;

        try
        {
            // 1. Valorant-Client RSO Access Token & PUUID
            using (var rsoReq = CreateLocalRequest(HttpMethod.Get, "/rso-auth/v2/authorizations/valorant-client"))
            using (var rsoResp = await _http.SendAsync(rsoReq, ct).ConfigureAwait(false))
            {
                if (rsoResp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await rsoResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    if (doc.RootElement.TryGetProperty("authorization", out var auth) &&
                        auth.TryGetProperty("accessToken", out var at) &&
                        at.TryGetProperty("token", out var tok))
                    {
                        _accessToken = tok.GetString();
                        Puuid = ExtractSubFromJwt(_accessToken);
                    }
                }
            }

            // Fallback PUUID / token / local entitlements
            if (string.IsNullOrEmpty(Puuid) || string.IsNullOrEmpty(_accessToken))
            {
                using var entLocalReq = CreateLocalRequest(HttpMethod.Get, "/entitlements/v1/token");
                using var entLocalResp = await _http.SendAsync(entLocalReq, ct).ConfigureAwait(false);
                if (entLocalResp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await entLocalResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    Puuid ??= doc.RootElement.TryGetProperty("subject", out var s) ? s.GetString() : null;
                    _accessToken ??= doc.RootElement.TryGetProperty("accessToken", out var a) ? a.GetString() : null;
                    _entitlements ??= doc.RootElement.TryGetProperty("token", out var t) ? t.GetString() : null;
                }
            }

            // 2. External Entitlements Token
            if (!string.IsNullOrEmpty(_accessToken))
            {
                try
                {
                    using var entReq = new HttpRequestMessage(HttpMethod.Post, "https://entitlements.auth.riotgames.com/api/token/v1");
                    entReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
                    entReq.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                    using var entResp = await _http.SendAsync(entReq, ct).ConfigureAwait(false);
                    if (entResp.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(await entResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                        if (doc.RootElement.TryGetProperty("entitlements_token", out var et))
                            _entitlements = et.GetString();
                    }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(_entitlements))
            {
                using var entLocalReq = CreateLocalRequest(HttpMethod.Get, "/entitlements/v1/token");
                using var entLocalResp = await _http.SendAsync(entLocalReq, ct).ConfigureAwait(false);
                if (entLocalResp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await entLocalResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    if (doc.RootElement.TryGetProperty("token", out var t))
                        _entitlements = t.GetString();
                }
            }

            if (string.IsNullOrEmpty(_accessToken) || string.IsNullOrEmpty(_entitlements))
                return false;

            // 3. Shard, Region & Client Version
            using (var sessReq = CreateLocalRequest(HttpMethod.Get, "/product-session/v1/external-sessions"))
            using (var sessResp = await _http.SendAsync(sessReq, ct).ConfigureAwait(false))
            {
                if (sessResp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await sessResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        var sdata = prop.Value;
                        if (sdata.TryGetProperty("productId", out var pid) && pid.GetString() == "valorant")
                        {
                            if (sdata.TryGetProperty("launchConfiguration", out var lc) &&
                                lc.TryGetProperty("arguments", out var args))
                            {
                                foreach (var argEl in args.EnumerateArray())
                                {
                                    var arg = argEl.GetString();
                                    if (string.IsNullOrEmpty(arg)) continue;
                                    if (arg.StartsWith("-pp=", StringComparison.OrdinalIgnoreCase))
                                        Region = arg[4..];
                                    else if (arg.StartsWith("-shard=", StringComparison.OrdinalIgnoreCase))
                                        Shard = arg[7..];
                                }
                            }
                            if (sdata.TryGetProperty("version", out var ver))
                                _version = ver.GetString();
                            break;
                        }
                    }
                }
            }

            // ShooterGame.log fallback
            if (string.IsNullOrEmpty(_version) || !_version.Contains("-shipping-", StringComparison.OrdinalIgnoreCase))
            {
                TryReadVersionFromShooterLog();
            }

            // valorant-api.com version fallback
            if (string.IsNullOrEmpty(_version))
            {
                try
                {
                    var vJson = await _http.GetStringAsync("https://valorant-api.com/v1/version", ct).ConfigureAwait(false);
                    using var vDoc = JsonDocument.Parse(vJson);
                    if (vDoc.RootElement.TryGetProperty("data", out var d) &&
                        d.TryGetProperty("riotClientVersion", out var rcv))
                    {
                        _version = rcv.GetString();
                    }
                }
                catch { }
            }

            IsConnected = true;
            return true;
        }
        catch
        {
            IsConnected = false;
            return false;
        }
    }

    private void TryReadVersionFromShooterLog()
    {
        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var logPath = Path.Combine(localAppData, "VALORANT", "Saved", "Logs", "ShooterGame.log");
            if (!File.Exists(logPath)) return;

            using var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var sr = new StreamReader(fs, Encoding.UTF8);
            string? line;
            while ((line = sr.ReadLine()) != null)
            {
                const string marker = "CI server version:";
                var idx = line.IndexOf(marker, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    var ver = line[(idx + marker.Length)..].Trim();
                    if (!ver.Contains("-shipping-", StringComparison.OrdinalIgnoreCase))
                    {
                        var vp = ver.Split('-');
                        if (vp.Length == 4)
                            ver = $"{vp[0]}-{vp[1]}-shipping-{vp[2]}-{vp[3]}";
                    }
                    _version = ver;
                    break;
                }
            }
        }
        catch { }
    }

    private static string? ExtractSubFromJwt(string? jwt)
    {
        if (string.IsNullOrEmpty(jwt)) return null;
        try
        {
            var parts = jwt.Split('.');
            if (parts.Length < 2) return null;
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
        }
        catch
        {
            return null;
        }
    }

    private HttpRequestMessage CreateLocalRequest(HttpMethod method, string path)
    {
        var req = new HttpRequestMessage(method, $"{_baseUrl}{path}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", _basicAuth);
        return req;
    }

    private HttpRequestMessage CreateRiotRequest(HttpMethod method, string url, HttpContent? content = null)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        if (!string.IsNullOrEmpty(_entitlements))
            req.Headers.TryAddWithoutValidation("X-Riot-Entitlements-JWT", _entitlements);
        req.Headers.TryAddWithoutValidation("User-Agent", ValorantConstants.RiotUserAgent);
        req.Headers.TryAddWithoutValidation("X-Riot-ClientPlatform", ValorantConstants.RiotClientPlatform);
        if (!string.IsNullOrEmpty(_version))
            req.Headers.TryAddWithoutValidation("X-Riot-ClientVersion", _version);
        if (content is not null)
            req.Content = content;
        return req;
    }

    public async Task<string?> GetPregameMatchIdAsync(CancellationToken ct = default)
    {
        if (!IsConnected || string.IsNullOrEmpty(Puuid)) return null;
        try
        {
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/pregame/v1/players/{Puuid}");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            return doc.RootElement.TryGetProperty("MatchID", out var m) ? m.GetString() : null;
        }
        catch { return null; }
    }

    public async Task<string?> GetCoregameMatchIdAsync(CancellationToken ct = default)
    {
        if (!IsConnected || string.IsNullOrEmpty(Puuid)) return null;
        try
        {
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/core-game/v1/players/{Puuid}");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            return doc.RootElement.TryGetProperty("MatchID", out var m) ? m.GetString() : null;
        }
        catch { return null; }
    }

    public async Task<bool> SelectAgentAsync(string matchId, string agentUuid, CancellationToken ct = default)
    {
        try
        {
            using var req = CreateRiotRequest(
                HttpMethod.Post,
                $"https://glz-{Shard}-1.{Shard}.a.pvp.net/pregame/v1/matches/{matchId}/select/{agentUuid}",
                new StringContent("{}", Encoding.UTF8, "application/json"));
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            return resp.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> LockAgentAsync(string matchId, string agentUuid, CancellationToken ct = default)
    {
        try
        {
            using var req = CreateRiotRequest(
                HttpMethod.Post,
                $"https://glz-{Shard}-1.{Shard}.a.pvp.net/pregame/v1/matches/{matchId}/lock/{agentUuid}",
                new StringContent("{}", Encoding.UTF8, "application/json"));
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            return resp.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<JsonDocument?> GetPregameDetailsAsync(string matchId, CancellationToken ct = default)
    {
        try
        {
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/pregame/v1/matches/{matchId}");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        }
        catch { return null; }
    }

    public async Task<JsonDocument?> GetCoregameDetailsAsync(string matchId, CancellationToken ct = default)
    {
        try
        {
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/core-game/v1/matches/{matchId}");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        }
        catch { return null; }
    }

    private async Task<Dictionary<string, JsonElement>> GetLoadoutsAsync(string matchId, bool isCoregame, CancellationToken ct)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var path = isCoregame ? "core-game" : "pregame";
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/{path}/v1/matches/{matchId}/loadouts");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return result;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            if (doc.RootElement.TryGetProperty("Loadouts", out var loadouts))
            {
                foreach (var l in loadouts.EnumerateArray())
                {
                    var key = l.TryGetProperty("Subject", out var sub) ? sub.GetString() : null;
                    if (string.IsNullOrEmpty(key) && l.TryGetProperty("CharacterID", out var cid))
                        key = cid.GetString();

                    if (!string.IsNullOrEmpty(key) && l.TryGetProperty("Loadout", out var loadoutObj))
                        result[key] = loadoutObj.Clone();
                }
            }
        }
        catch { }
        return result;
    }

    private void CacheName(string? puuid, string? name)
    {
        if (string.IsNullOrEmpty(puuid) || string.IsNullOrEmpty(name)) return;
        if (InvalidNames.Contains(name) || name.EndsWith("#???", StringComparison.Ordinal) || name.Contains("(Gizli)", StringComparison.Ordinal))
            return;
        _nameCache[puuid] = name;
    }

    private async Task<Dictionary<string, string>> GetPlayerNamesAsync(List<string> puuids, CancellationToken ct)
    {
        var results = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var toFetch = new List<string>();

        foreach (var puuid in puuids)
        {
            if (string.IsNullOrEmpty(puuid)) continue;
            if (_nameCache.TryGetValue(puuid, out var cached) && !InvalidNames.Contains(cached))
                results[puuid] = cached;
            else
                toFetch.Add(puuid);
        }

        if (toFetch.Count == 0) return results;

        // 1. Local Chat Participants
        try
        {
            using var req = CreateLocalRequest(HttpMethod.Get, "/chat/v5/participants");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (resp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (doc.RootElement.TryGetProperty("participants", out var parts))
                {
                    foreach (var cp in parts.EnumerateArray())
                    {
                        var cPuuid = cp.TryGetProperty("puuid", out var p) ? p.GetString() : null;
                        var cName = cp.TryGetProperty("game_name", out var gn) ? gn.GetString() : null;
                        var cTag = cp.TryGetProperty("game_tag", out var gt) ? gt.GetString() : null;
                        if (!string.IsNullOrEmpty(cPuuid) && !string.IsNullOrEmpty(cName) && !string.IsNullOrEmpty(cTag))
                        {
                            var full = $"{cName}#{cTag}";
                            if (!InvalidNames.Contains(full))
                            {
                                CacheName(cPuuid, full);
                                if (toFetch.Contains(cPuuid, StringComparer.OrdinalIgnoreCase))
                                    results[cPuuid] = full;
                            }
                        }
                    }
                }
            }
        }
        catch { }

        // 2. Remote PVP Name Service
        var remFetch = toFetch.Where(p => !results.ContainsKey(p)).ToList();
        if (remFetch.Count > 0)
        {
            try
            {
                var body = JsonSerializer.Serialize(remFetch);
                using var req = CreateRiotRequest(
                    HttpMethod.Put,
                    $"https://pd.{Shard}.a.pvp.net/name-service/v2/players",
                    new StringContent(body, Encoding.UTF8, "application/json"));
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (resp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    foreach (var pl in doc.RootElement.EnumerateArray())
                    {
                        var puuid = pl.TryGetProperty("Subject", out var s) ? s.GetString() : null;
                        var gName = pl.TryGetProperty("GameName", out var gn) ? gn.GetString() : null;
                        var tLine = pl.TryGetProperty("TagLine", out var tl) ? tl.GetString() : null;
                        var dName = pl.TryGetProperty("DisplayName", out var dn) ? dn.GetString() : null;

                        string? fullName = null;
                        if (!string.IsNullOrEmpty(gName) && !string.IsNullOrWhiteSpace(tLine))
                            fullName = $"{gName}#{tLine}";
                        else if (!string.IsNullOrEmpty(dName) && dName.Contains('#') && !dName.StartsWith('#') && !dName.EndsWith('#'))
                            fullName = dName;

                        if (!string.IsNullOrEmpty(puuid) && !string.IsNullOrEmpty(fullName) &&
                            !InvalidNames.Contains(fullName) && !fullName.EndsWith("#???", StringComparison.Ordinal))
                        {
                            CacheName(puuid, fullName);
                            results[puuid] = fullName;
                        }
                    }
                }
            }
            catch { }
        }

        foreach (var puuid in toFetch)
        {
            results.TryAdd(puuid, "Gizli");
        }

        return results;
    }

    private async Task<(int Tier, int Kp, int PeakTier)> FetchPlayerMmrAsync(string puuid, CancellationToken ct)
    {
        if (_tierCache.TryGetValue(puuid, out var cachedTier) &&
            _peakTierCache.TryGetValue(puuid, out var cachedPeak))
        {
            return (cachedTier, _kpCache.GetValueOrDefault(puuid), cachedPeak);
        }

        try
        {
            using var req = CreateRiotRequest(HttpMethod.Get, $"https://pd.{Shard}.a.pvp.net/mmr/v1/players/{puuid}");
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return (0, 0, 0);

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            var root = doc.RootElement;
            int tier = 0, kp = 0;

            if (root.TryGetProperty("LatestCompetitiveUpdate", out var lcu) && lcu.ValueKind == JsonValueKind.Object)
            {
                if (lcu.TryGetProperty("TierAfterUpdate", out var t) && t.TryGetInt32(out var tv)) tier = tv;
                if (lcu.TryGetProperty("RankedRatingAfterUpdate", out var k) && k.TryGetInt32(out var kv)) kp = kv;
            }

            JsonElement? compObj = null;
            if (root.TryGetProperty("QueueSkills", out var qs) &&
                qs.ValueKind == JsonValueKind.Object &&
                qs.TryGetProperty("competitive", out var comp) &&
                comp.ValueKind == JsonValueKind.Object)
            {
                compObj = comp;
                if (tier == 0)
                {
                    if (comp.TryGetProperty("Tier", out var t) && t.TryGetInt32(out var tv)) tier = tv;
                    if (comp.TryGetProperty("RankedRating", out var k) && k.TryGetInt32(out var kv)) kp = kv;
                }
            }

            int maxTier = tier;
            if (compObj.HasValue &&
                compObj.Value.TryGetProperty("SeasonalInfoBySeasonID", out var seasonal) &&
                seasonal.ValueKind == JsonValueKind.Object)
            {
                foreach (var seasonProp in seasonal.EnumerateObject())
                {
                    var sInfo = seasonProp.Value;
                    if (sInfo.ValueKind != JsonValueKind.Object) continue;

                    int sTier = 0;
                    if (sInfo.TryGetProperty("CompetitiveTier", out var ctProp) && ctProp.TryGetInt32(out var stv))
                        sTier = stv;

                    if (tier == 0 && sTier > tier)
                    {
                        tier = sTier;
                        if (sInfo.TryGetProperty("RankedRating", out var rr) && rr.TryGetInt32(out var rrv))
                            kp = rrv;
                    }

                    if (sTier > maxTier) maxTier = sTier;

                    if (sInfo.TryGetProperty("WinsByTier", out var wbt) && wbt.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var wProp in wbt.EnumerateObject())
                        {
                            if (int.TryParse(wProp.Name, out int wTier) && wTier > maxTier)
                                maxTier = wTier;
                        }
                    }
                }
            }

            if (maxTier < tier) maxTier = tier;

            _tierCache[puuid] = tier;
            _kpCache[puuid] = kp;
            _peakTierCache[puuid] = maxTier;
            return (tier, kp, maxTier);
        }
        catch
        {
            return (0, 0, 0);
        }
    }

    private sealed class PresenceEntry
    {
        public string? Name { get; set; }
        public int Rank { get; set; }
        public int Level { get; set; }
        public string PartyId { get; set; } = "";
    }

    private async Task<Dictionary<string, PresenceEntry>> GetPartiesFromPresenceAsync(CancellationToken ct)
    {
        var map = new Dictionary<string, PresenceEntry>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (var cpReq = CreateLocalRequest(HttpMethod.Get, "/chat/v5/participants"))
            using (var cpResp = await _http.SendAsync(cpReq, ct).ConfigureAwait(false))
            {
                if (cpResp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await cpResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    if (doc.RootElement.TryGetProperty("participants", out var parts))
                    {
                        foreach (var cp in parts.EnumerateArray())
                        {
                            var uid = cp.TryGetProperty("puuid", out var p) ? p.GetString() : null;
                            var gn = cp.TryGetProperty("game_name", out var g) ? g.GetString() : null;
                            var gt = cp.TryGetProperty("game_tag", out var t) ? t.GetString() : null;
                            if (!string.IsNullOrEmpty(uid) && !string.IsNullOrEmpty(gn) && !string.IsNullOrEmpty(gt))
                            {
                                var full = $"{gn}#{gt}";
                                CacheName(uid, full);
                                map[uid] = new PresenceEntry { Name = full };
                            }
                        }
                    }
                }
            }

            using var presReq = CreateLocalRequest(HttpMethod.Get, "/chat/v4/presences");
            using var presResp = await _http.SendAsync(presReq, ct).ConfigureAwait(false);
            if (presResp.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await presResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (doc.RootElement.TryGetProperty("presences", out var presences))
                {
                    foreach (var p in presences.EnumerateArray())
                    {
                        var puuid = p.TryGetProperty("puuid", out var pid) ? pid.GetString() : null;
                        if (string.IsNullOrEmpty(puuid)) continue;

                        var gn = p.TryGetProperty("game_name", out var g) ? g.GetString() : null;
                        var gt = p.TryGetProperty("game_tag", out var t) ? t.GetString() : null;
                        string? pName = !string.IsNullOrEmpty(gn) && !string.IsNullOrEmpty(gt) ? $"{gn}#{gt}" : null;
                        if (!string.IsNullOrEmpty(pName))
                            CacheName(puuid, pName);

                        var privB64 = p.TryGetProperty("private", out var pr) ? pr.GetString() : null;
                        if (string.IsNullOrEmpty(privB64)) continue;

                        try
                        {
                            var decodedJson = Encoding.UTF8.GetString(Convert.FromBase64String(privB64));
                            using var pDoc = JsonDocument.Parse(decodedJson);
                            var dec = pDoc.RootElement;

                            int rank = GetInt(dec, "competitiveTier");
                            if (rank == 0) rank = GetInt(dec, "rankedTier");
                            if (rank == 0) rank = GetInt(dec, "rank");

                            var partyId = GetString(dec, "partyId")
                                ?? GetString(dec, "partyID")
                                ?? GetString(dec, "party_id")
                                ?? GetString(dec, "l_partyId")
                                ?? (dec.TryGetProperty("partyPresenceData", out var ppd) && ppd.ValueKind == JsonValueKind.Object
                                    ? (GetString(ppd, "partyId") ?? GetString(ppd, "partyID"))
                                    : null)
                                ?? (dec.TryGetProperty("matchPresenceData", out var mpd) && mpd.ValueKind == JsonValueKind.Object
                                    ? GetString(mpd, "partyId")
                                    : null)
                                ?? "";

                            if (partyId == "00000000-0000-0000-0000-000000000000")
                                partyId = "";

                            int lvl = GetInt(dec, "accountLevel");
                            if (lvl > 0) _levelCache[puuid] = lvl;

                            map[puuid] = new PresenceEntry
                            {
                                Name = pName ?? (map.TryGetValue(puuid, out var ex) ? ex.Name : null),
                                Rank = rank,
                                Level = lvl,
                                PartyId = partyId
                            };
                        }
                        catch { }
                    }
                }
            }
        }
        catch { }

        return map;
    }

    private async Task<Dictionary<string, string>> DetectPartiesFromHistoryAsync(List<string> puuids, CancellationToken ct)
    {
        var partyMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (puuids.Count <= 1) return partyMapping;

        var histTasks = puuids.Select(async p =>
        {
            var matchIds = new List<string>();
            try
            {
                using var req = CreateRiotRequest(HttpMethod.Get, $"https://pd.{Shard}.a.pvp.net/match-history/v1/history/{p}?startIndex=0&endIndex=10");
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (resp.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                    if (doc.RootElement.TryGetProperty("History", out var hist))
                    {
                        foreach (var h in hist.EnumerateArray())
                        {
                            var mid = h.TryGetProperty("MatchID", out var m) ? m.GetString() : null;
                            if (!string.IsNullOrEmpty(mid)) matchIds.Add(mid);
                        }
                    }
                }
            }
            catch { }
            return (p, matchIds);
        });

        var histories = await Task.WhenAll(histTasks).ConfigureAwait(false);
        var sharedMatchMap = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var (p, mids) in histories)
        {
            foreach (var mid in mids)
            {
                if (!sharedMatchMap.TryGetValue(mid, out var set))
                    sharedMatchMap[mid] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                set.Add(p);
            }
        }

        var candidateMatches = sharedMatchMap.Where(kv => kv.Value.Count > 1).Select(kv => kv.Key).ToList();
        if (candidateMatches.Count == 0)
        {
            foreach (var p in puuids) partyMapping[p] = "";
            return partyMapping;
        }

        var parent = puuids.ToDictionary(p => p, p => p, StringComparer.OrdinalIgnoreCase);
        string Find(string x)
        {
            if (!parent[x].Equals(x, StringComparison.OrdinalIgnoreCase))
                parent[x] = Find(parent[x]);
            return parent[x];
        }
        void Union(string x, string y)
        {
            var rx = Find(x);
            var ry = Find(y);
            if (!rx.Equals(ry, StringComparison.OrdinalIgnoreCase))
                parent[rx] = ry;
        }

        var detTasks = candidateMatches.Select(async mid =>
        {
            try
            {
                using var req = CreateRiotRequest(HttpMethod.Get, $"https://pd.{Shard}.a.pvp.net/match-details/v1/matches/{mid}");
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) return null;
                return JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            }
            catch { return null; }
        });

        var detDocs = await Task.WhenAll(detTasks).ConfigureAwait(false);
        foreach (var doc in detDocs)
        {
            if (doc is null) continue;
            using (doc)
            {
                if (!doc.RootElement.TryGetProperty("players", out var players)) continue;
                var matchParties = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                foreach (var pl in players.EnumerateArray())
                {
                    var sub = GetString(pl, "subject");
                    int lvl = GetInt(pl, "accountLevel");
                    if (!string.IsNullOrEmpty(sub) && lvl > 0)
                        _levelCache[sub] = lvl;

                    var pid = GetString(pl, "partyId");
                    if (!string.IsNullOrEmpty(sub) && !string.IsNullOrEmpty(pid) && pid != "00000000-0000-0000-0000-000000000000")
                    {
                        if (!matchParties.TryGetValue(pid, out var mems))
                            matchParties[pid] = mems = [];
                        mems.Add(sub);
                    }
                }

                foreach (var mems in matchParties.Values)
                {
                    var inCurr = mems.Where(m => parent.ContainsKey(m)).ToList();
                    if (inCurr.Count > 1)
                    {
                        for (int i = 1; i < inCurr.Count; i++)
                            Union(inCurr[0], inCurr[i]);
                    }
                }
            }
        }

        var grouped = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in puuids)
        {
            var r = Find(p);
            if (!grouped.TryGetValue(r, out var list))
                grouped[r] = list = [];
            list.Add(p);
        }

        foreach (var (root, mems) in grouped)
        {
            if (mems.Count > 1)
            {
                var gpid = $"history_group_{root[..Math.Min(8, root.Length)]}";
                foreach (var m in mems) partyMapping[m] = gpid;
            }
            else
            {
                partyMapping[mems[0]] = "";
            }
        }

        return partyMapping;
    }

    public async Task<LiveScoreInfo> GetLiveMatchScoreAsync(string? coregameMatchId, JsonDocument? existingDetails = null, CancellationToken ct = default)
    {
        var result = new LiveScoreInfo();
        try
        {
            JsonDocument? details = existingDetails;
            bool ownsDetails = false;
            if (details is null && !string.IsNullOrEmpty(coregameMatchId))
            {
                details = await GetCoregameDetailsAsync(coregameMatchId, ct).ConfigureAwait(false);
                ownsDetails = true;
            }

            if (details is not null)
            {
                try
                {
                    var root = details.RootElement;
                    var mapRaw = GetString(root, "MapID");
                    if (!string.IsNullOrEmpty(mapRaw))
                        result.MapName = ValorantConstants.ResolveMapName(mapRaw);

                    var qid = root.TryGetProperty("MatchmakingData", out var mmd) && mmd.ValueKind == JsonValueKind.Object
                        ? GetString(mmd, "QueueID")
                        : null;
                    qid ??= GetString(root, "QueueID");
                    if (!string.IsNullOrEmpty(qid))
                    {
                        result.QueueId = qid.ToLowerInvariant();
                        result.IsCompetitive = result.QueueId.Contains("competitive", StringComparison.OrdinalIgnoreCase);
                    }
                }
                finally
                {
                    if (ownsDetails) details.Dispose();
                }
            }
        }
        catch { }

        try
        {
            foreach (var ep in new[] { "/chat/v4/presences", "/presence/v1/presences" })
            {
                using var req = CreateLocalRequest(HttpMethod.Get, ep);
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) continue;

                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (!doc.RootElement.TryGetProperty("presences", out var presences)) continue;

                foreach (var p in presences.EnumerateArray())
                {
                    var puid = GetString(p, "puuid");
                    if (!string.Equals(puid, Puuid, StringComparison.OrdinalIgnoreCase)) continue;

                    var privB64 = GetString(p, "private");
                    if (string.IsNullOrEmpty(privB64)) continue;

                    var decJson = Encoding.UTF8.GetString(Convert.FromBase64String(privB64));
                    using var decDoc = JsonDocument.Parse(decJson);
                    var dec = decDoc.RootElement;

                    result.AllyScore = dec.TryGetProperty("partyOwnerMatchScoreAllyTeam", out var aSc) && aSc.TryGetInt32(out var av)
                        ? av
                        : GetInt(dec, "partyScore");
                    result.EnemyScore = GetInt(dec, "partyOwnerMatchScoreEnemyTeam");

                    if (string.IsNullOrEmpty(result.MapName))
                    {
                        var mp = GetString(dec, "matchMap");
                        if (!string.IsNullOrEmpty(mp)) result.MapName = ValorantConstants.ResolveMapName(mp);
                    }

                    var qPres = GetString(dec, "queueId") ?? GetString(dec, "matchQueueId");
                    if (!string.IsNullOrEmpty(qPres))
                    {
                        result.QueueId = qPres.ToLowerInvariant();
                        result.IsCompetitive = result.QueueId.Contains("competitive", StringComparison.OrdinalIgnoreCase);
                    }
                    return result;
                }
            }
        }
        catch { }

        return result;
    }

    public async Task<MatchSnapshot> BuildMatchSnapshotAsync(CancellationToken ct = default)
    {
        var connected = await EnsureConnectedAsync(ct).ConfigureAwait(false);
        if (!connected)
        {
            return new MatchSnapshot
            {
                IsConnected = false,
                Phase = MatchPhase.Waiting,
                MapSplashUrl = ValorantConstants.DefaultMapSplashUrl
            };
        }

        var coregameTask = GetCoregameMatchIdAsync(ct);
        var pregameTask = GetPregameMatchIdAsync(ct);
        await Task.WhenAll(coregameTask, pregameTask).ConfigureAwait(false);

        var coregameId = coregameTask.Result;
        var pregameId = pregameTask.Result;
        var matchId = coregameId ?? pregameId;

        if (string.IsNullOrEmpty(matchId))
        {
            return new MatchSnapshot
            {
                IsConnected = true,
                Region = Region,
                Puuid = Puuid ?? "",
                Phase = MatchPhase.Waiting,
                MapSplashUrl = ValorantConstants.DefaultMapSplashUrl
            };
        }

        bool isCoregame = !string.IsNullOrEmpty(coregameId);
        using var detailsDoc = isCoregame
            ? await GetCoregameDetailsAsync(matchId, ct).ConfigureAwait(false)
            : await GetPregameDetailsAsync(matchId, ct).ConfigureAwait(false);

        if (detailsDoc is null)
        {
            return new MatchSnapshot
            {
                IsConnected = true,
                Region = Region,
                Puuid = Puuid ?? "",
                Phase = isCoregame ? MatchPhase.Ingame : MatchPhase.Pregame,
                MapSplashUrl = ValorantConstants.DefaultMapSplashUrl
            };
        }

        var loadoutsTask = GetLoadoutsAsync(matchId, isCoregame, ct);
        LiveScoreInfo? liveScore = isCoregame
            ? await GetLiveMatchScoreAsync(matchId, detailsDoc, ct).ConfigureAwait(false)
            : null;

        var root = detailsDoc.RootElement;
        var allyRaw = new List<JsonElement>();
        var enemyRaw = new List<JsonElement>();

        if (!isCoregame)
        {
            if (root.TryGetProperty("AllyTeam", out var at) && at.TryGetProperty("Players", out var ap))
                allyRaw.AddRange(ap.EnumerateArray().Select(x => x.Clone()));
            if (root.TryGetProperty("EnemyTeam", out var et) && et.ValueKind == JsonValueKind.Object && et.TryGetProperty("Players", out var ep))
                enemyRaw.AddRange(ep.EnumerateArray().Select(x => x.Clone()));
        }
        else if (root.TryGetProperty("Players", out var allPlayersRaw))
        {
            string? myTeam = null;
            foreach (var pl in allPlayersRaw.EnumerateArray())
            {
                var sub = GetPlayerSubject(pl);
                if (string.Equals(sub, Puuid, StringComparison.OrdinalIgnoreCase))
                {
                    myTeam = GetString(pl, "TeamID") ?? GetString(pl, "teamId");
                    break;
                }
            }

            foreach (var pl in allPlayersRaw.EnumerateArray())
            {
                var tid = GetString(pl, "TeamID") ?? GetString(pl, "teamId");
                var sub = GetPlayerSubject(pl);
                if ((!string.IsNullOrEmpty(myTeam) && tid == myTeam) ||
                    (string.IsNullOrEmpty(myTeam) && string.Equals(sub, Puuid, StringComparison.OrdinalIgnoreCase)))
                {
                    allyRaw.Add(pl.Clone());
                }
                else
                {
                    enemyRaw.Add(pl.Clone());
                }
            }
        }

        var allyPuuids = allyRaw.Select(GetPlayerSubject).Where(s => !string.IsNullOrEmpty(s)).Select(s => s!).ToList();
        var enemyPuuids = enemyRaw.Select(GetPlayerSubject).Where(s => !string.IsNullOrEmpty(s)).Select(s => s!).ToList();
        var allPuuids = allyPuuids.Concat(enemyPuuids).ToList();

        // Stage 1: GLZ Party Service for user's own party
        string? userPartyId = null;
        var userPartyMembers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var userPartyTask = Task.Run(async () =>
        {
            try
            {
                using var req = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/parties/v1/players/{Puuid}");
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) return;
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                var curPid = GetString(doc.RootElement, "CurrentPartyID");
                if (string.IsNullOrEmpty(curPid)) return;

                using var detReq = CreateRiotRequest(HttpMethod.Get, $"https://glz-{Shard}-1.{Shard}.a.pvp.net/parties/v1/parties/{curPid}");
                using var detResp = await _http.SendAsync(detReq, ct).ConfigureAwait(false);
                if (!detResp.IsSuccessStatusCode) return;
                using var detDoc = JsonDocument.Parse(await detResp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (detDoc.RootElement.TryGetProperty("Members", out var mems))
                {
                    var memList = mems.EnumerateArray().ToList();
                    if (memList.Count > 1)
                    {
                        userPartyId = curPid;
                        foreach (var m in memList)
                        {
                            var ms = GetString(m, "Subject");
                            if (!string.IsNullOrEmpty(ms)) userPartyMembers.Add(ms);
                        }
                    }
                }
            }
            catch { }
        }, ct);

        // Stage 2: Presence + ares-parties
        var presenceTask = GetPartiesFromPresenceAsync(ct);
        var aresPartiesTask = Task.Run(async () =>
        {
            var res = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var req = CreateLocalRequest(HttpMethod.Get, "/chat/v6/conversations/ares-parties");
                using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) return res;
                using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
                if (doc.RootElement.TryGetProperty("conversations", out var convs))
                {
                    foreach (var c in convs.EnumerateArray())
                    {
                        var cid = GetString(c, "cid") ?? GetString(c, "id") ?? "party-chat";
                        if (!c.TryGetProperty("members", out var members)) continue;
                        var cmems = new List<string>();
                        foreach (var m in members.EnumerateArray())
                        {
                            string? mp = m.ValueKind == JsonValueKind.Object
                                ? (GetString(m, "puuid") ?? GetString(m, "id")?.Split('@')[0])
                                : m.GetString()?.Split('@')[0];
                            if (!string.IsNullOrEmpty(mp)) cmems.Add(mp);
                        }
                        if (cmems.Count > 1)
                        {
                            foreach (var mp in cmems) res[mp] = cid;
                        }
                    }
                }
            }
            catch { }
            return res;
        }, ct);

        // Stage 3: History Parties (cached per matchId)
        Task<Dictionary<string, string>> historyTask;
        if (allyPuuids.Count > 1)
        {
            if (_matchPartiesCache.TryGetValue(matchId, out var cached) && allyPuuids.All(cached.ContainsKey))
                historyTask = Task.FromResult(cached);
            else
                historyTask = Task.Run(async () =>
                {
                    var hp = await DetectPartiesFromHistoryAsync(allyPuuids, ct).ConfigureAwait(false);
                    _matchPartiesCache[matchId] = hp;
                    return hp;
                }, ct);
        }
        else
        {
            historyTask = Task.FromResult(new Dictionary<string, string>());
        }

        // Stage 4: Names
        var namesTask = GetPlayerNamesAsync(allPuuids, ct);

        await Task.WhenAll(userPartyTask, presenceTask, aresPartiesTask, historyTask, namesTask, loadoutsTask).ConfigureAwait(false);

        var presenceData = presenceTask.Result;
        foreach (var (mp, cid) in aresPartiesTask.Result)
        {
            if (!presenceData.TryGetValue(mp, out var entry))
                presenceData[mp] = new PresenceEntry { PartyId = cid };
            else
                entry.PartyId = cid;
        }

        var historyParties = historyTask.Result;
        var namesMap = namesTask.Result;
        var matchLoadouts = loadoutsTask.Result;

        async Task<PlayerMatchInfo> ProcessPlayerAsync(JsonElement player, bool isAlly)
        {
            var puuid = GetPlayerSubject(player) ?? "";
            var name = namesMap.GetValueOrDefault(puuid, "Bilinmiyor");
            presenceData.TryGetValue(puuid, out var pInfo);

            string rawPartyId = "";
            if (isAlly)
            {
                if (userPartyMembers.Contains(puuid) && !string.IsNullOrEmpty(userPartyId))
                    rawPartyId = userPartyId;
                else if (historyParties.TryGetValue(puuid, out var hp) && !string.IsNullOrEmpty(hp))
                    rawPartyId = hp;
                else if (pInfo is not null)
                    rawPartyId = pInfo.PartyId;

                if (rawPartyId == "00000000-0000-0000-0000-000000000000")
                    rawPartyId = "";
            }

            if (InvalidNames.Contains(name))
            {
                if (pInfo?.Name is not null && !InvalidNames.Contains(pInfo.Name))
                {
                    name = pInfo.Name;
                    _nameCache[puuid] = name;
                }
                else if (_nameCache.TryGetValue(puuid, out var cn) && !InvalidNames.Contains(cn))
                {
                    name = cn;
                }
            }

            var (mmrTier, mmrKp, mmrPeak) = await FetchPlayerMmrAsync(puuid, ct).ConfigureAwait(false);
            int tier = mmrTier > 0 ? mmrTier : (pInfo?.Rank ?? 0);
            int peakTier = Math.Max(mmrPeak, tier);

            player.TryGetProperty("PlayerIdentity", out var pIdent);
            bool hasIdent = pIdent.ValueKind == JsonValueKind.Object;
            bool isIncognito = (hasIdent && GetBool(pIdent, "Incognito")) || GetBool(player, "Incognito");
            bool hideLevel = (hasIdent && GetBool(pIdent, "HideAccountLevel")) || GetBool(player, "HideAccountLevel");

            var agentUuid = GetString(player, "CharacterID") ?? "";
            var agentName = _assets.UuidToAgentName(agentUuid);
            bool isMe = string.Equals(puuid, Puuid, StringComparison.OrdinalIgnoreCase);
            bool isLocked = isCoregame || string.Equals(GetString(player, "CharacterSelectionState"), "locked", StringComparison.OrdinalIgnoreCase);

            int level = hasIdent ? GetInt(pIdent, "AccountLevel") : 0;
            if (level <= 0) level = GetInt(player, "AccountLevel");
            if (level <= 0 && pInfo is not null) level = pInfo.Level;
            if (level <= 0 && _levelCache.TryGetValue(puuid, out var cl)) level = cl;
            if (level > 0) _levelCache[puuid] = level;

            bool isHiddenName = false;
            if ((isIncognito && !isMe) || InvalidNames.Contains(name) ||
                name.EndsWith("#???", StringComparison.Ordinal) || name.StartsWith('#'))
            {
                isHiddenName = true;
            }

            var agentImg = _assets.AgentAssets.TryGetValue(agentName, out var ai)
                ? ai
                : (!string.IsNullOrEmpty(agentUuid)
                    ? $"https://media.valorant-api.com/agents/{agentUuid}/displayicon.png"
                    : ValorantConstants.MysteryAgentBustUrl);

            var info = new PlayerMatchInfo
            {
                Puuid = puuid,
                NameTr = isHiddenName ? "Gizli" : name,
                NameEn = isHiddenName ? "Hidden" : name,
                IsHiddenName = isHiddenName,
                IsIncognito = isIncognito,
                HideLevel = hideLevel,
                IsMe = isMe,
                IsAlly = isAlly,
                Agent = agentName,
                AgentUuid = agentUuid,
                AgentImageUrl = agentImg,
                IsLocked = isLocked,
                Level = level,
                Tier = tier,
                Kp = mmrKp,
                RankTr = ValorantConstants.RankNamesTr.GetValueOrDefault(tier, "Unranked"),
                RankEn = ValorantConstants.RankNamesEn.GetValueOrDefault(tier, "Unranked"),
                RankImageUrl = _assets.RankAssets.GetValueOrDefault(tier, ""),
                PeakTier = peakTier,
                PeakRankTr = ValorantConstants.RankNamesTr.GetValueOrDefault(peakTier, "Unranked"),
                PeakRankEn = ValorantConstants.RankNamesEn.GetValueOrDefault(peakTier, "Unranked"),
                PeakRankImageUrl = _assets.RankAssets.GetValueOrDefault(peakTier, ""),
                TeamId = GetString(player, "TeamID") ?? GetString(player, "teamId") ?? "",
                PartyId = rawPartyId
            };

            EnrichPlayerSkins(info, matchLoadouts);
            return info;
        }

        var allies = (await Task.WhenAll(allyRaw.Select(p => ProcessPlayerAsync(p, true))).ConfigureAwait(false)).ToList();
        var enemies = (await Task.WhenAll(enemyRaw.Select(p => ProcessPlayerAsync(p, false))).ConfigureAwait(false)).ToList();

        // Stage 5: Assign Ally Premade Groups (GRP 1, GRP 2, SOLO)
        var partyMembersMap = new Dictionary<string, List<PlayerMatchInfo>>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in allies)
        {
            if (!string.IsNullOrEmpty(a.PartyId))
            {
                if (!partyMembersMap.TryGetValue(a.PartyId, out var list))
                    partyMembersMap[a.PartyId] = list = [];
                list.Add(a);
            }
        }

        int partyIdx = 1;
        var sortedParties = partyMembersMap
            .OrderBy(kv => kv.Value.Any(m => m.IsMe) ? 0 : 1)
            .ThenByDescending(kv => kv.Value.Count);

        foreach (var (_, members) in sortedParties)
        {
            if (members.Count > 1)
            {
                var label = $"GRP {partyIdx}";
                var color = ValorantConstants.PartyColorsPalette[(partyIdx - 1) % ValorantConstants.PartyColorsPalette.Length];
                foreach (var m in members)
                {
                    m.PartyLabel = label;
                    m.PartyColor = color;
                    m.IsPremade = true;
                }
                partyIdx++;
            }
            else
            {
                foreach (var m in members)
                {
                    m.PartyLabel = "SOLO";
                    m.PartyColor = "";
                    m.IsPremade = false;
                }
            }
        }

        var mapId = GetString(root, "MapID") ?? "";
        var mapName = ValorantConstants.ResolveMapName(mapId);

        return new MatchSnapshot
        {
            IsConnected = true,
            Region = Region,
            Puuid = Puuid ?? "",
            Phase = isCoregame ? MatchPhase.Ingame : MatchPhase.Pregame,
            MapName = mapName,
            MapSplashUrl = _assets.GetMapSplash(mapName),
            LiveScore = liveScore,
            Allies = allies,
            Enemies = enemies
        };
    }

    private void EnrichPlayerSkins(PlayerMatchInfo player, Dictionary<string, JsonElement> matchLoadouts)
    {
        JsonElement? loadout = null;
        if (!string.IsNullOrEmpty(player.Puuid) && matchLoadouts.TryGetValue(player.Puuid, out var l1))
            loadout = l1;
        else if (_assets.AgentNameToUuid.TryGetValue(player.Agent, out var aUuid) && matchLoadouts.TryGetValue(aUuid, out var l2))
            loadout = l2;

        var itemsMap = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (loadout.HasValue && loadout.Value.ValueKind == JsonValueKind.Object)
        {
            if (loadout.Value.TryGetProperty("Guns", out var guns) || loadout.Value.TryGetProperty("Items", out guns))
            {
                if (guns.ValueKind == JsonValueKind.Array)
                {
                    foreach (var g in guns.EnumerateArray())
                    {
                        var id = GetString(g, "ID");
                        if (!string.IsNullOrEmpty(id)) itemsMap[id] = g;
                    }
                }
                else if (guns.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in guns.EnumerateObject())
                        itemsMap[prop.Name] = prop.Value;
                }
            }
        }

        int premCount = 0;
        var weapons = new List<WeaponSkinEntry>(ValorantConstants.AllWeaponsDef.Count);

        foreach (var wDef in ValorantConstants.AllWeaponsDef)
        {
            var primaryPrefix = wDef.Prefixes[0];
            var defaultIcon = _assets.WeaponAssets.GetValueOrDefault(primaryPrefix, "");
            string trName = "Standart";
            string enName = "Standard";
            string icon = defaultIcon;
            bool isPrem = false;

            JsonElement? gData = null;
            string matchedPrefix = primaryPrefix;
            foreach (var pfx in wDef.Prefixes)
            {
                foreach (var (itemId, val) in itemsMap)
                {
                    if (itemId.StartsWith(pfx, StringComparison.OrdinalIgnoreCase))
                    {
                        gData = val;
                        matchedPrefix = pfx;
                        break;
                    }
                }
                if (gData.HasValue) break;
            }

            if (gData.HasValue && gData.Value.ValueKind == JsonValueKind.Object)
            {
                if (gData.Value.TryGetProperty("Sockets", out var sockets) && sockets.ValueKind == JsonValueKind.Object)
                {
                    foreach (var sProp in sockets.EnumerateObject())
                    {
                        if (sProp.Value.TryGetProperty("Item", out var itemObj))
                        {
                            var sid = GetString(itemObj, "ID");
                            if (!string.IsNullOrEmpty(sid) && _assets.SkinCache.TryGetValue(sid, out var sc))
                            {
                                trName = sc.TrName;
                                enName = sc.EnName;
                                icon = sc.IconUrl;
                                if (!sid.StartsWith(matchedPrefix, StringComparison.OrdinalIgnoreCase))
                                    isPrem = true;
                                break;
                            }
                        }
                    }
                }

                if (!isPrem && gData.Value.TryGetProperty("SkinID", out var skinIdProp))
                {
                    var sid = skinIdProp.GetString();
                    if (!string.IsNullOrEmpty(sid) && _assets.SkinCache.TryGetValue(sid, out var sc))
                    {
                        trName = sc.TrName;
                        enName = sc.EnName;
                        icon = sc.IconUrl;
                        if (!sid.StartsWith(matchedPrefix, StringComparison.OrdinalIgnoreCase))
                            isPrem = true;
                    }
                }
            }

            trName = CleanSkinName(trName);
            enName = CleanSkinName(enName);

            var enUpper = enName.ToUpperInvariant();
            bool isStandard = enUpper.Contains("STANDARD", StringComparison.Ordinal) ||
                              enUpper.Contains("STANDART", StringComparison.Ordinal) ||
                              enUpper.Equals(wDef.NameEn, StringComparison.OrdinalIgnoreCase);

            if (isStandard)
            {
                isPrem = false;
                trName = "Standart";
                enName = "Standard";
                if (!string.IsNullOrEmpty(defaultIcon)) icon = defaultIcon;
            }
            else if (string.IsNullOrEmpty(icon))
            {
                icon = defaultIcon;
            }

            if (isPrem) premCount++;

            var finalIcon = ValorantConstants.HealUrl(icon);
            weapons.Add(new WeaponSkinEntry
            {
                WeaponNameTr = wDef.NameTr,
                WeaponNameEn = wDef.NameEn,
                Category = wDef.Category,
                CategoryNameTr = wDef.CategoryNameTr,
                CategoryNameEn = wDef.CategoryNameEn,
                SkinNameTr = trName,
                SkinNameEn = enName,
                IconUrl = finalIcon,
                IsPremium = isPrem
            });

            if (wDef.NameEn is "Vandal" or "Phantom" or "Ghost" or "Operator" or "Sheriff")
            {
                player.QuickSkins[wDef.NameEn] = (trName, enName, finalIcon);
            }
        }

        player.AllWeapons = weapons;
        player.PremiumCount = premCount;
    }

    private static string CleanSkinName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        return LevelSuffixRegex().Replace(name, "").Trim();
    }

    private static string? GetPlayerSubject(JsonElement el) =>
        GetString(el, "Subject") ?? GetString(el, "subject") ?? GetString(el, "puuid");

    private static string? GetString(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }

    private static int GetInt(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.TryGetInt32(out int i))
            return i;
        return 0;
    }

    private static bool GetBool(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) &&
            (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False))
            return v.GetBoolean();
        return false;
    }
}
