using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FileBackupServer.Interface;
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
        public async Task WorkerLoop(int workerId, CancellationToken token)
        {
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

                List<int> jobs = new List<int>();
                if (fileQueueCount == 0)
                {
                    jobs = _repo.GetBatchofFiles();        // files CopyStatus = 1
                }
                int dbCountOfFiles = jobs.Count;

                var directoriesId = _repo.GetDirectoriesId(); 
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
                        var body = Encoding.UTF8.GetBytes(d.ToString());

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
                        var body = Encoding.UTF8.GetBytes(job.ToString());

                        await channel.BasicPublishAsync(
                            exchange: "",
                            routingKey: "FileReciver",
                            body: body);

                        Log.Information("Sent Directory Id {Id} to FileReciver | WorkerId={WorkerId}", job, workerId);
                    }
                }
                await Task.Delay(TimeSpan.FromSeconds(10), token);
            }
        }
    }
} 
