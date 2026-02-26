using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;

namespace FileBackupServer.Interface
{
    internal interface IDbConnectionFactory
    {
        SqlConnection CreateConnection();
    }
}
