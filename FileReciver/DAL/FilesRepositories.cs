using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using FileBackupClient.Interface;
using FileBackupClient.Models;
using Microsoft.Data.SqlClient;
using OneDriveBackup.Models;
using Serilog;
using static System.Net.WebRequestMethods;
// using RabbitMQ.Client; // Assuming this is used elsewhere

namespace FileBackupClient.DAL
{
    internal class FilesRepositories : IFilesRepositories
    {
        private readonly string _connectionFactory;

        public FilesRepositories(string connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>
        /// Saves file metadata to the database and returns the newly created file identifier.
        /// </summary>
        /// <returns>The identifier of the newly saved file as assigned by the database.</returns>
        public int saveFiles(OneDriveFileInfo fi, int DirectoryId, string userId,int dataSetId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
                cmd.Parameters.AddWithValue("@DataSetId", dataSetId);
                SqlParameter outputId = new SqlParameter("@NewFileId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output,
                };
                cmd.Parameters.Add(outputId);

                con.Open();
                cmd.ExecuteNonQuery();
                return Convert.ToInt32(outputId.Value);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in saveFiles");
                throw;
            }
        }

        /// <summary>
        /// Retrieves the full path details for the directory specified by the unique directory identifier.
        /// </summary>
        /// <returns>A list of tuples containing the directory ID, directory name, and full path. The list contains a single
        /// entry if the directory is found; otherwise, it is empty.</returns>
        public List<(int, string, string)> GetDirectoriesFullPath(string directoryId)
        {
            try
            {
                List<(int, string, string)> result = new List<(int, string, string)>();
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
            catch (Exception ex)
            {
                Log.Error(ex, "Error in get directories details with directory Unique id");
                throw;
            }
        }

        ///<summary> 
        ///Updates the database with the native location of a file after it has been copied to the backup storage. This method is typically called after the file has been successfully copied to its new location, allowing the system to keep track of where the file is stored in the backup environment.
        /// </summary>
        public void saveNativeLocation(int fileId, string NativeLoaction)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
            catch (Exception ex)
            {
                Log.Error(ex, $"Error in save native loaction for file id {fileId}");
                throw;
            }
        }

        /// <summary>
        /// Updates the copy status of the specified file in the database.
        /// </summary>
        public void UpdateFileStatus(int fileId, int CopyStatus)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
            catch (Exception ex)
            {
                Log.Error(ex, $"Error in update file status {CopyStatus} for file id {fileId}");
                throw;
            }
        }

        /// <summary>
        /// Updates the watch status of the specified directories in the database.
        /// </summary>
        public int UpdateDirectoriesStatus(int directoryId, int status)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
                return cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error in update Directory watch status {status} for directoryId id {directoryId}");
                throw;
            }
        }

        /// <summary>
        /// Retrieves file metadata for a specified file within a given directory.
        /// </summary>
        /// <returns>A FileDto object containing metadata for the specified file if found; otherwise, null.</returns>
        public FileDto GetFile(int directoryId, string fileName)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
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
            catch (Exception ex)
            {
                Log.Error(ex, $"Error in find file from  DB for {fileName}");
                throw;
            }
        }

        /// <summary>
        /// Retrieves the configuration text associated with the specified user and configuration identifier.
        /// </summary>
        /// <returns>A string containing the configuration text for the specified user and configuration. Throws an exception if
        /// the configuration is not found.</returns>
        public string GetConfig(string userId, int configId)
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
                if (!reader.Read())
                {
                    throw new Exception("Config not found");
                }

                return reader["SearchText"].ToString();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Error in get config for config id {configId} and user Id {userId}");
                throw;
            }
        }

        /// <summary>
        /// Retrieves the unique identifier for a directory associated with the specified user.
        /// </summary>
        /// <returns>A string containing the unique identifier for the specified directory. Throws an exception if the directory
        /// is not found.</returns>
        public string GetDirectoryUniqueId(int directoryId, string userId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
                cmd.CommandType = System.Data.CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetDirectoryUniqueId", 1);
                cmd.Parameters.AddWithValue("@DirectoryId", directoryId);
                cmd.Parameters.AddWithValue("@UserId", userId);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output,
                };
                cmd.Parameters.Add(outputId);
                con.Open();
                object result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                {
                    throw new Exception("Directory not found");
                }

                return result.ToString();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Fail to find directory Unique Id  for directory id {directoryId} and user Id {userId}");
                throw;
            }
        }

        /// <summary>
        /// Retrieves the name of the directory associated with the specified directory ID and user ID.
        /// </summary>
        /// <returns>The name of the directory if found; otherwise, an empty string.</returns>
        public string GetDirectoryName(int directoryId, string userId)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                using SqlCommand cmd = new SqlCommand("sp_FileBackup", con);
                cmd.CommandType = System.Data.CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetDirectoryName", 1);
                cmd.Parameters.AddWithValue("@DirectoryId", directoryId);
                cmd.Parameters.AddWithValue("@UserId", userId);
                SqlParameter outputId = new SqlParameter("@NewDirectoryId", SqlDbType.Int)
                {
                    Direction = ParameterDirection.Output,
                };
                cmd.Parameters.Add(outputId);
                con.Open();
                object result = cmd.ExecuteScalar();
                return result?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Fail to find directory name directory id {directoryId} and user Id {userId}");
                throw;
            }
        }


        /// <summary>
        /// Updates the watch status of directories associated with the specified search configuration.
        /// </summary>
        public void updateDirectoryStatusForSearchTerm(int configId, int status)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionFactory);
                string query = "UPDATE Directories SET WatchStatus = @status WHERE DirectoryName LIKE CONCAT('SearchId =',(SELECT SearchMaster.SearchId FROM SearchMaster WHERE ConfigId = @configId),'%')";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@configId", configId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"Fail to update directory status for search term with config id {configId} and status {status}");
                throw;
            }
        }
    }
}