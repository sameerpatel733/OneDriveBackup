using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackupServer.Interface
{
    public interface ISystemRecovery
    {
        Task CleanUpPreviousStateAsync();
    }
}
