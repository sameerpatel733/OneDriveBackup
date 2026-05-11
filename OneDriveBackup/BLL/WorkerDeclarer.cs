using System.Diagnostics;
using FileBackupServer.Interface;
using Serilog;

namespace FileBackupClient.BLL
{
    internal class WorkerDeclarer : IWorkerDeclarer
    {
        private readonly List<Process> _workers = new();
        private readonly List<Process> _childProcesses = new();

        /// <summary>
        /// Worker declaration method that starts multiple worker processes based on the provided configuration ID.
        /// </summary>
        public async Task workerDeclaration(int configId)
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
                            Arguments = $"{configId} {i}",
                            UseShellExecute = false,
                        }
                    };

                    process.Start();
                    _workers.Add(process);

                    Log.Information(
                        "Started worker process | WorkerId={WorkerId} | ConfigId={ConfigId} | PID={PID}",
                        i, configId, process.Id);
                }

                await Task.WhenAll(_workers.Select(w => w.WaitForExitAsync()));
                Log.Information("All workers completed.");
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Worker startup crashed");
            }
        }

        /// <summary>
        /// Start child processes for file receiving and extraction. These are separate from the main worker processes and are tracked to ensure
        /// </summary>
        public void StartChildProcesses()
        {
            var receiver = Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Users\HP\source\reposforWF\OneDriveBackup\FileReciver\bin\Debug\net10.0\FileReciver.exe",
                UseShellExecute = false
            });

            var extractor = Process.Start(new ProcessStartInfo
            {
                FileName = @"C:\Users\HP\source\reposforWF\OneDriveBackup\Extractor\bin\Debug\net10.0\Extractor.exe",
                UseShellExecute = false
            });

            if (receiver != null)
            {
                _childProcesses.Add(receiver);
                Log.Information("FileReceiver started | PID={PID}", receiver.Id);
            }

            if (extractor != null)
            {
                _childProcesses.Add(extractor);
                Log.Information("Extractor started | PID={PID}", extractor.Id);
            }

            Thread.Sleep(2000);
            Log.Information("Receiver started.");
        }

        /// <summary>
        ///  Method to kill child processes when the main worker process is terminated, ensuring no orphan processes remain.
        /// </summary>
        public void KillChildProcesses()
        {
            // Kill by PID — no orphan risk
            foreach (var proc in _childProcesses)
            {
                try
                {
                    if (!proc.HasExited)
                    {
                        proc.Kill(true);
                        Log.Information("Killed process | Name={Name} | PID={PID}", proc.ProcessName, proc.Id);
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "Failed to kill PID={PID}", proc.Id);
                }
            }
            _childProcesses.Clear();
        }
    }
}