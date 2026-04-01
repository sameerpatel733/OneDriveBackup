using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using OneDriveBackup.Models;
using Serilog;

namespace FileBackupServer.DAL
{
    internal class DirectoryOperationInDB :IDirectoryOperationInDB
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public DirectoryOperationInDB(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // DirectoryOperationInDB.cs
        public void updatestatusofconfig(int id, int status)
        {
            using SqlConnection connection = _connectionFactory.CreateConnection();
            SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@UpdateStatus", 1);
            cmd.Parameters.AddWithValue("@WatchStatus", status);
            cmd.Parameters.AddWithValue("@Id", id);
            connection.Open();
            cmd.ExecuteNonQuery();
        }
        public void updateTimeofconfig(int id)
        {
            using SqlConnection connection = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@UpdateProcessTime", 1);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@startTime", DateTime.Now);
            connection.Open();
            cmd.ExecuteNonQuery();
        }
        
        public int SaveDirectories(DriveItem di,int parentDirectoryId,string userId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.Parameters.AddWithValue("Insert", 1);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("DirectoryName", di.Name);
            cmd.Parameters.AddWithValue("DirectoryFullPath", di.Path);
            cmd.Parameters.AddWithValue("DirectoryCreatedDate", di.CreatedDateTime);
            cmd.Parameters.AddWithValue("DirectoryModifiedDate", di.LastModifiedDateTime);
            cmd.Parameters.AddWithValue("DirectoryLastAccessDate", di.LastModifiedDateTime);
            cmd.Parameters.AddWithValue("ParentDirectoryId", parentDirectoryId);
            cmd.Parameters.AddWithValue("DirectoryUniqueId", di.Id);
            cmd.Parameters.AddWithValue("UserId", userId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outputId.Value);
        }

        public void UpdateDirectoryStatus(string directoryId, int directoryScanStatus)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@UpdateDirectoryStatus", 1);
            cmd.Parameters.AddWithValue("@DirectoryScanStatus", directoryScanStatus);
            cmd.Parameters.AddWithValue("@DirectoryId", directoryId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
        }
        public List<string> GetDirectoriesId(string UserId)
        {
            List<string> directoryIds = new List<string>();
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@GetAllDirectories", 1);
            cmd.Parameters.AddWithValue("@UserId", UserId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                directoryIds.Add(reader.GetString(0));
            }
            return directoryIds;
        }

        public List<string> GetBatchofFiles(string userId) 
        {
            List<string> GetBatchofFiles = new();
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@SendBatch", 1);
            cmd.Parameters.AddWithValue("@UserId", userId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                GetBatchofFiles.Add(reader.GetString(0));
            }
            return GetBatchofFiles;
        }

        public bool DirectoryExists(string fullPath)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@ifDirectoryExists", 1);
            cmd.Parameters.AddWithValue("@DirectoryUniqueId", fullPath);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();

            int result = (int)cmd.ExecuteScalar();

            return result == 1;
        }
        public void ResetStatusOfDirectory(string sourcePath)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@ResetWatchStatus", 1);
            cmd.Parameters.AddWithValue("@SourcePath", sourcePath);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        public int ResetStuckDirectories()
        {
            using SqlConnection connection = _connectionFactory.CreateConnection();
            connection.Open();
            string query = "UPDATE Directories SET WatchStatus = 1 WHERE  WatchStatus= 2" ;
            SqlCommand cmd1 = new SqlCommand(query, connection);
            int rows1 = cmd1.ExecuteNonQuery();
            string query1 = "UPDATE Directories SET DirectoryScanStatus = 1 WHERE  DirectoryScanStatus= 2";
            SqlCommand cmd2 = new SqlCommand(query1, connection);
            int rows2 = cmd2.ExecuteNonQuery();

            return rows1 + rows2;
        }

        public int ResetStuckFiles()
        {
            using SqlConnection connection = _connectionFactory.CreateConnection();
            connection.Open();
            string query = "UPDATE Files SET CopyStatus = 1 WHERE CopyStatus = 2";
            SqlCommand cmd = new SqlCommand(query, connection);
            return cmd.ExecuteNonQuery();  
        }
    }
}