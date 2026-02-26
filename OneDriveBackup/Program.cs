using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using FileBackupClient.BLL;
using FileBackupServer.BLL;
using FileBackupServer.DAL;
using FileBackupServer.Interface;
using FileReciver.BLL;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using Serilog;
using static FileBackupServer.DAL.DbConnection;

class Program
{
    static readonly string clientId = "b92234b0-952d-4222-8680-30224c601809";
    private static readonly HttpClient _httpClient = new HttpClient();

    public static async Task Main(string[] args)
    {
        var services = new ServiceCollection();
        string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddSingleton<IDbConnectionFactory>(_ =>new SqlDbConnectionFactory(connectionString));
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

        LoggerInvoke.Invoke();
        Log.Logger = new LoggerConfiguration()
               .MinimumLevel.Information()
               .Enrich.WithProcessId()
               .WriteTo.File(
               path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\FileAuditReport-.txt",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 7,
               outputTemplate:
               "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}").CreateLogger();

        if (args.Length == 2 && args[0] == "worker")
        {
            int workerId = int.Parse(args[1]);
            var worker = provider.GetRequiredService<IWorker>();

            using CancellationTokenSource cts = new();

            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            await worker.WorkerLoop(workerId, cts.Token);
            return;
        }

        // starts the child process that will handle file receiving and scanning
        app.StartChildProcesses();
        // static path for scan 
        string filePath = @"Logs";
        // get the access token for the application to authenticate with the file receiver
        string token = await connection.GetTokenAsync();
        Console.WriteLine("Access token received.");

        // if the directory exists in the database, reset its status to allow for a new backup operation
        if (repo.DirectoryExists(filePath))
        {
            repo.ResetStatusOfDirectory(filePath);
        }

        // for entry of root directory, we start the backup operation
        await operation.StartBackupAsync(token, filePath);

        // start the iterative scanning process of directory
        await operation.Scanittative(token);

        await app.workerDeclaration();
        AppDomain.CurrentDomain.ProcessExit += (s, e) =>
        {
            Log.Information("Server exiting. Killing child processes...");
            app.KillChildProcesses();
        };
    }
}