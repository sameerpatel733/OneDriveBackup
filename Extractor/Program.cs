using System;
using System.Threading;
using System.Threading.Tasks;
using Extractor.BLL;
using Extractor.Interface;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace Extractor
{
    internal class Program
    {
        private static async Task Main(string[] args)
        {
            // Initialize Serilog logger
            LoggerInvoke.SetupLogger();

            try
            {
                Log.Information("Starting Extractor Service...");
                // Configure services and start consuming messages
                var serviceProvider = LoggerInvoke.ConfigureServices();
                var consumerService = serviceProvider.GetRequiredService<IRabbitMqConsumerService>();
                // Start the RabbitMQ consumer service
                await consumerService.StartConsumingAsync();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Extractor Service terminated unexpectedly.");
            }
            finally
            {
                Log.Information("Extractor Service stopped.");
                Log.CloseAndFlush();
            }
        }
    }
}