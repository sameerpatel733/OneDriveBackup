using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using OneDriveBackup.Interface;
using Serilog;

namespace OneDriveBackup.BLL
{
    internal class httpclientConnection : IhttpclientConnection
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        /// <summary>
        /// Retrieves drive items from the specified directory in a Microsoft Graph drive, optionally filtering by
        /// search text.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains the deserialized response of
        /// type T with the drive items matching the criteria.</returns>
        /// <exception cref="ArgumentNullException">Thrown if driveId or directoryId is null or consists only of white-space characters.</exception>
        public async Task<T> GetDriveItemsAsync<T>(string driveId, string directoryId, string searchText, string token)
        {
            if (string.IsNullOrWhiteSpace(driveId)) throw new ArgumentNullException(nameof(driveId));
            if (string.IsNullOrWhiteSpace(directoryId)) throw new ArgumentNullException(nameof(directoryId));

            string url;

            // Build URL based on whether search text exists
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                string encodedSearch = Uri.EscapeDataString(searchText);
                url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{directoryId}/search(q='{encodedSearch}')";
                Log.Information("[HTTP] Using filtered search | SearchText={Text}", searchText);
            }
            else
            {
                url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{directoryId}/children";
                Log.Information("[HTTP] No filter — normal scan");
            }

            return await GetResultAsync<T>(url, token);
        }

        /// <summary>
        /// Asynchronously sends a GET request to the specified URL using a bearer token and deserializes the JSON
        /// response to the specified type.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains the deserialized response of
        /// type T.</returns>
        /// <exception cref="Exception">Thrown if the HTTP response indicates a failure status code.</exception>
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

                throw new Exception($"Graph API call failed for URL: {url}");
            }

            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
    }
}