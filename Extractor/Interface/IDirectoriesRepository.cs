using System;
using System.Collections.Generic;
using System.Text;


namespace FileBackupServer.Interface
{
    internal interface IDirectoriesRepository
    {
        int SaveDirectories(DirectoryInfo di, int parentDirectoryId);
        string GetDirectoryIdByPath(int dirId);
        //int GetDirectoryIdByPath(string fullPath);
        void UpdateDirectoryStatus(int directoryId, int directoryScanStatus);
    }
}
