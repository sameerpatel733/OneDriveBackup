using System;
using System.Collections.Generic;
using System.Text;
using FileBackupClient.BLL;
using FileBackupClient.DAL;
using FileBackupClient.Interface;
using FileReciver.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using RabbitMQ.Client;
using Serilog;

namespace FileReciver.BLL
{
    public class LoggerInvoke
    {
        private const string LogFilePath = @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\FileReciverReport-.txt";
        private const string RabbitMqHostName = "localhost";

        /// <summary>
        /// Configures and initializes the application-wide logger with predefined settings.
        /// </summary>
        public static void SetupLogger()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.WithProcessId()
                .WriteTo.File(
                    path: LogFilePath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        /// <summary>
        /// Configures and builds the application's dependency injection service provider using settings from the
        /// appsettings.json file.
        /// </summary>
        /// <returns>A fully configured ServiceProvider instance containing all registered application services.</returns>
        /// <exception cref="System.Exception">Thrown if the required 'DefaultConnection' connection string is missing or empty in the appsettings.json
        /// configuration file.</exception>
        public static ServiceProvider ConfigureServices()
        {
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

            services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory { HostName = RabbitMqHostName });
            services.AddTransient<IFilesRepositories>(provider => new FilesRepositories(connectionString));
            services.AddTransient<ISaveFiletoBackup, SaveFiletoBackup>();
            services.AddTransient<IScanFiles, ScanFiles>();
            services.AddTransient<IhttpclientConnection, httpclientConnection>();

            // Renamed IReceiver to match the service behavior
            services.AddTransient<IReceiver, Receiver>();

            return services.BuildServiceProvider();
        }
    }
}
