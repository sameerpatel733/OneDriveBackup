using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using OneDriveBackup.Models;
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
        public int SaveDirectories(DriveItem di, int parentDirectoryId,string userId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.Parameters.AddWithValue("@Insert", 1);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@DirectoryName", di.Name);
            cmd.Parameters.AddWithValue("@DirectoryFullPath", di.Path);
            cmd.Parameters.AddWithValue("@DirectoryCreatedDate", di.CreatedDateTime);
            cmd.Parameters.AddWithValue("@DirectoryModifiedDate", di.LastModifiedDateTime);
            cmd.Parameters.AddWithValue("@DirectoryLastAccessDate", di.LastModifiedDateTime);
            cmd.Parameters.AddWithValue("@ParentDirectoryId", parentDirectoryId);
            cmd.Parameters.AddWithValue("@DirectoryUniqueId", di.Id);
            cmd.Parameters.AddWithValue("@UserId",userId);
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

        public List<(int dirid,string dirpath,string userId)> GetDirectoryUniqueIdByPath(string dirId)
        {
            List<(int dirid, string dirpath,string userId)> result = new List<(int dirid, string dirpath, string userId)>();
            using SqlConnection con = _connectionFactory.CreateConnection();
            SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@GetDirectoryUniqueIdByPath", 1);
            cmd.Parameters.AddWithValue("@DirectoryUniqueId", dirId);
            SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
            cmd.Parameters.Add(outputId);
            con.Open();
            using SqlDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add((reader.GetInt32(0), reader.GetString(1),reader.GetString(2)));
            }
            return result;
        }

        public (int SearchId, string ConfigJson) GetConfigWithSearchId(string userId, int configId)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            using SqlCommand cmd = new SqlCommand(@"
                SELECT SearchId, SearchText 
                FROM SearchMaster 
                WHERE UserId = @UserId AND ConfigId = @ConfigId", con);

            cmd.Parameters.AddWithValue("@UserId", userId);
            cmd.Parameters.AddWithValue("@ConfigId", configId);

            con.Open();

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                throw new Exception("Config not found");

            return (
                reader.GetInt32(0),
                reader.GetString(1)
            );
        }

        public void UpdateDirectoryStatusForSearch(string SearchId, int directoryScanStatus)
        {
            using SqlConnection con = _connectionFactory.CreateConnection();
            string directoryName = $"SearchId ={Convert.ToInt32(SearchId)}";
            SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@UpdateDirectoryStatusForSearch", 1);
            cmd.Parameters.AddWithValue("@DirectoryScanStatus", directoryScanStatus);
            cmd.Parameters.AddWithValue("@DirectoryName", directoryName);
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