using System.Text;
using FileBackupClient.BLL;
using FileBackupClient.DAL;
using FileBackupClient.Interface;
using FileBackupServer.Interface;
using FileReciver.BLL;
using FileReciver.Interface;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using RabbitMQ;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;
using static FileBackupServer.DAL.DbConnection;

var services = new ServiceCollection();
Log.Logger = new LoggerConfiguration()
               .MinimumLevel.Information()
               .Enrich.WithProcessId()
               .WriteTo.File(
               path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\FileReciverReport-.txt",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 7,
               shared: true,
               outputTemplate:
               "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}").CreateLogger();
string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";
services.AddSingleton<IConnectionFactory>(_ => new ConnectionFactory { HostName = "localhost" });
services.AddSingleton<IDbConnectionFactory>(_ => new SqlDbConnectionFactory(connectionString));
services.AddTransient<IFilesRepositories, FilesRepositories>();
services.AddTransient<ISaveFiletoBackup, SaveFiletoBackup>();
services.AddTransient<IScanFiles, ScanFiles>();
services.AddTransient<IReceiver, Receiver>();
services.AddTransient<IhttpclientConnection, httpclientConnection>();

var provider = services.BuildServiceProvider();

// start receiver
var receiver = provider.GetRequiredService<IReceiver>();
await receiver.receiver();
await Task.Delay(Timeout.Infinite);


