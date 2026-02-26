using System.Diagnostics;
using FileBackupServer.Interface;
using Serilog;

namespace FileBackupClient.BLL
{
    internal class UserInputAndScan : IUserInputAndScan
    {
        private readonly List<Process> _workers = new();

        public async Task workerDeclaration()
        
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
                            UseShellExecute = false
                        }
                    };

                    process.Start();
                    _workers.Add(process);

                    Log.Information(
                        "Started worker process | WorkerId={WorkerId} | PID={PID}",
                        i, process.Id);
                }

                // Wait for all workers to finish
                foreach (var worker in _workers)
                {
                    await worker.WaitForExitAsync();
                    Log.Information("Worker PID={PID} exited", worker.Id);
                }

                Log.Information("All workers completed.");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Worker startup crashed");
            }
        }

        public  void StartChildProcesses()
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Users\HP\source\reposforWF\OneDriveBackup\FileReciver\bin\Debug\net10.0\FileReciver.exe",
                UseShellExecute = false
            });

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
        }
    }
}

