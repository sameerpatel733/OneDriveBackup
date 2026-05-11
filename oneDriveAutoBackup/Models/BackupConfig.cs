using System;
using System.Collections.Generic;
using System.Text;

namespace oneDriveAutoBackupService.Models
{
    public class BackupConfig
    {
        public string UserId { get; set; }
        public int ConfigId { get; set; }
        public string ClientId { get; set; }
        public string Accesstoken { get; set; }
        public List<BackupFolder> Folders { get; set; }
    }

    public class BackupFolder
    {
        public string FolderName { get; set; }
        public string FolderId { get; set; }
    }
}