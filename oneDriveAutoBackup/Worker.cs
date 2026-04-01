using System.Diagnostics;
using oneDriveAutoBackupService;
using Serilog;

namespace oneDriveAutoBackup
{
    public class Worker(
        ILogger<Worker> logger,
        RunConsoleApp runner,
        IHostApplicationLifetime lifetime) : BackgroundService
    {
        private readonly Dictionary<int, Process> _activeProcesses = new();
        private readonly object _lock = new();
        private bool _triggerNow = false;
        private string _pendingUserId = null;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            lifetime.ApplicationStopping.Register(KillAllProcesses);

            // Start RabbitMQ listener
            var rabbitMq = new RabbitMqConnection(onMessageReceived: (userId) =>
            {
                Log.Information("RabbitMQ trigger received for UserId={userId}", userId);
                _pendingUserId = userId;
                _triggerNow = true;
            });

            _ = Task.Run(() => rabbitMq.StartListeningAsync(stoppingToken), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                logger.LogInformation("Worker tick at {time}", DateTimeOffset.Now);

                try
                {
                    ProcessStuckConfigs();
                    StartPendingConfigs();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Worker tick failed");
                }

                // If RabbitMQ triggered, run again immediately
                //    Otherwise wait 150 seconds
                if (_triggerNow)
                {
                    _triggerNow = false;
                    Log.Information("Immediate trigger for UserId={userId}", _pendingUserId);
                    StartPendingConfigs(_pendingUserId); // pass userId
                    _pendingUserId = null;
                    continue;
                }

                await Task.Delay(150_000, stoppingToken);
            }
        }

        private void ProcessStuckConfigs()
        {
            var stuckConfigs = DbConnection.getStuckConfig();
            if (stuckConfigs == null || stuckConfigs.Count == 0) return;

            foreach (var stuck in stuckConfigs)
            {
                if ((DateTime.Now - stuck.processTime).TotalMinutes <= 8) continue;

                Log.Warning("Config stuck >8 min, resetting | ConfigId={id}", stuck.id);

                lock (_lock)
                {
                    if (_activeProcesses.TryGetValue(stuck.id, out var proc) && !proc.HasExited)
                    {
                        proc.Kill(entireProcessTree: true);
                        proc.WaitForExit(3000);
                        Log.Information("Killed stuck process | ConfigId={id} | PID={pid}",
                            stuck.id, proc.Id);
                    }
                    _activeProcesses.Remove(stuck.id);
                }

                DbConnection.ResetStuckConfig(stuck.id);
            }
        }

        private void StartPendingConfigs(string userid = null)
        {
            if (userid != null)
                Log.Information("Starting configs for UserId={userId}", userid);
            else
                Log.Information("Starting all pending configs (scheduled tick)");

            var configs = DbConnection.getConfig(userid); // ALL WatchStatus=1 rows
            if (configs.Count == 0)
            {
                Log.Warning("No pending configs found");
                return;
            }

            Log.Information("Found {count} pending config(s)", configs.Count);

            foreach (var (id, json,userId) in configs)
            {
                lock (_lock)
                {
                    if (_activeProcesses.TryGetValue(id, out var existing) && !existing.HasExited)
                    {
                        Log.Warning("Config already running, skipping | ConfigId={id} | PID={pid}",
                            id, existing.Id);
                        continue;
                    }
                    _activeProcesses.Remove(id);
                }

                var process = runner.RunForConfig(id, json,userId);
                if (process != null)
                {
                    lock (_lock)
                    {
                        _activeProcesses[id] = process;
                    }
                    Log.Information("Started backup | ConfigId={id} | PID={pid}",
                        id, process.Id);
                }
            }
        }

        private void KillAllProcesses()
        {
            Log.Information("Shutting down — killing all backup processes...");
            lock (_lock)
            {
                foreach (var (id, proc) in _activeProcesses)
                {
                    if (!proc.HasExited)
                    {
                        Log.Information("Killing | ConfigId={id} | PID={pid}", id, proc.Id);
                        proc.Kill(entireProcessTree: true);
                        proc.WaitForExit(3000);
                    }
                }
                _activeProcesses.Clear();
            }
            Log.CloseAndFlush();
        }
    }
}
