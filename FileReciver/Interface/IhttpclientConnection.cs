using System;
using System.Collections.Generic;
using System.Text;

namespace OneDriveBackup.Interface
{
    internal interface IhttpclientConnection
    {
        Task<string> GetTokenAsync();
        Task<T> GetResultAsync<T>(string url, string token);
    }
}
