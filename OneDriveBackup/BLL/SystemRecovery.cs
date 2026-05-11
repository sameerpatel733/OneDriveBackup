using System.Threading.Tasks;
using FileBackupServer.Interface;
using OneDriveBackupServer.Interface;
using RabbitMQ.Client;
using Serilog;

namespace OneDriveBackup.BLL
{
    public class SystemRecovery : ISystemRecovery
    {
        private readonly IDirectoryOperationInDB _repo;

        public SystemRecovery(IDirectoryOperationInDB repo)
        {
            _repo = repo;
        }


        public async Task CleanUpPreviousStateAsync()
        {
            Log.Information("Checking for unfinished state from previous run...");

            // 1. Reset Database State
            int resetDirs = _repo.ResetStuckDirectories();
            int resetFiles = _repo.ResetStuckFiles();

            if (resetDirs > 0 || resetFiles > 0)
            {
                Log.Warning("Recovered interrupted state: {dirs} directories and {files} files reset to ready. They will be reprocessed.", resetDirs, resetFiles);
            }
            else
            {
                Log.Information("No interrupted state found. Clean startup.");
            }

            // 2. Purge RabbitMQ Queues safely before workers start
            var rmqFactory = new ConnectionFactory { HostName = "localhost" };
            await using var rmqConnection = await rmqFactory.CreateConnectionAsync();
            await using var rmqChannel = await rmqConnection.CreateChannelAsync();

            await rmqChannel.QueuePurgeAsync("Extractor");
            await rmqChannel.QueuePurgeAsync("FileReciver");

            Log.Information("RabbitMQ queues purged.");
        }
    }
}