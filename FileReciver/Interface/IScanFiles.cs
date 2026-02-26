using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace FileBackupClient.Interface
{
    interface IScanFiles
    {
        Task ScanFilesByDirectoryId(string token, string dir, int parentDirectoryId);

    }
}
