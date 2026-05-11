using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupServer.Interface
{
    public interface IWorkerDeclarer
    {
        Task workerDeclaration(int configId);
        void StartChildProcesses();
        void KillChildProcesses();
    }
}
