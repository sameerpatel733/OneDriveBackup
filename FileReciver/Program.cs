using System;
using System.Threading;
using System.Threading.Tasks;
using FileBackupClient.Interface;
using FileReciver.BLL;
using FileReciver.Interface;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FileReciver
{
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            // Configure Serilog
            LoggerInvoke.SetupLogger();

            try
            {
                Log.Information("Starting FileReceiver Service...");

                // Configure services and start consuming messages
                var serviceProvider = LoggerInvoke.ConfigureServices();
                var receiver = serviceProvider.GetRequiredService<IReceiver>();
                // Start consuming messages in a background task
                await receiver.StartConsumingAsync();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "FileReceiver Service terminated unexpectedly.");
            }
            finally
            {
                Log.Information("FileReceiver Service stopped.");
                Log.CloseAndFlush();
            }
        }
    }
}