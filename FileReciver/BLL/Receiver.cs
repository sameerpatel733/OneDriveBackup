using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using FileBackupClient.DAL;
using FileBackupClient.Interface;
using FileReciver.Interface;
using Microsoft.Identity.Client;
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

        public Receiver(IFilesRepositories repo, IScanFiles scan,IConnectionFactory connectionFactory,IhttpclientConnection connection)
        {
            _repo = repo;
            _scan = scan;
            _connectionFactory = connectionFactory;
            _connection = connection;
        }

        public async Task receiver() 
        {
            // declare RabbitMq connection
            var factory = new ConnectionFactory()
            {
                HostName = "localhost"
            };
            var connection = await factory.CreateConnectionAsync();
            var channel = await connection.CreateChannelAsync();

            // queue declare
            await channel.QueueDeclareAsync(queue: "FileReciver", durable: true, exclusive: false, autoDelete: false, arguments: null);
            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            // Recived mesage from FileReciver Queue
            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (sender, args) =>
            {
                var rawMessage = Encoding.UTF8.GetString(args.Body.ToArray());
                var msg = JsonSerializer.Deserialize<QueueMessage>(rawMessage, jsonOptions);
                var config = JsonSerializer.Deserialize<BackupConfig>(msg.configJson, jsonOptions);
                // get directory path from directory id
                var path = _repo.GetDirectoriesFullPath(msg.payLoad);
                var directoryId = path[0].Item1;
                var dirpath = path[0].Item2;
                var userId = path[0].Item3;
                try
                {
                    // update directory watch status to 2
                    _repo.UpdateDirectoriesStatus(directoryId, 2);
                    Log.Information("Directory backup in process   | Path={Path}" , dirpath);
                    
                    // scan files of directory by path 
                    await _scan.ScanFilesByDirectoryId(msg.payLoad, directoryId,userId,config.Accesstoken,Convert.ToInt32(config.ConfigId));

                    // update directory watch status to 5
                    _repo.UpdateDirectoriesStatus(directoryId, 5);
                    Log.Information("Directory backup is completed | Path={Path}", dirpath);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error occurred while processing directory | Path={Path}", dirpath);
                    // update directory watch status to 3
                    _repo.UpdateDirectoriesStatus(directoryId, 3);
                    Log.Error("Directory backup is fail | Path={Path}", dirpath);
                }
                Console.WriteLine("Consumer recived " + dirpath);
                await Task.Delay(100);
                await channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                await Task.CompletedTask;
            };
            await channel.BasicQosAsync(0, 1, false);
            await channel.BasicConsumeAsync(queue: "FileReciver", autoAck: false, consumer: consumer);
        }
    }
}