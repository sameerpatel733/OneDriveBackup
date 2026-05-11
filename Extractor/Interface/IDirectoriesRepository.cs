using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;


namespace FileBackupServer.Interface
{
    internal interface IDirectoriesRepository
    {
        void UpdateDirectoryStatusForSearch(string SearchId, int directoryScanStatus);
        (int SearchId, string ConfigJson) GetConfigWithSearchId(string userId, int configId);
        List<(int dirid, string dirpath, string userId)> GetDirectoryUniqueIdByPath(string dirId);
        void UpdateDirectoryStatus(int directoryId, int directoryScanStatus);
        int SaveDirectories(DriveItem driveItem, int v,string userId,int dataSetId);
    }
}
