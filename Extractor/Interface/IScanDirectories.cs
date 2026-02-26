using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupServer.Interface
{
    internal interface IScanDirectories
    {
        //void ScanDirectory(string rootPath);
        //void ScanDirectoryById(int directoryId);
         Task ScanDirectoryById(int directoryId);
    }
}
