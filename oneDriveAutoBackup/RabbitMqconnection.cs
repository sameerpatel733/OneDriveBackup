using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace oneDriveAutoBackupService
{
    public class RabbitMqConnection
    {
        // Action called when userId received — triggers Worker immediately
        private readonly Action<string> _onMessageReceived;

        public RabbitMqConnection(Action<string> onMessageReceived)
        {
            _onMessageReceived = onMessageReceived;
        }

        public async Task StartListeningAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory { HostName = "localhost" };
            var connection = await factory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "BackupQueue",
                durable: true,
                exclusive: false,
                autoDelete: false);

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                string json = Encoding.UTF8.GetString(ea.Body.ToArray());

                Log.Information("Message received from WinForms: {json}", json);
                string userId = json;
                // Acknowledge message
                await channel.BasicAckAsync(ea.DeliveryTag, false);

                // Trigger Worker immediately
                _onMessageReceived?.Invoke(userId);
            };

            await channel.BasicConsumeAsync(
                queue: "BackupQueue",
                autoAck: false,
                consumer: consumer);

            // Keep listening until cancelled
            while (!stoppingToken.IsCancellationRequested)
                await Task.Delay(1000, stoppingToken);
        }
    }
}