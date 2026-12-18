namespace KepsLocker.WinUI.Services;

public sealed class AutoLockService : IDisposable
{
    private readonly RiotClientService _riot;
    private readonly ValorantAssetService _assets;

    private CancellationTokenSource? _cts;
    private string? _targetAgent;
    private readonly Lock _sync = new();

    public event Action<string>? AgentLocked;

    public string? TargetAgent
    {
        get { lock (_sync) return _targetAgent; }
    }

    public bool IsArmed => !string.IsNullOrEmpty(TargetAgent);

    public AutoLockService(RiotClientService riot, ValorantAssetService assets)
    {
        _riot = riot;
        _assets = assets;
    }

    public void Arm(string agentName)
    {
        lock (_sync)
        {
            _targetAgent = agentName;
        }
        EnsureWorkerRunning();
    }

    public void Cancel()
    {
        lock (_sync)
        {
            _targetAgent = null;
        }
    }

    private void EnsureWorkerRunning()
    {
        lock (_sync)
        {
            if (_cts is not null && !_cts.IsCancellationRequested)
                return;
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _ = Task.Run(() => WorkerLoopAsync(token), token);
        }
    }

    private async Task WorkerLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var target = TargetAgent;
                if (string.IsNullOrEmpty(target) || !_riot.IsConnected)
                {
                    await Task.Delay(350, ct).ConfigureAwait(false);
                    continue;
                }

                if (!_assets.AgentNameToUuid.TryGetValue(target, out var agentUuid))
                {
                    await Task.Delay(350, ct).ConfigureAwait(false);
                    continue;
                }

                var pregameId = await _riot.GetPregameMatchIdAsync(ct).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(pregameId))
                {
                    await _riot.SelectAgentAsync(pregameId, agentUuid, ct).ConfigureAwait(false);
                    var locked = await _riot.LockAgentAsync(pregameId, agentUuid, ct).ConfigureAwait(false);
                    if (locked)
                    {
                        lock (_sync)
                        {
                            if (string.Equals(_targetAgent, target, StringComparison.OrdinalIgnoreCase))
                                _targetAgent = null;
                        }
                        AgentLocked?.Invoke(target);
                        await Task.Delay(2500, ct).ConfigureAwait(false);
                        continue;
                    }
                }

                // Ultra-low latency polling when armed
                await Task.Delay(120, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                try { await Task.Delay(600, ct).ConfigureAwait(false); } catch { break; }
            }
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _targetAgent = null;
            try { _cts?.Cancel(); } catch { }
            _cts?.Dispose();
            _cts = null;
        }
    }
}
