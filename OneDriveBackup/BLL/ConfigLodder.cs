using System.Text.Json;
using FileBackupServer.Interface;
using OneDriveBackup.Models;
using OneDriveBackupServer.Interface;
using Serilog;

namespace OneDriveBackup.BLL
{
    public class ConfigLoader : IConfigLodder
    {
        private readonly IDirectoryOperationInDB _repo;

        // Inject the repository so the loader can fetch data
        public ConfigLoader(IDirectoryOperationInDB repo)
        {
            _repo = repo;
        }

        /// <summary>
        /// Loads the backup configuration for the specified configuration ID and validates its contents.
        /// </summary>
        /// <returns>A validated instance of the backup configuration if loading and deserialization succeed; otherwise, null.</returns>
        public BackupConfig? LoadAndValidateConfig(int configId)
        {
            // 1. Fetch the data
            var rawconfig = _repo.GetConfigById(configId);
            string userId = _repo.GetUserIdById(configId);

            // 2. Validate DB output
            if (string.IsNullOrWhiteSpace(rawconfig))
            {
                Log.Error("CRITICAL: Database returned NULL or empty string for ConfigId={id}. Check your UserInfo table!", configId);
                return null;
            }

            Log.Information("Successfully fetched raw JSON from DB for ConfigId={id}", configId);

            // 3. Deserialize
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var config = JsonSerializer.Deserialize<BackupConfig>(rawconfig, jsonOptions);

            if (config == null)
            {
                Log.Error("CRITICAL: JSON Deserialization returned null. The JSON might be malformed for ConfigId={id}.", configId);
                return null;
            }

            // 4. Attach IDs
            config.ConfigId = configId;
            config.UserId = userId;
            return config;
        }
    }
}