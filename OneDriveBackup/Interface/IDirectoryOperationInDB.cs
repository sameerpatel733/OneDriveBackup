using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace FileBackupServer.Interface
{
    internal interface IDirectoryOperationInDB
    {
        int SaveDirectories(DriveItem di, int parentDirectoryId);
        void UpdateDirectoryStatus(int directoryId, int directoryScanStatus);
        List<(int directoryId, string path)> GetDirectoriesId();
        /*List<string> GetDirectoriesId();*/
        List<int> GetBatchofFiles();
        bool DirectoryExists(string fullPath);
        void ResetStatusOfDirectory(string sourcePath);  
    }
}
