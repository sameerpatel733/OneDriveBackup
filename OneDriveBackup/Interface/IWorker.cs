using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupServer.Interface
{
    internal interface IWorker
    {
        Task WorkerLoop(int workerId, string configjson, CancellationToken token);
    }
}
