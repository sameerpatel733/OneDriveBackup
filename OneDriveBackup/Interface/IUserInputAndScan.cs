using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupServer.Interface
{
    internal interface IUserInputAndScan
    {
        Task workerDeclaration();
        void StartChildProcesses();
        void KillChildProcesses();
    }
}
