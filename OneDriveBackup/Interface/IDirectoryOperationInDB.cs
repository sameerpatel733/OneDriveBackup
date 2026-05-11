using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace FileBackupServer.Interface
{
    public interface IDirectoryOperationInDB
    {
        string GetConfigById(int configId);
        string GetUserIdById(int configId);
        void updatestatusofconfig(int id, int status);
        void updateTimeofconfig(int id);
        List<string> GetDirectoriesId(int configId);
        int SaveDirectories(DriveItem di, int parentDirectoryId, string userId, int dataSetId);
        void UpdateDirectoryStatus(string directoryId, int directoryScanStatus);
        List<string> GetBatchofFiles(int configId);
        bool DirectoryExists(string fullPath);
        void ResetStatusOfDirectory(string sourcePath);
        int  ResetStuckDirectories();
        int ResetStuckFiles();
    }
}
