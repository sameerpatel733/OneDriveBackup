using System.Data;
using Azure.Core;
using Microsoft.Data.SqlClient;

namespace OneDriveBackup.BLL
{
    public class AccountRepository
    {
        private readonly string _connectionString;

        public AccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Save new account after first login
        public async Task SaveAccountAsync(string userId, string username, string accessToken, string refreshToken, DateTime tokenExpiry)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                string query = @"
                    IF EXISTS (SELECT 1 FROM Accounts WHERE UserId = @userId)
                        UPDATE Accounts
                        SET AccessToken  = @accessToken,
                            RefreshToken = @refreshToken,
                            TokenExpiry  = @tokenExpiry
                        WHERE UserId = @userId
                    ELSE
                        INSERT INTO Accounts (UserId, Username,AccessToken, RefreshToken, TokenExpiry)
                        VALUES (@userId, @username, @accessToken, @refreshToken, @tokenExpiry)";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@username", username);
                cmd.Parameters.AddWithValue("@accessToken", accessToken);
                cmd.Parameters.AddWithValue("@refreshToken", refreshToken);
                cmd.Parameters.AddWithValue("@tokenExpiry", tokenExpiry);

                await cmd.ExecuteNonQueryAsync();
            }
        }

        // Update token only (after refresh)
        public async Task UpdateTokenAsync(string userId, string accessToken,
                                            string refreshToken, DateTime tokenExpiry)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                string query = @"
                    UPDATE Accounts 
                    SET AccessToken  = @accessToken,
                        RefreshToken = @refreshToken,
                        TokenExpiry  = @tokenExpiry
                    WHERE UserId = @userId";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@userId",userId);
                cmd.Parameters.AddWithValue("@accessToken", accessToken);
                cmd.Parameters.AddWithValue("@refreshToken", refreshToken);
                cmd.Parameters.AddWithValue("@tokenExpiry", tokenExpiry);

                await cmd.ExecuteNonQueryAsync();
            }
        }

        // Get token for a user
        public async Task<(string AccessToken, string RefreshToken, DateTime TokenExpiry)> GetTokensAsync(string userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                string query = "SELECT AccessToken, RefreshToken, TokenExpiry FROM Accounts WHERE UserId = @userId";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@userId",userId);

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        return (
                            reader.GetString(0),   // AccessToken
                            reader.GetString(1),   // RefreshToken
                            reader.GetDateTime(2)  // TokenExpiry
                        );
                    }
                }
            }

            throw new Exception($"No account found for userId: {userId}");
        }

        // Get all accounts
        public async Task<List<(string UserId, string Username)>> GetAllAccountsAsync()
        {
            var list = new List<(string, string)>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                string query = "SELECT UserId, Username FROM Accounts";

                SqlCommand cmd = new SqlCommand(query, conn);

                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        list.Add((
                            reader.GetString(0),  // UserId
                            reader.GetString(1) // Username
                        ));
                    }
                }
            }

            return list;
        }

        // Delete account
        public async Task DeleteAccountAsync(string userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();

                string query = "DELETE FROM Accounts WHERE UserId = @userId";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@userId", userId);

                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}