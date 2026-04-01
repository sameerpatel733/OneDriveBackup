using oneDriveAutoBackup;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "OneDriveBackupWorker";
});
Log.Logger = new LoggerConfiguration()
              .MinimumLevel.Information()
              .WriteTo.File(
              path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\WorkerServiceReport-.txt",
              rollingInterval: RollingInterval.Day,
              retainedFileCountLimit: 7,
              shared: true,
              outputTemplate:
              "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}").CreateLogger();
builder.Services.AddHostedService<Worker>();
builder.Services.AddSingleton<RunConsoleApp>();


var host = builder.Build();
host.Run();
