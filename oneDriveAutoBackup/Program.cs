using oneDriveAutoBackup;
using oneDriveAutoBackupService.BLL;
using oneDriveAutoBackupService.DAL;
using oneDriveAutoBackupService.Interface;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

// Logger Configuration
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.File(@"C:\Logs\BackupWorker-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Services.AddWindowsService(options => { options.ServiceName = "OneDriveBackupWorker"; });

// Dependency Injection
builder.Services.AddSingleton<IDbOperation, DBOperation>();
builder.Services.AddSingleton<IBackupRunner, BackupRunner>();
builder.Services.AddSingleton<IRabbitMqListener, RabbitMqListener>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();