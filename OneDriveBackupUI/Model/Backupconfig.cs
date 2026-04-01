using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace OneDriveBackupUI.Model
{
    public class Backupconfig
    {
        public string ClientId { get; set; }
        public string Accesstoken { get; set; }
        public List<BackupFolder> Folders { get; set; }
        [JsonIgnore]                          // never serialize token to UI
        public int ConfigId { get; set; }
    }
    public class BackupFolder
    {
        public string FolderName { get; set; }
        public string FolderId { get; set; }
    }
    public class FilterOptions
    {
        public string SearchText { get; set; }
        public string SearchType { get; set; }

        public bool IsDateFilterEnabled { get; set; }
        public string DateMode { get; set; }   // Range / Before / After
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
