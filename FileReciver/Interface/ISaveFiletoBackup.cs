using System;
using System.Collections.Generic;
using System.Text;

namespace FileReciver.Interface
{
    interface ISaveFiletoBackup
    {
        void FolderInitialize();

        string FileCopyToBackup(Stream contentStream, string originalPath, int fileId);
    }
}
