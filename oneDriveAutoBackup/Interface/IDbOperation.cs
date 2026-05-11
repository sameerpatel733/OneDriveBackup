using System;
using System.Collections.Generic;
using System.Text;

namespace oneDriveAutoBackupService.Interface
{
    public interface IDbOperation
    {
        List<(int id, string json, string userId)> getConfig(string? userId = null);
        List<(int id, string json, DateTime processTime)> getStuckConfig();
        void ResetStuckConfig(int id);
    }
}
