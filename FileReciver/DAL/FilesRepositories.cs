using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FileBackupClient.Interface;
using FileBackupClient.Models;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using OneDriveBackup.Models;
using RabbitMQ.Client;

namespace FileBackupClient.DAL
{
    internal class FilesRepositories : IFilesRepositories
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public FilesRepositories(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // save file to db
        public int saveFiles(OneDriveFileInfo fi, int DirectoryId, string userId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FilesOperation", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@Insert", 1);
            cmd.Parameters.AddWithValue("@FileOriginalLoction", fi.Path);
            cmd.Parameters.AddWithValue("@FileOriginalName", Path.GetFileNameWithoutExtension(fi.Name));
            cmd.Parameters.AddWithValue("@FileOriginalExtension", fi.Extension);
            cmd.Parameters.AddWithValue("@FileCreatedDate", fi.CreationTime);
            cmd.Parameters.AddWithValue("@FileModifiededDate", fi.LastWriteTime);
            cmd.Parameters.AddWithValue("@FileLastAccessDate", fi.LastAccessTime);
            cmd.Parameters.AddWithValue("@FileSize", fi.Length);
            cmd.Parameters.AddWithValue("@DirectoryId", DirectoryId);
            cmd.Parameters.AddWithValue("@FilesUniqueId", fi.Id);
            cmd.Parameters.AddWithValue("@userId", userId);
            SqlParameter outputId = new SqlParameter("@NewFileId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output,
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outputId.Value);
        }

        // get directory pth by directory id
        public List<(int, string, string)> GetDirectoriesFullPath(string directoryId)
        {
            List<(int, string, string)> result = new List<(int, string, string)>();
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@GetDirPath", 1);
            cmd.Parameters.AddWithValue("@DirectoryUniqueId", directoryId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output,
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                result.Add((reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
            }
            return result;
        }

        //update native location in db 
        public void saveNativeLocation(int fileId, string NativeLoaction)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FilesOperation", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("StoreNativeLocation", 1);
            cmd.Parameters.AddWithValue("@FileId", fileId);
            cmd.Parameters.AddWithValue("@NativeLocation", NativeLoaction);
            SqlParameter outputId = new SqlParameter("@NewFIleId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output,
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        // update file status
        public void UpdateFileStatus(int fileId, int CopyStatus)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FilesOperation", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("Update", 1);
            cmd.Parameters.AddWithValue("@CopyStatus", CopyStatus);
            cmd.Parameters.AddWithValue("@FileId", fileId);
            SqlParameter outputId = new SqlParameter("@NewFileId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output,
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        //Update directory watch status 
        public void UpdateDirectoriesStatus(int directoryId, int status)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("Update", 1);
            cmd.Parameters.AddWithValue("@WatchStatus", status);
            cmd.Parameters.AddWithValue("@DirectoryId", directoryId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
        }

        // used for check file is in db or not (check for file modified or not)
        public FileDto GetFile(int directoryId, string fileName)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FilesOperation", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@GetFile", 1);
            cmd.Parameters.AddWithValue("@DirectoryId", directoryId);
            cmd.Parameters.AddWithValue("@FileOriginalName", Path.GetFileNameWithoutExtension(fileName));
            SqlParameter outputId = new SqlParameter("@NewFileId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output,
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new FileDto
                {
                    FileId = reader.GetInt32(0),
                    FileName = reader.GetString(1),
                    FileModifiededDate = reader.GetDateTime(2),
                    FileSize = reader.GetInt64(3)
                };
            }
            return null;
        }

        public string GetConfig(string userId, int configId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(@"
                SELECT SearchText 
                FROM SearchMaster 
                WHERE UserId = @UserId AND ConfigId = @ConfigId", con);

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@ConfigId", configId);
            con.Open();
            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
            {
                throw new Exception("Config not found");
            }
            return reader.GetString(0);
        }

        public string GetDirectoryUniqueId(int directoryId, string userId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(@"
                 SELECT DirectoryUniqueId 
                 FROM Directories 
                 WHERE DirectoryId = @DirId AND UserId = @UserId", con);

            cmd.Parameters.AddWithValue("@DirId", directoryId);
            cmd.Parameters.AddWithValue("@UserId", userId);
            con.Open();
            object result = cmd.ExecuteScalar();

            if (result == null || result == DBNull.Value)
                throw new Exception("Directory not found");
            return result.ToString();
        }

        public string GetDirectoryName(int directoryId, string userId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(@"
                    SELECT DirectoryName 
                    FROM Directories 
                    WHERE DirectoryId = @DirId AND UserId = @UserId", con);

            cmd.Parameters.AddWithValue("@DirId", directoryId);
            cmd.Parameters.AddWithValue("@UserId", userId);
            con.Open();

            object result = cmd.ExecuteScalar();
            return result?.ToString() ?? string.Empty;
        }
    }
}