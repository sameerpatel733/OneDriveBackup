using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using OneDriveBackup.Interface;
using Serilog;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace OneDriveBackup.BLL
{
    internal class httpclientConnection : IhttpclientConnection
    {
        private static readonly HttpClient _httpClient = new();   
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

                throw new Exception("Graph API call failed");
            }
            string json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(json);
        }
    } 
}
