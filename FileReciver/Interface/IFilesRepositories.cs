using System;
using System.Collections.Generic;
using System.Text;
using FileBackupClient.Models;
using OneDriveBackup.Models;


namespace FileBackupClient.Interface
{
    public interface IFilesRepositories
    {
        int saveFiles(OneDriveFileInfo fi, int DirectoryId);
        string GetDirectoriesFullPath(int directoryId);
        void saveNativeLocation(int fileId, string NativeLoaction);
        void UpdateFileStatus(int fileId, int CopyStatus);
        void UpdateDirectoriesStatus(int directoryId, int status);
        FileDto GetFile(int directoryId, string fileName);
    }
}
