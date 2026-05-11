using System;
using System.Collections.Generic;
using System.Data;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using OneDriveBackup.Models;
using Serilog;

namespace FileBackupServer.DAL
{
    internal class DirectoryOperationInDB : IDirectoryOperationInDB
    {
        private readonly string _connectionString;

        public DirectoryOperationInDB(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Updates the status of a configuration entry identified by its unique identifier.
        /// </summary>
        public void updatestatusofconfig(int id, int status)
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UpdateStatus", 1);
                cmd.Parameters.AddWithValue("@WatchStatus", status);
                cmd.Parameters.AddWithValue("@startTime", DateTime.Now);
                cmd.Parameters.AddWithValue("@Id", id);
                connection.Open();
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while updating config status for Id={Id}, Status={Status}", id, status);
                throw;
            }
        }

        /// <summary>
        /// Updates the process start time for the specified configuration record in the database.
        /// </summary>
        public void updateTimeofconfig(int id)
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UpdateProcessTime", 1);
                cmd.Parameters.AddWithValue("@Id", id);
                
                connection.Open();
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while updating time of config for Id={Id}", id);
                throw;
            }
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
                using SqlConnection con = new SqlConnection(_connectionString);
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
                cmd.Parameters.AddWithValue("@DataSetId",dataSetId);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outputId);
                con.Open();
                cmd.ExecuteNonQuery();
                Log.Information("Successfully saved directory: {DirectoryName} with NewDirectoryId={NewDirectoryId} for UserId={UserId}", di.Name, outputId.Value, userId);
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
        public void UpdateDirectoryStatus(string directoryId, int directoryScanStatus)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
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
        /// Retrieves the list of directory identifiers associated with the specified user.
        /// </summary>
        /// <returns>A list of strings containing the IDs of all directories belonging to the specified user. The list is empty
        /// if the user has no directories.</returns>
        public List<string> GetDirectoriesId(int dataSetId)
        {
            List<string> directoryIds = new List<string>();
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetAllDirectories", 1);
                cmd.Parameters.AddWithValue("@DataSetId", dataSetId);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while getting directory IDs for UserId={UserId}", dataSetId);
                throw;
            }
        }

       /// <summary>
       /// Retrieves a batch of file with the Copystatus 1 from the database.
       /// </summary>
       /// <returns>A list of strings containing the file names for the specified user. The list will be empty if no files are
       /// found.</returns>
        public List<string> GetBatchofFiles(int dataSetId)
        {
            List<string> GetBatchofFiles = new();
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@SendBatch", 1);
                cmd.Parameters.AddWithValue("@DataSetId", dataSetId);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while getting batch of files for UserId={UserId}", dataSetId);
                throw;
            }
        }

        /// <summary>
        /// Determines whether a directory with the specified unique identifier exists in the database.
        /// </summary>
        /// <returns>true if the directory exists; otherwise, false.</returns>
        public bool DirectoryExists(string directoryUniqueId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("sp_Filebackup", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ifDirectoryExists", 1);
                cmd.Parameters.AddWithValue("@DirectoryUniqueId", directoryUniqueId);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outputId);
                con.Open();

                int result = (int)cmd.ExecuteScalar();
                return result == 1;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while checking if directory exists for Path={FullPath}", directoryUniqueId);
                throw;
            }
        }

        /// <summary>
        /// Resets the watch status of the specified directory in the database.
        /// </summary>
        public void ResetStatusOfDirectory(string sourcePath)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while resetting status of directory for SourcePath={SourcePath}", sourcePath);
                throw;
            }
        }

        /// <summary>
        /// Retrieves the configuration string associated with the specified configuration identifier.
        /// </summary>
        /// <returns>The configuration string if found; otherwise, null.</returns>
        public string GetConfigById(int configId)
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@GetConfigById", 1);
                cmd.Parameters.AddWithValue("@Id", configId);

                connection.Open();
                using SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    if (!reader.IsDBNull(0))
                    {
                        return reader.GetString(0);
                    }
                    else
                    {
                        Log.Warning("Row found for Id={id}, but the 'config' column is NULL in the database.", configId);
                        return null;
                    }
                }
                Log.Warning("No record found in UserInfo table for Id={id}.", configId);
                return null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while fetching config for Id={id}", configId);
                return null;
            }
        }

        /// <summary>
        /// Retrieves the user identifier associated with the specified configuration ID.
        /// </summary>
        /// <returns>A string containing the user ID if found; otherwise, null.</returns>
        public string GetUserIdById(int configId)
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", connection);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetUserIdById", 1);
                cmd.Parameters.AddWithValue("@Id", configId);
                connection.Open();
                using SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    return reader.GetString(0);
                }
                return null;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while getting User ID for config Id={Id}", configId);
                return null;
            }
        }

        /// <summary>
        /// method to reset the stuck directories in the database and return the number of rows affected
        /// </summary>
        /// <returns>The number of rows affected by the reset operation.</returns>
        public int ResetStuckDirectories()
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("sp_FileBackup", connection);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ResetStuckDirectories", 1);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outputId);
                connection.Open();
                return cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while resetting stuck directories.");
                throw;
            }
        }

        /// <summary>
        /// method to reset the stuck files in the database and return the number of rows affected
        /// </summary>
        /// <returns>The number of rows affected by the reset operation.</returns>
        public int ResetStuckFiles()
        {
            try
            {
                using SqlConnection connection = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("sp_FilesOperation", connection);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ResetStuckFiles", 1);
                SqlParameter outputId = new SqlParameter("@NewFileId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output
                };
                cmd.Parameters.Add(outputId);
                connection.Open();
                return cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Database error occurred while resetting stuck files.");
                throw;
            }
        }
    }
}