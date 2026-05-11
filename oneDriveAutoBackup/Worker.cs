using System.Diagnostics;
using oneDriveAutoBackupService.Interface;
using Serilog;
using System.Collections.Concurrent;

namespace oneDriveAutoBackup
{
    public class Worker : BackgroundService
    {
        private readonly IDbOperation _db;
        private readonly ILogger<Worker> _logger;
        private readonly IBackupRunner _runner;
        private readonly IRabbitMqListener _rabbitListener;
        private readonly IHostApplicationLifetime _lifetime;

        private readonly Dictionary<int, List<Process>> _activeProcesses = new();
        private readonly object _processLock = new();
        private readonly SemaphoreSlim _signal = new(0);
        private readonly ConcurrentQueue<string> _pendingUserIds = new();

        private const int MaxConcurrentServers = 3;

        public Worker(
            IDbOperation db,
            ILogger<Worker> logger,
            IBackupRunner runner,
            IRabbitMqListener rabbitListener,
            IHostApplicationLifetime lifetime)
        {
            _db = db;
            _logger = logger;
            _runner = runner;
            _rabbitListener = rabbitListener;
            _lifetime = lifetime;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _lifetime.ApplicationStopping.Register(KillAllProcesses);

            _ = Task.Run(() => _rabbitListener.StartListeningAsync(userId =>
            {
                _pendingUserIds.Enqueue(userId);
                _signal.Release();
            }, stoppingToken), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Worker tick at {time}", DateTimeOffset.Now);

                try
                {
                    ProcessStuckConfigs();

                    if (_pendingUserIds.TryDequeue(out var userId))
                        StartPendingConfigs(userId);
                    else
                        StartPendingConfigs();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error during worker tick");
                }

                await _signal.WaitAsync(TimeSpan.FromSeconds(150), stoppingToken);
            }
        }

        private void ProcessStuckConfigs()
        {
            var stuckConfigs = _db.getStuckConfig();
            if (stuckConfigs == null) return;

            foreach (var stuck in stuckConfigs)
            {
                if ((DateTime.UtcNow - stuck.processTime).TotalMinutes <= 8) continue;

                lock (_processLock)
                {
                    if (_activeProcesses.TryGetValue(stuck.id, out var procs))
                    {
                        foreach (var proc in procs.Where(p => !p.HasExited))
                        {
                            proc.Kill(true);
                            Log.Warning("Killed stuck server for ConfigId={Id}", stuck.id);
                        }
                        _activeProcesses.Remove(stuck.id);
                    }
                }
                _db.ResetStuckConfig(stuck.id);
            }
        }

        private void StartPendingConfigs(string? userId = null)
        {
            var configs = _db.getConfig(userId);

            foreach (var (id, json, uid) in configs)
            {
                lock (_processLock)
                {
                    // Skip if this config already has a running server
                    if (_activeProcesses.TryGetValue(id, out var existing) &&
                        existing.Any(p => !p.HasExited))
                        continue;

                    // Stop if max concurrent server limit reached
                    int runningCount = _activeProcesses.Values
                        .Count(procs => procs.Any(p => !p.HasExited));

                    if (runningCount >= MaxConcurrentServers)
                    {
                        Log.Information("Max server limit ({Max}) reached. ConfigId={Id} will wait.", MaxConcurrentServers, id);
                        break;
                    }

                    _activeProcesses.Remove(id);
                }

                var procs = _runner.RunForConfig(id, json, uid);
                if (procs.Count > 0)
                {
                    lock (_processLock) { _activeProcesses[id] = procs; }
                    Log.Information("Started server for ConfigId={Id}", id);
                }
            }
        }

        private void KillAllProcesses()
        {
            Log.Information("Shutting down: Killing all active servers...");
            lock (_processLock)
            {
                foreach (var procList in _activeProcesses.Values)
                    foreach (var proc in procList.Where(p => !p.HasExited))
                        proc.Kill(true);

                _activeProcesses.Clear();
            }
        }
    }
}