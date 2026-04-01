using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;

namespace OneDriveBackupUI.DAL
{
    public static class DbConnection
    {
        public static SqlConnection CreateConnection()
        {
            string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";
            return new SqlConnection(connectionString);
        }
    }
}
