using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Models
{
    public class BackupConfig
    {
        public string UserId { get; set; }
        public int ConfigId { get; set; }
        public string ClientId { get; set; }
        public string Accesstoken { get; set; }
        public List<BackupFolder> Folders { get; set; }
        public List<QueueMessage> QueueMessages { get; set; }
    }
    public class BackupFolder
    {
        public string FolderName { get; set; }
        public string FolderId { get; set; }
        public string FolderPath { get; set; }
    }

    public class QueueMessage 
    {
        public string payLoad { get; set; }
        public string configJson { get; set; }
    }

    public class FilterOptions
    {
        public string? SearchText { get; set; }
        public string? SearchType { get; set; }
        public bool IsDateFilterEnabled { get; set; }
        public string? DateMode { get; set; }
        public DateTime? FromDate { get; set; }  // MUST be nullable
        public DateTime? ToDate { get; set; }    // MUST be nullable
    }
}
