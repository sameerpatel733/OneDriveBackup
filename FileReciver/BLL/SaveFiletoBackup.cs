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

        /// <summary>
        /// Ensures that the backup folder exists by creating it if it does not already exist.
        /// </summary>
        public void FolderInitialize() 
        {
            if (!Directory.Exists(BackupFolder)) 
            {
                Directory.CreateDirectory(BackupFolder);
            }
        }

        /// <summary>
        /// Calculates the starting file ID of the folder that contains the specified file.
        /// </summary>
        /// <returns>The starting file ID of the folder that contains the specified file.</returns>
        private int GetFolderStartId(int fileId) 
        {
            return ((fileId-1) / MaxFilesPerFolder) * MaxFilesPerFolder + 1;
        }

        /// <summary>
        /// Gets the full path to the backup folder for the specified folder ID, creating the folder if it does not
        /// exist.
        /// </summary>
        /// <returns>The full path to the backup folder corresponding to the specified folder ID.</returns>
        private string GetFolderPath(int folderstartId) 
        {
            string folderPath = Path.Combine(BackupFolder, folderstartId.ToString());

            if (!Directory.Exists(folderPath)) 
            {
                Directory.CreateDirectory(folderPath);
            }

            return folderPath;
        }

        /// <summary>
        /// file copy to folder
        /// </summary>
        /// <returns>destinataion path of file</returns>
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