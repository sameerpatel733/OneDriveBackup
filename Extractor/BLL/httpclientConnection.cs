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
        private static readonly HttpClient _httpClient = new HttpClient();

        /// <summary>
        /// Retrieves the child items of a specified directory from a drive using the Microsoft Graph API.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains the deserialized response of
        /// type T with the directory's child items.</returns>
        /// <exception cref="ArgumentNullException">Thrown if driveId or directoryId is null or consists only of white-space characters.</exception>
        public async Task<T> GetDriveItemChildrenAsync<T>(string driveId, string directoryId, string token)
        {
            if (string.IsNullOrWhiteSpace(driveId)) throw new ArgumentNullException(nameof(driveId));
            if (string.IsNullOrWhiteSpace(directoryId)) throw new ArgumentNullException(nameof(directoryId));

            string url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{directoryId}/children";
            return await GetResultAsync<T>(url, token);
        }


        /// <summary>
        /// Sends an HTTP GET request to the specified URL using a bearer token and deserializes the JSON response to
        /// the specified type.
        /// </summary>
        /// <typeparam name="T">The type to which the JSON response is deserialized.</typeparam>
        /// <param name="url">The URL of the resource to request. Must be a valid HTTP or HTTPS endpoint.</param>
        /// <param name="token">The bearer token used for authorization. Cannot be null or empty.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the deserialized response of
        /// type T.</returns>
        /// <exception cref="Exception">Thrown if the HTTP response indicates failure.</exception>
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

                // It's helpful to include the URL in the exception message too
                throw new Exception($"Graph API call failed for URL: {url}");
            }

            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
    }
}