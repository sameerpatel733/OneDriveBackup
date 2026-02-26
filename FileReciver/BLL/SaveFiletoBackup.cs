using System;
using System.Collections.Generic;
using System.Text;
using FileReciver.Interface;

namespace OneDriveBackup.BLL
{
    internal class SaveFiletoBackup : ISaveFiletoBackup
    {
        static string BackupFolder = @"C:\FileBackupStorage";
        const int MaxFilesPerFolder = 5;

        // create folder if not exists
        public void FolderInitialize() 
        {
            if (!Directory.Exists(BackupFolder)) 
            {
                Directory.CreateDirectory(BackupFolder);
            }
        }

        // for set folder name id
        private int GetFolderStartId(int fileId) 
        {
            return ((fileId-1) / MaxFilesPerFolder) * MaxFilesPerFolder + 1;
        }

        // return folder path with sub folders 
        private string GetFolderPath(int folderstartId) 
        {
            string folderPath = Path.Combine(BackupFolder, folderstartId.ToString());

            if (!Directory.Exists(folderPath)) 
            {
                Directory.CreateDirectory(folderPath);
            }

            return folderPath;
        }

        // file copy to folder
        public string FileCopyToBackup(Stream contentStream,string originalPath ,int fileId) 
        {
            
            int folderStartId = GetFolderStartId(fileId);
            string FolderPath = GetFolderPath(folderStartId);
            string fileExtension = Path.GetExtension(originalPath);

            // declare file name 
            string newFileName = $"{fileId}{fileExtension}";

            // copy file to destination loction
            string destinationPath = Path.Combine(FolderPath, newFileName);
            /*File.Copy(originalPath, destinationPath, true);*/
            using (var fs = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                contentStream.CopyTo(fs);
            }
            return destinationPath;
        }
    }
}