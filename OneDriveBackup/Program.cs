using System.Text.Json;
using FileBackupClient.BLL;
using FileBackupServer.BLL;
using FileBackupServer.DAL;
using FileBackupServer.Interface;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using RabbitMQ.Client;
using Serilog;

class Program
{
    public static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
               .MinimumLevel.Information()
               .Enrich.WithProcessId()
               .WriteTo.File(
               path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\OnedriveServerReport-.txt",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 7,
               shared: true,
               outputTemplate:
               "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}").CreateLogger();
        /*string json = Console.In.ReadToEnd();*/
        try
        {
            var services = new ServiceCollection();
            string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";

            services.AddSingleton<IDbConnectionFactory>(_ => new DbConnection.SqlDbConnectionFactory(connectionString));
            services.AddTransient<IDirectoryOperationInDB, DirectoryOperationInDB>();
            services.AddTransient<IOperation, Operation>();
            services.AddTransient<IUserInputAndScan, UserInputAndScan>();
            services.AddTransient<IWorker, Worker>();
            services.AddTransient<IhttpclientConnection, httpclientConnection>();

            var provider = services.BuildServiceProvider();
            var repo = provider.GetRequiredService<IDirectoryOperationInDB>();
            var operation = provider.GetRequiredService<IOperation>();
            var app = provider.GetRequiredService<IUserInputAndScan>();
            var connection = provider.GetRequiredService<IhttpclientConnection>();
            var worker = provider.GetRequiredService<IWorker>();

            string stdinData = Console.In.ReadToEnd();

            if (args.Length == 2 && args[0] == "worker")
            {
                int workerId = int.Parse(args[1]);

                using CancellationTokenSource cts = new();
                if (string.IsNullOrWhiteSpace(stdinData))
                {
                    Log.Error("Worker {WorkerId} received no configJson via stdin. Exiting.", workerId);
                    return;
                }
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    cts.Cancel();
                };

                await worker.WorkerLoop(workerId, stdinData,cts.Token);
                return;
            }

            if (string.IsNullOrWhiteSpace(stdinData))
            {
                Log.Error("No configuration provided. Exiting.");
                return;
            }
            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var config = JsonSerializer.Deserialize<BackupConfig>(stdinData, jsonOptions);

            if (config == null || config.ConfigId <= 0)
            {
                Log.Error("Invalid ConfigId={id} in payload. Check BackupConfig serialization in RunConsoleApp.", config?.ConfigId, config?.UserId);
                return;
            }

            Log.Information("ConfigId from payload = {id} with userId = {Userid}", config.ConfigId, config.UserId);

            if (config.Folders == null || config.Folders.Count == 0)
            {
                Log.Error("No folders found in configuration | ConfigId={id}", config.ConfigId);
                return;
            }

            foreach (var folder in config.Folders)
            {
                Log.Information("Folder detected | Name={name} | Id={id}",
                    folder.FolderName, folder.FolderId);
            }

            try
            {
                string configJson = stdinData;
                repo.updatestatusofconfig(config.ConfigId, 2);
                repo.updateTimeofconfig(config.ConfigId);

                Log.Information("Configuration received and deserialized successfully. Starting backup process for config {id}", config.ConfigId);

                Log.Information("Checking for unfinished state from previous run...");

                // Reset stuck records and get counts in one shot
                int resetDirs = repo.ResetStuckDirectories();
                int resetFiles = repo.ResetStuckFiles();

                if (resetDirs > 0 || resetFiles > 0)
                {
                    Log.Warning("Recovered interrupted state: {dirs} directories and {files} files reset to ready. They will be reprocessed.", resetDirs, resetFiles);
                }
                else
                {
                    Log.Information("No interrupted state found. Clean startup.");
                }

                // Purge queues after DB is clean
                var rmqFactory = new ConnectionFactory { HostName = "localhost" };
                await using var rmqConnection = await rmqFactory.CreateConnectionAsync();
                await using var rmqChannel = await rmqConnection.CreateChannelAsync();
                await rmqChannel.QueuePurgeAsync("Extractor");
                await rmqChannel.QueuePurgeAsync("FileReciver");
                Log.Information("RabbitMQ queues purged.");

                app.StartChildProcesses();
                await Task.Delay(3000);
                if (config.Folders != null)
                {
                    foreach (var folder in config.Folders)
                    {
                        string token = config.Accesstoken;
                        string dirid = folder.FolderId;

                        if (repo.DirectoryExists(dirid))
                        {
                            repo.ResetStatusOfDirectory(dirid);
                        }

                        await operation.StartBackupAsync(token, dirid, config.UserId);
                    }
                }
                await app.workerDeclaration(configJson);

                repo.updatestatusofconfig(config.ConfigId, 5);
                Log.Information("Backup process for config {id} completed successfully.", config.ConfigId);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Backup failed for config {id}", config.ConfigId);
                repo.updatestatusofconfig(config.ConfigId, 3);
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Unhandled exception in Main. Process will exit.");
            Log.CloseAndFlush();
            Environment.Exit(1);
        }
    }
}