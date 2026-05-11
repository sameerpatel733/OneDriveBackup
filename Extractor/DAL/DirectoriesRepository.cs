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
        private readonly string _connectionFactory;

        public DirectoriesRepository(string connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// Saves the specified directory information to the database and returns the newly created directory
        /// identifier.
        /// </summary>
        /// <returns>The identifier of the newly created directory as assigned by the database.</returns>
        public int SaveDirectories(DriveItem di, int parentDirectoryId, string userId,int dataSetId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@DataSetId", dataSetId);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outputId);
                con.Open();
                cmd.ExecuteNonQuery();
                return Convert.ToInt32(outputId.Value);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while saving directory: {DirectoryName} for UserId={UserId}", di.Name, userId);
                throw;
            }
        }


        /// <summary>
        /// Updates the scan status of a directory in the database using the specified directory identifier and scan
        /// status value.
        /// </summary>
        public void UpdateDirectoryStatus(int directoryId, int directoryScanStatus)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while updating directory status for DirectoryId={DirectoryId}", directoryId);
                throw;
            }
        }

        /// <summary>
        /// Retrieves a list of directory records that match the specified directory unique identifier.
        /// </summary>
        /// <returns>A list of tuples containing the directory ID, directory path, and user ID for each matching directory. The
        /// list is empty if no directories are found.</returns>
        public List<(int dirid, string dirpath, string userId)> GetDirectoryUniqueIdByPath(string dirId)
        {
            List<(int dirid, string dirpath, string userId)> result = new List<(int dirid, string dirpath, string userId)>();
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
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
                    result.Add((reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
                }
                return result;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while getting directory unique ID by path for DirectoryUniqueId={DirectoryUniqueId}", dirId);
                throw;
            }
        }

        /// <summary>
        /// Retrieves the configuration JSON and associated search identifier for the specified user and configuration
        /// ID.
        /// </summary>
        /// <returns>A tuple containing the search identifier and the configuration JSON. The search identifier is an integer,
        /// and the configuration JSON is a string.</returns>
        public (int SearchId, string ConfigJson) GetConfigWithSearchId(string userId, int configId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                using SqlCommand cmd = new SqlCommand("sp_SearchOperation", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetConfigWithSearchId", 1);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.Parameters.AddWithValue("@ConfigId", configId);
                con.Open();
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return (
                        reader.GetInt32(0),
                        reader.GetString(1)
                    );
                }
                // If we reach here, no rows were found
                Log.Warning("Config not found in SearchMaster for UserId={UserId} and ConfigId={ConfigId}", userId, configId);
                throw new Exception("Config not found");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while fetching config with SearchId for UserId={UserId}, ConfigId={ConfigId}", userId, configId);
                throw;
            }
        }

        /// <summary>
        /// Updates the scan status of a directory associated with the specified search operation in the database.
        /// </summary>
        public void UpdateDirectoryStatusForSearch(string SearchId, int directoryScanStatus)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                string directoryName = $"SearchId ={Convert.ToInt32(SearchId)}";
                using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while updating directory status for SearchId={SearchId}", SearchId);
                throw;
            }
        }
    }
}