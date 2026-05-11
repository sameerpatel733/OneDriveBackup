using System.Text;
using oneDriveAutoBackupService.Interface;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace oneDriveAutoBackupService.BLL
{
    public class RabbitMqListener : IRabbitMqListener
    {
        private readonly string _queueName = "BackupQueue";
        private readonly string _hostName = "localhost";

        // This method listens to the RabbitMQ queue and processes incoming messages from UI
        public async Task StartListeningAsync(Action<string> onMessageReceived, CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory { HostName = _hostName };
            using var connection = await factory.CreateConnectionAsync();
            using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(_queueName, true, false, false);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);

                Log.Information("RabbitMQ message received: {Message}", message);

                await channel.BasicAckAsync(ea.DeliveryTag, false);
                onMessageReceived?.Invoke(message); // Pass userId
            };

            await channel.BasicConsumeAsync(_queueName, false, consumer);

            // Wait until the service is stopped
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}