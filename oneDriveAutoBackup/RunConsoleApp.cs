using System.Diagnostics;
using System.Text.Json;
using OneDriveBackup.Models;
using Serilog;

namespace oneDriveAutoBackup
{
    public class RunConsoleApp
    {
        private readonly string _exePath = @"C:\Users\HP\source\reposforWF\OneDriveBackup\OneDriveBackup\bin\Debug\net10.0\OneDriveBackupServer.exe";

        // Returns the started Process, or null if skipped/failed
        public Process? RunForConfig(int id, string json,string userId)
        {
            if (!File.Exists(_exePath))
            {
                Log.Error("Backup executable not found | Path={path}", _exePath);
                return null;
            }

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            BackupConfig? config;
            try
            {
                config = JsonSerializer.Deserialize<BackupConfig>(json,jsonOptions);
                config!.ConfigId = id;
                config!.UserId = userId;
                Log.Information("UserId check | Received={userId} | Set={configUserId}", userId, config.UserId);

                Log.Information("Config deserialized | ConfigId={id} | Folders={count}",
                    id, config.Folders?.Count ?? 0);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to deserialize config | Id={id}", id);
                return null;
            }

            string payload = JsonSerializer.Serialize(config,jsonOptions);

            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = _exePath,
                        RedirectStandardInput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    },
                    EnableRaisingEvents = true
                };

                process.Exited += (s, e) =>
                {
                    Log.Information("Backup process exited | PID={PID} | ConfigId={id} | ExitCode={code}",
                        process.Id, id, process.ExitCode);
                };

                process.Start();
                Log.Information("Backup process started | PID={PID} | ConfigId={id}", process.Id, id);

                process.StandardInput.Write(payload);
                process.StandardInput.Close();
                Log.Information("Payload sent | ConfigId={id}", id);

                return process;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to start backup process | ConfigId={id}", id);
                return null;
            }
        }
    }
}