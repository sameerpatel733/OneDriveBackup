using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Interface
{
    internal interface IhttpclientConnection
    {
        Task<T> GetResultAsync<T>(string url,string token);
        Task<T> GetDriveItemsAsync<T>(string driveId, string directoryId, string searchText, string token);
    }
}
