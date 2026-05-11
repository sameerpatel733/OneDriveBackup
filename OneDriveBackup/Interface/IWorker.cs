using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace FileBackupServer.Interface
{
    public interface IWorker
    {
        Task WorkerLoop(int workerId, BackupConfig config, CancellationToken token);
    }
}
