using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace FileBackupServer.Interface
{
    internal interface IScanDirectories
    {
        
         Task ScanDirectoryById(string directoryId,string token,string userId ,int configId);
    }
}
