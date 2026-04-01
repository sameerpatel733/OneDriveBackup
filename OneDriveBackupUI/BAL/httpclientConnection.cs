using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Identity.Client;
using Microsoft.VisualBasic.ApplicationServices;



namespace OneDriveBackup.BLL
{
    public class HttpClientConnection
    {
        private readonly string _clientId;
        private readonly string[] _scopes = { "Files.Read", "User.Read" };
        private readonly AccountRepository _accountRepository;

        public HttpClientConnection(string clientId,string connectionString)
        {
            _clientId = clientId;
            _accountRepository = new AccountRepository(connectionString);
        }

        public async Task<(string UserId,string userName)> AddNewUserAsync() 
        {
            var app = PublicClientApplicationBuilder
                .Create(_clientId)
                .WithAuthority("https://login.microsoftonline.com/consumers")
                .WithRedirectUri("http://localhost")
                .Build();

            // open login pop up 
            var result = await app
                .AcquireTokenInteractive(_scopes)
                .WithPrompt(Prompt.SelectAccount)
                .ExecuteAsync();

            string userId = result.Account.HomeAccountId.Identifier;
            string userName = result.Account.Username;
            string accessToken = result.AccessToken;
            string refreshToken = result.Account.HomeAccountId.ObjectId; // MSAL hides raw refresh token
            DateTime expiry = result.ExpiresOn.UtcDateTime;

            await _accountRepository.SaveAccountAsync(userId, userName, accessToken, refreshToken,expiry);
            return (userId, userName);
        }
        public async Task<string> GetTokenAsync(string userId)
        {
            var (accessToken, refreshToken, tokenExpiry) = await _accountRepository.GetTokensAsync(userId);


            if (DateTime.UtcNow < tokenExpiry.AddMinutes(-5))
                return accessToken;

            // connection 
            var app = PublicClientApplicationBuilder
                .Create(_clientId)
                .WithAuthority("https://login.microsoftonline.com/consumers") // personal accounts
                .WithRedirectUri("http://localhost")
                .Build();
          
            var accounts = await app.GetAccountsAsync();
            var account = accounts.FirstOrDefault(a => a.HomeAccountId.Identifier == userId);

            try
            {
                var result = await app
                    .AcquireTokenSilent(_scopes, account)
                    .ExecuteAsync();

                await _accountRepository.UpdateTokenAsync(
                    userId,
                    result.AccessToken,
                    result.Account.HomeAccountId.ObjectId,
                    result.ExpiresOn.UtcDateTime);

                return result.AccessToken;
            }
            catch (MsalUiRequiredException) 
            {
                var result = await app
                    .AcquireTokenInteractive(_scopes)
                    .WithAccount(account)
                    .ExecuteAsync();

                await _accountRepository.UpdateTokenAsync(
                   userId,
                   result.AccessToken,
                   result.Account.HomeAccountId.ObjectId,
                   result.ExpiresOn.UtcDateTime);

                return result.AccessToken;

            }
        }

        public async Task<T> GetResultAsync<T>(string url, string token)
        {
            using (HttpClient http = new HttpClient())
            {
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);

                var response = await http.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Failed to get data from {url}. StatusCode: {response.StatusCode}. Response: {error}");
                    throw new HttpRequestException($"Graph API request failed: {response.StatusCode}");
                }

                string json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<T>(json);
            }
        }
    } 
}
