using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;
using Serilog;

namespace oneDriveAutoBackup
{
    public static class DbConnection
    {
        public static SqlConnection CreateConnection()
        {
            string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";
            return new SqlConnection(connectionString);
        }

        public static List<(int id, string json, string userId)> getConfig(string userId = null)
        {
            var result = new List<(int id, string json, string userId)>();

            using (var connection = DbConnection.CreateConnection())
            {
                connection.Open();

                string query = userId != null
                    ? "SELECT Id, config, UserId FROM UserInfo WHERE UserId = @userId AND WatchStatus = 1"
                    : "SELECT Id, config, UserId FROM UserInfo WHERE WatchStatus = 1";

                using (var command = new SqlCommand(query, connection))
                {
                    if (userId != null)
                        command.Parameters.AddWithValue("@userId", userId);
                    using SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                        result.Add((
                            reader.GetInt32(reader.GetOrdinal("Id")),        
                            reader.GetString(reader.GetOrdinal("config")),   
                            reader.GetString(reader.GetOrdinal("UserId"))    
                        ));
                }
            }
            return result;
        }

        public static List<(int id, string json,DateTime processTime)> getStuckConfig()
        {
            List<(int id, string json, DateTime processTime)> result = new List<(int id, string json, DateTime processTime)>();
            using (var connection = DbConnection.CreateConnection())
            {
                connection.Open();
                string query = "SELECT * FROM UserInfo WHERE WatchStatus = 2";
                using (var command = new SqlCommand(query, connection))
                {
                    using SqlDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        result.Add((reader.GetInt32(0), reader.GetString(2),reader.GetDateTime(3)));
                    }
                }
            }
            return result;
        }

        public static void ResetStuckConfig(int id)
        {
            using var connection = DbConnection.CreateConnection();
            connection.Open();
            string query = "UPDATE UserInfo SET WatchStatus = 1, processStartTime = NULL WHERE Id = @id";
            using var cmd = new SqlCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Log.Information("Reset stuck config | Id={id}", id);
        }
    }
}