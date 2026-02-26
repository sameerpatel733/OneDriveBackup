using System.Text;
using Extractor.DAL;
using FileBackupServer.BLL;
using FileBackupServer.Interface;
using Microsoft.Extensions.DependencyInjection;
using OneDriveBackup.BLL;
using OneDriveBackup.Interface;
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
                @"C:\Users\HP\OneDrive\Desktop\FileBackupLogs\ExtractorAuditReport-.txt",
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                shared: true,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        var services = new ServiceCollection();


        string connectionString =
            "Server=DESKTOP-18ECICS;Database=FileBackup;Trusted_Connection=True;TrustServerCertificate=True;";
        services.AddSingleton<IDbConnectionFactory>(_ =>
            new SqlDbConnectionFactory(connectionString));
        services.AddTransient<IDirectoriesRepository, DirectoriesRepository>();
        services.AddTransient<IScanDirectories, ScanDirectories>();
        services.AddTransient<IhttpclientConnection, httpclientConnection>();

        var serviceProvider = services.BuildServiceProvider();
        var scanner = serviceProvider.GetRequiredService<IScanDirectories>();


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

        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            int directoryId = int.Parse(Encoding.UTF8.GetString(body));


            await scanner.ScanDirectoryById(directoryId);
            await channel.BasicAckAsync(ea.DeliveryTag, false);

        };
        await channel.BasicQosAsync(0, 1, false);
        await channel.BasicConsumeAsync(queue: "Extractor", autoAck: false, consumer: consumer);
    }
}

