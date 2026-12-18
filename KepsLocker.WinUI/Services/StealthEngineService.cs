using System.Diagnostics;

namespace KepsLocker.WinUI.Services;

public sealed class StealthEngineService : IDisposable
{
    private Process? _stealthProcess;
    private string? _tempExePath;

    public bool IsActive => _stealthProcess is not null && !_stealthProcess.HasExited;

    public bool Start()
    {
        try
        {
            var datPath = ResolveDatPath();
            if (datPath is null) return false;

            KillExistingProcesses();
            Thread.Sleep(1000);

            var tempDir = Path.GetTempPath();
            var pid = Environment.ProcessId;
            _tempExePath = Path.Combine(tempDir, $"kepslock_core_{pid}.exe");

            try
            {
                File.Copy(datPath, _tempExePath, overwrite: true);
            }
            catch
            {
                _tempExePath = Path.Combine(tempDir, $"kepslock_core_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.exe");
                File.Copy(datPath, _tempExePath, overwrite: true);
            }

            var psi = new ProcessStartInfo
            {
                FileName = _tempExePath,
                Arguments = "VALORANT",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            _stealthProcess = Process.Start(psi);
            return _stealthProcess is not null;
        }
        catch
        {
            return false;
        }
    }

    public void Stop()
    {
        if (_stealthProcess is not null)
        {
            try
            {
                if (!_stealthProcess.HasExited)
                    _stealthProcess.Kill(entireProcessTree: true);
            }
            catch { }
            _stealthProcess.Dispose();
            _stealthProcess = null;
        }

        if (!string.IsNullOrEmpty(_tempExePath) && File.Exists(_tempExePath))
        {
            try { File.Delete(_tempExePath); } catch { }
            _tempExePath = null;
        }
    }

    private static string? ResolveDatPath()
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "stealth_engine.dat"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "stealth_engine.dat")),
            Path.Combine(Environment.CurrentDirectory, "stealth_engine.dat")
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static void KillExistingProcesses()
    {
        var names = new[] { "VALORANT", "VALORANT-Win64-Shipping", "RiotClientServices", "kepslock_core" };
        foreach (var name in names)
        {
            try
            {
                foreach (var proc in Process.GetProcessesByName(name))
                {
                    try { proc.Kill(); } catch { }
                    proc.Dispose();
                }
            }
            catch { }
        }
    }

    public void Dispose() => Stop();
}
