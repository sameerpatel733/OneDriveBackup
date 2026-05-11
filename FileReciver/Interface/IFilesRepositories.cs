using System;
using System.Collections.Generic;
using System.Text;
using FileBackupClient.Models;
using OneDriveBackup.Models;


namespace FileBackupClient.Interface
{
    public interface IFilesRepositories
    {
        string GetDirectoryName(int directoryId, string userId);
        string GetConfig(string userId, int configId);
        List<(int, string, string)> GetDirectoriesFullPath(string directoryId);
        int saveFiles(OneDriveFileInfo fi, int DirectoryId,string userId,int dataSetId);
        void saveNativeLocation(int fileId, string NativeLoaction);
        void UpdateFileStatus(int fileId, int CopyStatus);
        int UpdateDirectoriesStatus(int directoryId, int status);
        FileDto GetFile(int directoryId, string fileName);
        string GetDirectoryUniqueId(int directoryId, string userId);
        void updateDirectoryStatusForSearchTerm(int configId, int status);
    }
}
