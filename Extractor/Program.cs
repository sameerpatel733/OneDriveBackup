using System.Text;
using System.Text.Json;
using Extractor.DAL;
using FileBackupServer.BLL;
using FileBackupServer.Interface;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;
using static FileBackupServer.DAL.DbConnection;

internal class Program
{
    private static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .WriteTo.File(
                @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\ExtractorReport-.txt",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                shared: true,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        var services = new ServiceCollection();


        string connectionString =
            "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";
        services.AddSingleton<IDbConnectionFactory>(_ =>
            new SqlDbConnectionFactory(connectionString));
        services.AddTransient<IDirectoriesRepository, DirectoriesRepository>();
        services.AddTransient<IScanDirectories, ScanDirectories>();
        services.AddTransient<IhttpclientConnection, httpclientConnection>();

        var serviceProvider = services.BuildServiceProvider();
        var scanner = serviceProvider.GetRequiredService<IScanDirectories>();
        var httpconnection = serviceProvider.GetRequiredService<IhttpclientConnection>();


        var factory = new ConnectionFactory()
        {
            HostName = "localhost"
        };

        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: "Extractor",
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        var consumer = new AsyncEventingBasicConsumer(channel);
        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        consumer.ReceivedAsync += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var rawmessage = Encoding.UTF8.GetString(body);
                var queueMessage = JsonSerializer.Deserialize<QueueMessage>(rawmessage, jsonOptions);
                string directoryId = queueMessage.payLoad;
                Log.Information("[EXTRACTOR] DirectoryId={Id}", directoryId);

                var config = JsonSerializer.Deserialize<BackupConfig>(queueMessage.configJson, jsonOptions);
                string token = config.Accesstoken;
                await scanner.ScanDirectoryById(directoryId, token, config.UserId, Convert.ToInt32(config.ConfigId));
                await channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {        
                Log.Error(ex, "[EXTRACTOR] Fatal error processing message");
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: false);
            }
        };
        await channel.BasicQosAsync(0, 1, false);
        await channel.BasicConsumeAsync(queue: "Extractor", autoAck: false, consumer: consumer);
        await Task.Delay(Timeout.Infinite);
    }
}

