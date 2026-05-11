using System;
using System.Collections.Generic;
using System.Text;
using OneDriveBackup.Models;

namespace OneDriveBackupServer.Interface
{
    public interface IConfigLodder
    {
        BackupConfig? LoadAndValidateConfig(int configId);
    }
}
