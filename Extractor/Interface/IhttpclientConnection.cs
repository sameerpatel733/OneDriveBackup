using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Interface
{
    internal interface IhttpclientConnection
    {
        Task<T> GetResultAsync<T>(string url,string token);
        Task<T> GetDriveItemChildrenAsync<T>(string driveId, string directoryId, string token);
    }
}
