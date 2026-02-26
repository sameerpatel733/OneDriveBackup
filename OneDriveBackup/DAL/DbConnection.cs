using System;
using System.Collections.Generic;
using System.Text;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using RabbitMQ.Client;

namespace FileBackupServer.DAL
{
    internal class DbConnection
    {
        internal class SqlDbConnectionFactory : IDbConnectionFactory
        {
            private readonly string _connectionString;

            public SqlDbConnectionFactory(string connectionString)
            {
                _connectionString = connectionString;
            }

            public SqlConnection CreateConnection()
            {
                return new SqlConnection(_connectionString);
            }
        }
    }
}
