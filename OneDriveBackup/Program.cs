using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using FileBackupServer.BLL;
using FileReciver.BLL;
using OneDriveBackupServer.Interface;

class Program
{
    public static async Task Main(string[] args)
    {
        LoggerInvoke.SetupLogger();

        try
        {
            var provider = LoggerInvoke.ConfigureServices();
            var appRunner = provider.GetRequiredService<IAppRunner>();
            if (args.Length >= 1 && int.TryParse(args[0], out int configId))
            {
                int workerId = args.Length == 2 ? int.Parse(args[1]) : 0;
                await appRunner.RunAsync(configId, workerId);
            }
            else
            {
                Log.Error("Invalid arguments. Exiting.");
            }
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Unhandled exception in Main. Process will exit.");
            Environment.Exit(1);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
