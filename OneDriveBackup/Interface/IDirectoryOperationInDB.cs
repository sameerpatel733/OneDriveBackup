using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace FileBackupServer.Interface
{
    public interface IDirectoryOperationInDB
    {
        void updatestatusofconfig(int id, int status);
        void updateTimeofconfig(int id);
        List<string> GetDirectoriesId(string UserId);
        int SaveDirectories(DriveItem di, int parentDirectoryId, string userId);
        void UpdateDirectoryStatus(string directoryId, int directoryScanStatus);
        List<string> GetBatchofFiles(string userId);
        bool DirectoryExists(string fullPath);
        void ResetStatusOfDirectory(string sourcePath);
        int  ResetStuckDirectories();
        int ResetStuckFiles();
    }
}
