using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using oneDriveAutoBackupService.Interface;
using Serilog;

namespace oneDriveAutoBackupService.DAL
{
    public class DBOperation : IDbOperation
    {
        private readonly string _connectionString;

        public DBOperation(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string not found.");
        }

        /// <summary>
        /// get config details from DB
        /// </summary>
        public List<(int id, string json, string userId)> getConfig(string? userId = null)
        {
            var result = new List<(int id, string json, string userId)>();
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetPendingConfigs", 1);
                if (userId != null) cmd.Parameters.AddWithValue("@UserId", userId);
                con.Open();
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add((reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in getConfig SP");
            }
            return result;
        }

        /// <summary>
        /// get details of stuck config which are in processing for more than 2 hours, so that we can reset the status and reprocess them
        /// </summary>
        public List<(int id, string json, DateTime processTime)> getStuckConfig()
        {
            var result = new List<(int id, string json, DateTime processTime)>();
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@GetStuckConfigs", 1);
                con.Open();
                using SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    result.Add((reader.GetInt32(0), reader.GetString(1), reader.GetDateTime(2)));
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in getStuckConfig SP");
            }
            return result;
        }

        /// <summary>
        /// reset the status of stuck config to pending so that it can be reprocessed
        /// </summary>
        public void ResetStuckConfig(int id)
        {
            try
            {
                using SqlConnection con = new SqlConnection(_connectionString);
                using SqlCommand cmd = new SqlCommand("UserInfoOperation", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UpdateStatus", 1);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@WatchStatus", 1);
                con.Open();
                cmd.ExecuteNonQuery();
                Log.Information("Reset stuck config via SP | Id={id}", id);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in ResetStuckConfig SP");
            }
        }
    }
}