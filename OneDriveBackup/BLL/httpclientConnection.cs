using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using OneDriveBackup.Interface;
using Serilog;

namespace OneDriveBackup.BLL
{
    internal class httpclientConnection : IhttpclientConnection
    {
        private static readonly HttpClient _httpClient = new();

        /// <summary>
        /// specific wrapper method
        /// </summary>
        /// <exception cref="ArgumentNullException"></exception>
        public async Task<T> GetUserDriveItemAsync<T>(string userId, string directoryId, string token)
        {
            if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentNullException(nameof(userId));
            if (string.IsNullOrWhiteSpace(directoryId)) throw new ArgumentNullException(nameof(directoryId));

            // Build the URL here, abstracting it away from the caller
            string url = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/items/{directoryId}";

            // Call the internal base method
            return await GetResultAsync<T>(url, token);
        }

        /// <summary>
        /// base method (with the error reporting we discussed)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public async Task<T> GetResultAsync<T>(string url, string token)
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync();

                Log.Error("Graph API failed. Url: {url} Status: {status} Response: {response}",
                    url,
                    response.StatusCode,
                    error);

                throw new Exception($"Graph API call failed for URL: '{url}'. Status: {response.StatusCode}");
            }

            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
    }
}