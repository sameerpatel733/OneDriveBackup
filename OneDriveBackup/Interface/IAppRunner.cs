using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackupServer.Interface
{
    public interface IAppRunner
    {
        Task RunAsync(int configId, int workerId);
    }
}
