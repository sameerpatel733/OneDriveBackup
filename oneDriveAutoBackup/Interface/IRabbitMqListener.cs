using System;
using System.Collections.Generic;
using System.Text;

namespace oneDriveAutoBackupService.Interface
{
    public interface IRabbitMqListener
    {
        Task StartListeningAsync(Action<string> onMessageReceived, CancellationToken stoppingToken);
    }
}
