using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using OneDriveBackupUI.Model;

namespace OneDriveBackupUI.DAL
{
    internal static class databaseOperation
    {
        public static int Insert(string config, string userId)
        {
            using (var connection = DbConnection.CreateConnection())
            {
                connection.Open();
                string query = @"INSERT INTO USERINFO (config, processStartTime, WatchStatus, UserId) 
                         VALUES (@config, @startTime, @watchStatus, @userid);
                         SELECT SCOPE_IDENTITY();";  //  returns inserted Id

                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@config", config);
                    command.Parameters.AddWithValue("@startTime", DateTime.Now);
                    command.Parameters.AddWithValue("@watchStatus", 1);
                    command.Parameters.AddWithValue("@userid", userId);

                    // ExecuteScalar returns the identity value
                    int newId = Convert.ToInt32(command.ExecuteScalar());
                    return newId;
                }
            }
        }

        public static void InsertInSearchMaster(string config, string userId,int configId)
        {
            using (var connection = DbConnection.CreateConnection())
            {
                connection.Open();
                string query = "INSERT INTO SearchMaster (ConfigId,UserId,SearchText) VALUES (@configId,@userid,@config)";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@configId", configId);
                    command.Parameters.AddWithValue("@config", config);
                    command.Parameters.AddWithValue("@userid", userId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public static void updatestatusofconfig(int id, string userId)
        {
            using (SqlConnection connection = DbConnection.CreateConnection())
            {
                connection.Open();
                string query = "UPDATE UserInfo SET WatchStatus = 1 WHERE Id = @id AND UserId = @userId";
                SqlCommand cmd = new SqlCommand(query, connection);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public static DataTable importconfigdata(string userId)
        {
            SqlConnection con = DbConnection.CreateConnection();
            string query = "SELECT Id, WatchStatus, processStartTime, UserId FROM UserInfo WHERE UserId = @userId";

            SqlDataAdapter da = new SqlDataAdapter(query, con);
            da.SelectCommand.Parameters.AddWithValue("@userId", userId);

            DataTable dt = new DataTable();
            da.Fill(dt);

            dt.Columns.Add("ClientID", typeof(string));
            dt.Columns.Add("SelectedFolder", typeof(string));
            dt.Columns.Add("FoldersId", typeof(string));

            using (SqlConnection conn = DbConnection.CreateConnection())
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT Id, config FROM UserInfo WHERE UserId = @userId", conn);
                cmd.Parameters.AddWithValue("@userId", userId);

                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    int id = reader.GetInt32(0);
                    string json = reader.IsDBNull(1) ? "" : reader.GetString(1);

                    DataRow[] rows = dt.Select($"Id = {id}");
                    if (rows.Length == 0 || string.IsNullOrEmpty(json)) continue;

                    try
                    {
                        var config = JsonSerializer.Deserialize<Backupconfig>(json);
                        rows[0]["ClientID"] = config?.ClientId ?? "";
                        rows[0]["SelectedFolder"] = string.Join(", ", config?.Folders.Select(f => f.FolderName) ?? []);
                        rows[0]["FoldersId"] = string.Join(", ", config?.Folders.Select(f => f.FolderId) ?? []);
                    }
                    catch (Exception ex)
                    {
                        rows[0]["ClientID"] = $"Error: {ex.Message}";
                    }
                }
            }

            return dt;
        }
    }
}
