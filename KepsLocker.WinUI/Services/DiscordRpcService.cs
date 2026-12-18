using DiscordRPC;
using KepsLocker.WinUI.Data;
using KepsLocker.WinUI.Models;

namespace KepsLocker.WinUI.Services;

public sealed class DiscordRpcService : IDisposable
{
    private DiscordRpcClient? _client;
    private readonly DateTime _startTimeUtc = DateTime.UtcNow;
    private readonly Lock _sync = new();
    private bool _disposed;

    public bool IsConnected => _client is { IsInitialized: true };

    public void UpdatePresence(MatchSnapshot? snapshot, bool stealthOnlyMode = false)
    {
        if (_disposed) return;

        lock (_sync)
        {
            try
            {
                if (_client is null || _client.IsDisposed)
                {
                    _client = new DiscordRpcClient(ValorantConstants.DiscordClientId);
                    _client.Initialize();
                }

                string details;
                string state;
                string largeText;

                if (stealthOnlyMode)
                {
                    details = "Valorant";
                    state = "Görünmez Mod // Çevrimdışı";
                    largeText = "Valorant InstaLocker (Çevrimdışı)";
                }
                else if (snapshot is null || !snapshot.IsConnected)
                {
                    details = "Valorant InstaLocker";
                    state = "Panel Açık // Hazır";
                    largeText = "Valorant InstaLocker PRO";
                }
                else if (snapshot.Phase == MatchPhase.Ingame)
                {
                    var map = snapshot.MapName;
                    details = !string.IsNullOrWhiteSpace(map) && map != "Bilinmiyor"
                        ? $"Harita: {map}"
                        : "Maçta";

                    var score = snapshot.LiveScore;
                    state = score is not null && score.IsCompetitive
                        ? $"Skor: {score.AllyScore} - {score.EnemyScore}"
                        : "Maç Oynanıyor";
                    largeText = "Valorant InstaLocker PRO";
                }
                else if (snapshot.Phase == MatchPhase.Pregame)
                {
                    var map = snapshot.MapName;
                    details = !string.IsNullOrWhiteSpace(map) && map != "Bilinmiyor"
                        ? $"Harita: {map}"
                        : "Ajan Seçim Ekranı";
                    state = "Ajan Seçiliyor...";
                    largeText = "Valorant InstaLocker PRO";
                }
                else
                {
                    details = "Lobide // Menüde";
                    state = "Valorant Bağlandı";
                    largeText = "Valorant InstaLocker PRO";
                }

                var presence = new RichPresence
                {
                    Details = details,
                    State = state,
                    Timestamps = new Timestamps(_startTimeUtc),
                    Assets = new Assets
                    {
                        LargeImageKey = ValorantConstants.LogoRemoteUrl,
                        LargeImageText = largeText
                    }
                };

                if (!stealthOnlyMode)
                {
                    presence.Buttons =
                    [
                        new Button { Label = "Discord Sunucusu", Url = ValorantConstants.DiscordInviteUrl },
                        new Button { Label = "GitHub Projesi", Url = ValorantConstants.GitHubRepoUrl }
                    ];
                }

                _client.SetPresence(presence);
            }
            catch
            {
                try { _client?.Dispose(); } catch { }
                _client = null;
            }
        }
    }

    public void Dispose()
    {
        _disposed = true;
        lock (_sync)
        {
            try { _client?.ClearPresence(); } catch { }
            try { _client?.Dispose(); } catch { }
            _client = null;
        }
    }
}
