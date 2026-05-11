using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace oneDriveAutoBackupService.Interface
{
    public interface IBackupRunner
    {
        List<Process> RunForConfig(int id, string json, string userId);
    }
}
