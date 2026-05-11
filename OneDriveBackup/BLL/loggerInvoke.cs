using System;
using System.Collections.Generic;
using System.Text;
using FileBackupClient.BLL;
using FileBackupServer.BLL;
using FileBackupServer.DAL;
using FileBackupServer.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using OneDriveBackupServer.Interface;
using Serilog;

namespace FileReciver.BLL
{
    internal static class LoggerInvoke
    {
        /// <summary>
        /// steup logger configuration to write logs to a file with daily rolling and retention policy
        /// </summary>
        public static void SetupLogger()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.WithProcessId()
                .WriteTo.File(
                    path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\OnedriveServerReport-.txt",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        /// <summary>
        /// Configure dependency injection for the application services and repositories
        /// </summary>
        /// <exception cref="System.Exception"></exception>
        public static ServiceProvider ConfigureServices()
        {
            // connection string is read from appsettings.json using Microsoft.Extensions.Configuration
            IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

            string? connectionString = config.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Log.Fatal("Connection string 'DefaultConnection' was not found in appsettings.json.");
                throw new System.Exception("Missing database connection string.");
            }
            var services = new ServiceCollection();
            services.AddTransient<IDirectoryOperationInDB>(provider => new DirectoryOperationInDB(connectionString));
            services.AddTransient<IOperation, Operation>();
            services.AddTransient<IWorkerDeclarer, WorkerDeclarer>();
            services.AddTransient<IWorker, Worker>();
            services.AddTransient<IhttpclientConnection, httpclientConnection>();
            services.AddTransient<IConfigLodder,ConfigLoader>();
            services.AddTransient<ISystemRecovery,SystemRecovery>();
            services.AddTransient<IAppRunner,AppRunner>();

            return services.BuildServiceProvider();
        }
    }
}
