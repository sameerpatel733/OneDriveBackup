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
        public int SaveDirectories(DriveItem di,int parentDirectoryId)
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
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outputId.Value);
        }

        public void UpdateDirectoryStatus(int directoryId, int directoryScanStatus)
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
        public List<(int directoryId,string path)> GetDirectoriesId()
        {
            var result = new List<(int directoryId, string path)>();
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@GetAllDirectories", 1);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                string path = reader.GetString(1);
                result.Add((id,path));
            }
            return result;
        }

        public List<int> GetBatchofFiles() 
        {
            List<int> GetBatchofFiles = new();
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@SendBatch", 1);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                GetBatchofFiles.Add(reader.GetInt32(0));
            }
            return GetBatchofFiles;
        }

        public bool DirectoryExists(string fullPath)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(
                @"SELECT 1  FROM Directories WHERE DirectoryFullPath = @Path", con);

            cmd.Parameters.AddWithValue("@Path", fullPath);

            con.Open();
            return cmd.ExecuteScalar() != null;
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
    }
}
