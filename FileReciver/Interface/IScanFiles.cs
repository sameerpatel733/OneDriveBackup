using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using OneDriveBackup.Models;

namespace FileBackupClient.Interface
{
    interface IScanFiles
    {
        Task ScanFilesByDirectoryId(string folderPath, int parentDirectoryId,  string userId, string token,int configId);
    }
}
