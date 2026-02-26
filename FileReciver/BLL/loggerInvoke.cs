using System;
using System.Collections.Generic;
using System.Text;
using Serilog;

namespace FileReciver.BLL
{
    internal class LoggerInvoke
    {
        public void Invoke()
        {
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .Enrich.WithProcessId()
                .WriteTo.File(
                path: @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\FileAuditReport-.txt",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] [PID:{ProcessId}] {Message:lj}{NewLine}{Exception}").CreateLogger();
        }
    }
}
