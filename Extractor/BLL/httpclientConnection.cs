using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using OneDriveBackup.Interface;
using Serilog;

namespace OneDriveBackup.BLL
{
    internal class httpclientConnection : IhttpclientConnection
    {
        static readonly string clientId = "7b21c954-019a-4dc6-9c8f-503680686e6b";
        private static readonly HttpClient _httpClient = new HttpClient();
        private static readonly string CacheFileName = "token_cache.bin";
        private static readonly string CacheDir = AppDomain.CurrentDomain.BaseDirectory;

        // get token with MSAL and cache it using MsalCacheHelper
        public async Task<string> GetTokenAsync()
        {
            // connection 
            var app = PublicClientApplicationBuilder
                .Create(clientId)
                .WithAuthority("https://login.microsoftonline.com/consumers") // personal accounts
                .WithRedirectUri("http://localhost")
                .Build();

            // store token in a file-based cache to avoid prompting user every time
            var storageProperties = new StorageCreationPropertiesBuilder(CacheFileName, CacheDir)
                .Build();
            var cacheHelper = await MsalCacheHelper.CreateAsync(storageProperties);
            cacheHelper.RegisterCache(app.UserTokenCache);

            var scopes = new[] { "Files.Read", "User.Read" };

            var accounts = await app.GetAccountsAsync();
            try
            {
                var result = await app
                    .AcquireTokenSilent(scopes, accounts.FirstOrDefault())
                    .ExecuteAsync();

                return result.AccessToken;
            }
            catch (MsalUiRequiredException)
            {
                // No cached token found — show login popup (only happens first time)
                var result = await app
                    .AcquireTokenInteractive(scopes)
                    .ExecuteAsync();

                return result.AccessToken;
            }
        }

        public async Task<T> GetResultAsync<T>(string url, string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                Log.Error($"Failed to get data from {url}");
                return default;
            }
            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
    } 
}
