using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupClient.Models
{
    public class FileDto
    {
        public int FileId { get; set; }
        public string FileName { get; set; }
        public DateTime FileModifiededDate { get; set; }
        public long FileSize { get; set; }
    }

}
