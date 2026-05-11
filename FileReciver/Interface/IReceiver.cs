using System;
using System.Collections.Generic;
using System.Text;

namespace FileBackupClient.Interface
{
    interface IReceiver
    {
        Task StartConsumingAsync();
    }
}
