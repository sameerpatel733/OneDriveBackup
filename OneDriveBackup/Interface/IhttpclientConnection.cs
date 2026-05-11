using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Interface
{
    public interface IhttpclientConnection
    {
        Task<T> GetResultAsync<T>(string url, string token);
        Task<T> GetUserDriveItemAsync<T>(string userId, string directoryId, string token);
    }
}
