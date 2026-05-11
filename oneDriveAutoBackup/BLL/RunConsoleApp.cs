using System.Diagnostics;
using oneDriveAutoBackupService.Interface;
using Serilog;

namespace oneDriveAutoBackupService.BLL
{
    public class BackupRunner : IBackupRunner
    {
        private readonly string _exePath = @"C:\Users\HP\source\reposforWF\OneDriveBackup\OneDriveBackup\bin\Debug\net10.0\OneDriveBackupServer.exe";

        public List<Process> RunForConfig(int id, string json, string userId)
        {
            if (!File.Exists(_exePath))
            {
                Log.Error("Backup executable not found: {Path}", _exePath);
                return new List<Process>();
            }

            var processes = new List<Process>();

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = _exePath,
                    Arguments = $"{id}",   // just configId, no workerId
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
                process.Exited += (s, e) =>
                    Log.Information("Server exited | ConfigId={Id} | ExitCode={Code}", id, process.ExitCode);

                process.Start();
                processes.Add(process);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error starting server for ConfigId: {Id}", id);
            }

            return processes;
        }
    }
}