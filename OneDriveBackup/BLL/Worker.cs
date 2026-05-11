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

        /// <summary>
        /// Worker loop that continuously checks for new jobs and sends them to the appropriate queues
        /// </summary>
        public async Task WorkerLoop(int workerId, BackupConfig config ,CancellationToken token)
        {
            string configJsonString = JsonSerializer.Serialize(config);
         
            // RabbitMQ connection
            var factory = new ConnectionFactory
            {
                HostName = "localhost"
            };
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

           /* await channel.QueueDeleteAsync("FileReciver");
            await channel.QueueDeleteAsync("Extractor");*/


            while (!token.IsCancellationRequested)
            {
                //  Always refresh queue info
                var fileQueueInfo = await channel.QueueDeclareAsync(
                    queue: "FileReciver",
                    durable: true,
                    exclusive: false,
                    autoDelete: false);

                var extractorQueueInfo = await channel.QueueDeclareAsync(
                    queue: "Extractor",
                    durable: true,
                    exclusive: false,
                    autoDelete: false);

                List<string> jobs = new List<string>();
                if (fileQueueInfo.MessageCount == 0)
                {
                    jobs = _repo.GetBatchofFiles(config.ConfigId);        // files CopyStatus = 1
                }

                var directoriesId = _repo.GetDirectoriesId(config.ConfigId); 
                
                //  EXIT CONDITION
                if (fileQueueInfo.MessageCount == 0 && jobs.Count == 0 && directoriesId.Count == 0 && extractorQueueInfo.MessageCount == 0)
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

                if (directoriesId.Count > 0)
                {
                    foreach (var d in directoriesId)
                    {
                        var message = new QueueMessage
                        {
                            payLoad = d.ToString(),
                            configJson = configJsonString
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
                if (jobs.Count > 0)
                {
                    foreach (var job in jobs)
                    {
                        var message = new QueueMessage
                        {
                            payLoad = job.ToString(),
                            configJson = configJsonString
                        };
                        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

                        await channel.BasicPublishAsync(
                            exchange: "",
                            routingKey: "FileReciver",
                            body: body);

                        Log.Information("Sent Directory Id {Id} to FileReciver | WorkerId={WorkerId}", job, workerId);
                    }
                }
                bool hadWork = directoriesId.Count > 0 || jobs.Count > 0
                || fileQueueInfo.MessageCount > 0 || extractorQueueInfo.MessageCount > 0;

                if (!hadWork)
                    await Task.Delay(TimeSpan.FromSeconds(15), token);
            }
        }
    }
} 

