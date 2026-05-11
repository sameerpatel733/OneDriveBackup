using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FileBackupClient.Interface;
using FileReciver.Interface;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace FileBackupClient.BLL
{
    internal class Receiver : IReceiver
    {
        private readonly IFilesRepositories _repo;
        private readonly IScanFiles _scan;
        private readonly IConnectionFactory _connectionFactory;
        private readonly IhttpclientConnection _connection;
        private const string QueueName = "FileReciver";

        public Receiver(IFilesRepositories repo, IScanFiles scan, IConnectionFactory connectionFactory, IhttpclientConnection connection)
        {
            _repo = repo;
            _scan = scan;
            _connectionFactory = connectionFactory;
            _connection = connection;
        }

        /// <summary>
        /// Begins consuming messages from the configured queue and processes each message asynchronously. The method
        /// listens indefinitely until the application is stopped.
        /// </summary>
        /// <returns>A task that represents the asynchronous consume operation. The task completes only when the consuming
        /// process is stopped.</returns>
        /// <exception cref="Exception">Thrown if an error occurs during message processing, such as deserialization failures or repository update
        /// errors.</exception>
        public async Task StartConsumingAsync()
        {
            // 1. Use the injected connection factory
            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
            await channel.BasicQosAsync(0, 1, false);

            // for deserialization, we want to ignore case sensitivity to avoid issues with property naming conventions
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (sender, args) =>
            {
                try
                {
                    // Global try-catch ensures we never leave a message hanging if deserialization fails
                    var rawMessage = Encoding.UTF8.GetString(args.Body.ToArray());
                    var msg = JsonSerializer.Deserialize<QueueMessage>(rawMessage, jsonOptions);
                    if (msg == null) throw new Exception("Deserialized QueueMessage was null.");

                    var config = JsonSerializer.Deserialize<BackupConfig>(msg.configJson, jsonOptions);
                    if (config == null) throw new Exception("Deserialized BackupConfig was null.");

                    // get directory details based on the payload, which is expected to be a search term or identifier for the directory to process
                    var pathInfo = _repo.GetDirectoriesFullPath(msg.payLoad);
                    if (pathInfo == null || pathInfo.Count == 0) throw new Exception($"No directory found for payload: {msg.payLoad}");

                    var directoryId = pathInfo[0].Item1;
                    var dirpath = pathInfo[0].Item2;
                    var userId = pathInfo[0].Item3;

                    try
                    {
                        // Update the directory status to "in process" (status code 2) before starting the backup process
                        _repo.UpdateDirectoriesStatus(directoryId, 2);
                        Log.Information("[RECEIVER] Directory backup in process | Path={Path}", dirpath);

                        // Call the scanning service to process files in the directory. This is where the main backup logic would be executed.
                        await _scan.ScanFilesByDirectoryId(msg.payLoad, directoryId, userId, config.Accesstoken, Convert.ToInt32(config.ConfigId));

                        //update the directory status to "completed" (status code 5) after successful backup. If the update is successful
                        int effectedrowCount = _repo.UpdateDirectoriesStatus(directoryId, 5);
                        // this condition for search term backup, if the effected row count is 1 then we will update the directory status for search term to completed (status code 5)
                        Log.Error("[RECEIVER] UpdateDirectoriesStatus returned {Count} for DirectoryId={DirectoryId}", effectedrowCount, directoryId);
                        if (effectedrowCount == 1) 
                        {
                            _repo.updateDirectoryStatusForSearchTerm(config.ConfigId, 5);
                        }
                        Log.Information("[RECEIVER] Directory backup is completed | Path={Path}", dirpath);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "[RECEIVER] Error occurred while processing directory | Path={Path}", dirpath);
                        _repo.UpdateDirectoriesStatus(directoryId, 3);
                        throw; 
                    }

                    await channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "[RECEIVER] Fatal error processing message. Requeueing skipped.");
                    await channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false);
                }
            };

            await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer);
            await Task.Delay(Timeout.Infinite);
        }
    }
}