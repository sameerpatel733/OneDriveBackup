using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Extractor.Interface;
using FileBackupServer.Interface;
using OneDriveBackup.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace Extractor
{
    internal class RabbitMqConsumerService : IRabbitMqConsumerService
    { 
        private readonly IScanDirectories _scanner;
        private const string QueueName = "Extractor";
        private const string HostName = "localhost";

        // DI will automatically provide IScanDirectories here
        public RabbitMqConsumerService(IScanDirectories scanner)
        {
            _scanner = scanner;
        }

        /// <summary>
        /// Begins consuming messages from the configured queue asynchronously and processes each message as it arrives.
        /// </summary>
        /// <returns>A task that represents the asynchronous consume operation. The task completes only when the consuming
        /// process is stopped or canceled.</returns>
        public async Task StartConsumingAsync()
        {
            // connection factory setup
            var factory = new ConnectionFactory { HostName = HostName };

            //create connectio and channel with async methods and proper disposal
            await using var connection = await factory.CreateConnectionAsync();

            // explicitly naming the cancellationToken parameter
            await using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);

            await channel.BasicQosAsync(0, 1, false);

            var consumer = new AsyncEventingBasicConsumer(channel);

            // for case-insensitive deserialization of JSON properties
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var rawMessage = Encoding.UTF8.GetString(body);
                    var queueMessage = JsonSerializer.Deserialize<QueueMessage>(rawMessage, jsonOptions);

                    if (queueMessage == null) throw new Exception("Deserialized QueueMessage was null.");

                    string directoryId = queueMessage.payLoad;
                    Log.Information("[EXTRACTOR] Processing DirectoryId={Id}", directoryId);

                    var config = JsonSerializer.Deserialize<BackupConfig>(queueMessage.configJson, jsonOptions);
                    if (config == null) throw new Exception("Deserialized BackupConfig was null.");

                    // Call the scanning method with the extracted parameters
                    await _scanner.ScanDirectoryById(directoryId, config.Accesstoken, config.UserId, Convert.ToInt32(config.ConfigId));

                    await channel.BasicAckAsync(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "[EXTRACTOR] Fatal error processing message");
                    await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
                }
            };

            await channel.BasicConsumeAsync(queue: QueueName, autoAck: false, consumer: consumer);
            await Task.Delay(Timeout.Infinite);
        }
    }
}