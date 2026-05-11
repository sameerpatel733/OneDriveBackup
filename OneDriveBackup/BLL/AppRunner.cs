using System;
using System.Threading;
using System.Threading.Tasks;
using FileBackupServer.Interface;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using OneDriveBackupServer.Interface;
using Serilog;

namespace FileBackupServer.BLL
{
    public class AppRunner : IAppRunner
    {
        private readonly IConfigLodder _configLoader;
        private readonly IWorker _worker;
        private readonly IDirectoryOperationInDB _repo;
        private readonly IOperation _operation;
        private readonly IWorkerDeclarer _app;
        private readonly ISystemRecovery _recoveryManager;

        // Constructor Injection - beautiful and clean!
        public AppRunner(
            IConfigLodder configLoader,
            IWorker worker,
            IDirectoryOperationInDB repo,
            IOperation operation,
            IWorkerDeclarer app,
            ISystemRecovery recoveryManager)
        {
            _configLoader = configLoader;
            _worker = worker;
            _repo = repo;
            _operation = operation;
            _app = app;
            _recoveryManager = recoveryManager;
        }

        /// <summary>
        /// Runs the backup process in either worker or server mode based on the specified parameters.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task RunAsync(int configId, int workerId)
        {
            var config = _configLoader.LoadAndValidateConfig(configId);
            if (config == null) return;

            // Worker mode — just run the loop
            if (workerId > 0)
            {
                using CancellationTokenSource cts = new();
                Console.CancelKeyPress += (s, e) => { e.Cancel = true; cts.Cancel(); };
                await _worker.WorkerLoop(workerId, config, cts.Token);
                return;
            }

            // Server mode — coordinate the full backup
            try
            {
                _repo.updatestatusofconfig(config.ConfigId, 2);
                _repo.updateTimeofconfig(config.ConfigId);

                Log.Information("Starting backup for ConfigId={Id}", config.ConfigId);

                if (config.Folders != null)
                {
                    foreach (var folder in config.Folders)
                    {
                        if (_repo.DirectoryExists(folder.FolderId))
                            _repo.ResetStatusOfDirectory(folder.FolderId);

                        await _operation.StartBackupAsync(config.Accesstoken, folder.FolderId, config.UserId, config.ConfigId);
                    }
                }

                _app.StartChildProcesses();
                await Task.Delay(3000);

                await _app.workerDeclaration(config.ConfigId);

                _app.KillChildProcesses();
                _repo.updatestatusofconfig(config.ConfigId, 5);
                Log.Information("Backup completed for ConfigId={Id}", config.ConfigId);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Backup failed for ConfigId={Id}", config.ConfigId);
                _app.KillChildProcesses();
                _repo.updatestatusofconfig(config.ConfigId, 3);
            }
        }
    }
}