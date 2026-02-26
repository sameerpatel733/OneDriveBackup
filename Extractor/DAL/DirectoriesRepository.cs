using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using Serilog;

namespace Extractor.DAL
{
    internal class DirectoriesRepository : IDirectoriesRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public DirectoriesRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // for save  directories to db 
        public int SaveDirectories(DirectoryInfo di, int parentDirectoryId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.Parameters.AddWithValue("Insert", 1);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("DirectoryName", di.Name);
            cmd.Parameters.AddWithValue("DirectoryFullPath", di.FullName);
            cmd.Parameters.AddWithValue("DirectoryCreatedDate", di.CreationTime);
            cmd.Parameters.AddWithValue("DirectoryModifiedDate", di.LastWriteTime);
            cmd.Parameters.AddWithValue("DirectoryLastAccessDate", di.LastAccessTime);
            cmd.Parameters.AddWithValue("ParentDirectoryId", parentDirectoryId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            cmd.ExecuteNonQuery();
            return Convert.ToInt32(outputId.Value);
        }

        // update directory scan status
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

        // used for send directory id to queue by directory path
        public string GetDirectoryIdByPath(int dirId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(
                @"SELECT DirectoryFullPath FROM Directories WHERE DirectoryId = @DirId", con);

            cmd.Parameters.AddWithValue("@DirId", dirId);

            con.Open();

            object result = cmd.ExecuteScalar();

            if (result == null || result == DBNull.Value)
            {
                throw new InvalidOperationException(
                    $"Directory not found in DB: {dirId}");
            }

            return result.ToString();
        }
    }
}
