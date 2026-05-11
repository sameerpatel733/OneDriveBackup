using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using Extractor.DAL;
using Extractor.Interface;
using FileBackupServer.BLL;
using FileBackupServer.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace Extractor.BLL
{
    internal class LoggerInvoke
    {
        private const string LogFilePath = @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\ExtractorReport-.txt";
       
        /// <summary>
        /// Configures and initializes the application's logging system with predefined settings.
        /// </summary>
        public static void SetupLogger()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.FromLogContext()
                .WriteTo.File(
                    path: LogFilePath,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    shared: true,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        /// <summary>
        /// Configures application services and dependencies, including repositories, business logic, and external API
        /// clients, and returns a service provider for dependency injection.
        /// </summary>
        /// <returns>An <see cref="IServiceProvider"/> instance containing all configured services for the application.</returns>
        /// <exception cref="System.Exception">Thrown if the required database connection string 'DefaultConnection' is missing or not found in the
        /// configuration file.</exception>
        public static IServiceProvider ConfigureServices()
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
            services.AddTransient<IDirectoriesRepository>(provider => new DirectoriesRepository(connectionString));

            // Register Business Logic and External APIs
            services.AddTransient<IScanDirectories, ScanDirectories>();
            services.AddTransient<IhttpclientConnection, httpclientConnection>();

            // Register our new RabbitMQ Consumer Service
            services.AddTransient<IRabbitMqConsumerService,RabbitMqConsumerService>();

            return services.BuildServiceProvider();
        }
    }
}
