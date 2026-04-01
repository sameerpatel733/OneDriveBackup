using System.Diagnostics;
using FileBackupServer.Interface;
using Serilog;

namespace FileBackupClient.BLL
{
    internal class UserInputAndScan : IUserInputAndScan
    {
        private readonly List<Process> _workers = new();

        public async Task workerDeclaration(string configJson)
        {
            try
            {
                string exePath = Environment.ProcessPath!;

                for (int i = 1; i <= 3; i++)
                {
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = exePath,
                            Arguments = $"worker {i}",
                            UseShellExecute = false,
                            RedirectStandardInput = true
                        }
                    };

                    process.Start();

                    await process.StandardInput.WriteAsync(configJson);
                    process.StandardInput.Close();

                    _workers.Add(process);

                    Log.Information(
                        "Started worker process | WorkerId={WorkerId} | PID={PID}",
                        i, process.Id);
                }

                await Task.WhenAll(_workers.Select(w => w.WaitForExitAsync()));
                Log.Information("All workers completed.");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Worker startup crashed");
            }
        }

        public void StartChildProcesses()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Users\HP\source\reposforWF\OneDriveBackup\FileReciver\bin\Debug\net10.0\FileReciver.exe",
                UseShellExecute = false
            });

            Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Users\HP\source\reposforWF\OneDriveBackup\Extractor\bin\Debug\net10.0\Extractor.exe",
                UseShellExecute = false
            });
            Thread.Sleep(2000);
            Log.Information("Receiver started.");
        }

        // kill the file receiver process when the main server process exits to ensure no orphan processes are left running
        public  void KillChildProcesses()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("FileReciver"))
                {
                    try { p.Kill(true); } catch { }
                }
            }
            catch { }
            try
            {
                foreach (var p in Process.GetProcessesByName("Extractor"))
                {
                    try { p.Kill(true); } catch { }
                }
            }
            catch { }
        }
    }
}

