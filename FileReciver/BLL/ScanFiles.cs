using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FileBackupClient.DAL;
using FileBackupClient.Interface;
using FileReciver;
using FileReciver.Interface;
using Microsoft.Identity.Client;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using Serilog;

namespace FileBackupClient.BLL
{
    internal class ScanFiles : IScanFiles
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly IFilesRepositories _filesRepositories;
        private readonly ISaveFiletoBackup _saveFiletoBackup;
        private readonly IhttpclientConnection _connection;

        public ScanFiles(IFilesRepositories frepo, ISaveFiletoBackup saveFiletoBackup, IhttpclientConnection connection)
        {
            _filesRepositories = frepo;
            _saveFiletoBackup = saveFiletoBackup;
            _connection = connection;
        }

        public async Task ScanFilesByDirectoryId(string folderPath, int parentDirectoryId, string userId, string token, int configId)
        {
            //   Load filter config
            string jsonFilter = _filesRepositories.GetConfig(userId, configId);
            var filters = JsonSerializer.Deserialize<FilterOptions>(jsonFilter);

            //   Get real OneDrive folder ID and driveId from DB
            string DirectoryId = _filesRepositories.GetDirectoryUniqueId(parentDirectoryId, userId);

            //   Validate DirectoryId is a real OneDrive ID (not a local DB integer)
            if (string.IsNullOrWhiteSpace(DirectoryId) || !DirectoryId.Contains('!'))
            {
                Log.Error("[FILERECEIVER] Invalid DirectoryUniqueId={Id} for DirectoryId={DirId} — skipping", DirectoryId, parentDirectoryId);
                return;
            }

            string driveId = DirectoryId.Split('!')[0];

            //   Build folder scope path from DB folder name (no extra API call needed)
            string folderName = _filesRepositories.GetDirectoryName(parentDirectoryId, userId);
            string folderGraphPath = $"/drive/root:/{folderName}";

            Log.Information("[FILERECEIVER] Folder scope path | FolderGraphPath={Path}", folderGraphPath);

            //   Build URL based on whether search text exists
            string url;
            if (!string.IsNullOrWhiteSpace(filters?.SearchText))
            {
                string encodedSearch = Uri.EscapeDataString(filters.SearchText);
                url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{DirectoryId}/search(q='{encodedSearch}')";
                Log.Information("[FILERECEIVER] Using filtered search | SearchText={Text}", filters.SearchText);
            }
            else
            {
                url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{DirectoryId}/children";
                Log.Information("[FILERECEIVER] No filter — normal scan");
            }

            var driveItem = await _connection.GetResultAsync<OneDriveItemResponse>(url, token);

            foreach (var item in driveItem.value)
            {
                //   Skip folders
                if (item.folder != null) continue;

                item.CreationTime = item.CreationTime == default ? DateTime.Now : item.CreationTime;
                item.LastWriteTime = item.LastWriteTime == default ? DateTime.Now : item.LastWriteTime;

                if (!string.IsNullOrWhiteSpace(filters?.SearchText))
                {
                    string itemPath = Uri.UnescapeDataString(item.ParentReference?.Path ?? "");
                    string scopePath = Uri.UnescapeDataString(folderGraphPath);
                    bool isInScope = itemPath.Equals(scopePath, StringComparison.OrdinalIgnoreCase)
                                  || itemPath.StartsWith(scopePath + "/", StringComparison.OrdinalIgnoreCase);

                    if (!isInScope)
                    {
                        Log.Information("[FILERECEIVER] Skipping — outside folder scope | File={Name} | Path={Path}",
                            item.Name, itemPath);
                        continue;
                    }
                }
                else
                {
                    string itemParentId = item.ParentReference?.Id;
                    if (!string.IsNullOrEmpty(itemParentId) && itemParentId != DirectoryId)
                    {
                        Log.Information("[FILERECEIVER] Skipping — outside selected folder | File={Name}", item.Name);
                        continue;
                    }
                }

                //   Date filter (if enabled)
                if (filters?.IsDateFilterEnabled == true)
                {
                    bool passes = filters.DateMode switch
                    {
                        "After" => item.LastWriteTime > filters.FromDate,
                        "Before" => item.LastWriteTime < filters.ToDate,
                        "Range" => item.LastWriteTime >= filters.FromDate &&
                                    item.LastWriteTime <= filters.ToDate,
                        _ => true
                    };

                    if (!passes)
                    {
                        Log.Information("[FILERECEIVER] Skipped by date filter | File={Name}", item.Name);
                        continue;
                    }
                }

                string name = item.Name;
                int newFileId = 0;

                try
                {
                    string id = item.Id;
                    string extension = Path.GetExtension(name);
                    string nameWithoutExt = Path.GetFileNameWithoutExtension(name);

                    //   Build clean file location path
                    string graphPath = item.ParentReference?.Path;
                    string cleanPath = graphPath?
                        .Replace("/drive/root:", "")
                        .Replace("\\", "/");
                    string fileLocation = string.IsNullOrWhiteSpace(cleanPath)
                        ? "/" : cleanPath + "/";

                    //   Safe dates — sanitized early AND again here as last-resort guard
                    DateTime createdDate = SafeSqlDate(item.CreationTime);
                    DateTime modifiedDate = SafeSqlDate(item.LastWriteTime);
                    long fileSize = item.Length;

                    //   Check if file already exists and is unchanged
                    var existingFile = _filesRepositories.GetFile(parentDirectoryId, nameWithoutExt);
                    if (existingFile != null)
                    {
                        bool isChanged = modifiedDate.AddSeconds(-1) > existingFile.FileModifiededDate
                                      || fileSize != existingFile.FileSize;

                        if (!isChanged)
                        {
                            Log.Information("[FILERECEIVER] File unchanged — skipping | Name={Name}", name);
                            continue;
                        }

                        Log.Information("[FILERECEIVER] File modified — re-processing | Name={Name}", name);
                    }

                    //   Save file metadata to DB
                    newFileId = _filesRepositories.saveFiles(
                        new OneDriveFileInfo
                        {
                            Id = id,
                            Path = fileLocation,
                            DirectoryName = fileLocation,
                            Name = nameWithoutExt,
                            Extension = extension,
                            CreationTime = createdDate,
                            LastWriteTime = modifiedDate,
                            LastAccessTime = modifiedDate,   // fallback — OneDrive doesn't expose LastAccessTime
                            Length = fileSize
                        },
                        parentDirectoryId,
                        userId
                    );

                    Log.Information("[FILERECEIVER] File saved | FileId={FileId} | Name={Name}", newFileId, name);

                    //   Download file content from OneDrive
                    string downloadUrl = $"https://graph.microsoft.com/v1.0/me/drive/items/{id}/content";

                    using var requestMessage = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                    requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    using var response = await _httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead);

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorBody = await response.Content.ReadAsStringAsync();
                        throw new Exception($"Download failed: {response.StatusCode} - {errorBody}");
                    }

                    using var stream = await response.Content.ReadAsStreamAsync();

                    string destinationPath = _saveFiletoBackup.FileCopyToBackup(stream, name, newFileId);

                    _filesRepositories.saveNativeLocation(newFileId, destinationPath);

                    _filesRepositories.UpdateFileStatus(newFileId, 5);

                    Log.Information("[FILERECEIVER] File completed successfully | FileId={FileId} | Name={Name}", newFileId, name);
                }
                catch (Exception ex)
                {
                    Log.Error("[FILERECEIVER] Error | File={Name} | Error={Error}", name, ex.Message);

                    if (newFileId > 0)
                        _filesRepositories.UpdateFileStatus(newFileId, 3);
                }
            }
        }

        //   Prevents SqlDateTime overflow — SQL Server minimum is 1753-01-01
        private DateTime SafeSqlDate(DateTime date)
        {
            return date < new DateTime(1753, 1, 1)
                ? new DateTime(1753, 1, 1)
                : date;
        }
    }
}