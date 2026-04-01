using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using FileBackupServer.Interface;
using OneDriveBackup.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog;

namespace FileBackupServer.BLL
{
    internal class Worker : IWorker
    {
        private readonly IDirectoryOperationInDB _repo;
        
        public Worker(IDirectoryOperationInDB directoryOperationInDB)
        {
            _repo = directoryOperationInDB;
        }
        int idleCounter = 0;
        public async Task WorkerLoop(int workerId, string configjson ,CancellationToken token)
        {
            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var configs = JsonSerializer.Deserialize<BackupConfig>(configjson,jsonOptions);
            string UserId = configs.UserId;
            // RabbitMQ connection
            var factory = new ConnectionFactory
            {
                HostName = "localhost"
            };
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();


            while (!token.IsCancellationRequested)
            {
                //  Always refresh queue info
                var fileQueueInfo = await channel.QueueDeclareAsync(
                    queue: "FileReciver",
                    durable: true,
                    exclusive: false,
                    autoDelete: false);

                uint fileQueueCount = fileQueueInfo.MessageCount;

                var extractorQueueInfo = await channel.QueueDeclareAsync(
                    queue: "Extractor",
                    durable: true,
                    exclusive: false,
                    autoDelete: false);

                uint extractorQueueCount = extractorQueueInfo.MessageCount;

                List<string> jobs = new List<string>();
                if (fileQueueCount == 0)
                {
                    jobs = _repo.GetBatchofFiles(UserId);        // files CopyStatus = 1
                }
                int dbCountOfFiles = jobs.Count;

                var directoriesId = _repo.GetDirectoriesId(UserId); 
                int dbCountOfDir = directoriesId.Count;
                
                //  EXIT CONDITION
                if (fileQueueCount == 0 &&  dbCountOfFiles == 0 && dbCountOfDir == 0 && extractorQueueCount == 0)
                {
                    idleCounter++;

                    Log.Information("Worker {WorkerId} idle check {Count}", workerId, idleCounter);

                    if (idleCounter >= 3) // wait 3 cycles (30 seconds)
                    {
                        break;
                    }
                }       
                else
                {
                    idleCounter = 0; // reset if work found
                }

                if (dbCountOfDir > 0)
                {
                    foreach (var d in directoriesId)
                    {
                        var message = new QueueMessage
                        {
                            payLoad = d.ToString(),
                            configJson = configjson
                        };

                        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                        await channel.BasicPublishAsync(
                            exchange: "",
                            routingKey: "Extractor",
                            body: body);

                        Log.Information("Sent Directory Id {DirectoryId} to Extractor | WorkerId={WorkerId}", d, workerId);
                    }
                }

                // SEND FILES TO FILERECIVER
                if (dbCountOfFiles > 0)
                {
                    foreach (var job in jobs)
                    {
                        var message = new QueueMessage
                        {
                            payLoad = job.ToString(),
                            configJson = configjson
                        };
                        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                        await channel.BasicPublishAsync(
                            exchange: "",
                            routingKey: "FileReciver",
                            body: body);

                        Log.Information("Sent Directory Id {Id} to FileReciver | WorkerId={WorkerId}", job, workerId);
                    }
                }
                bool hadWork = dbCountOfDir > 0 || dbCountOfFiles > 0
                || fileQueueCount > 0 || extractorQueueCount > 0;

                if (!hadWork)
                    await Task.Delay(TimeSpan.FromSeconds(15), token);
            }
        }
    }
} 
