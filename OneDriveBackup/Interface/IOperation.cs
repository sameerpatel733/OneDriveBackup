using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Interface
{
    internal interface IOperation
    {
        /*Task Scanittative(string token);*/
        Task StartBackupAsync(string token, string rootFolderPath, string userId);
    }
}
