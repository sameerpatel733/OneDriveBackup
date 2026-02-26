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
        static readonly string clientId = "b92234b0-952d-4222-8680-30224c601809";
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

        public async Task ScanFilesByDirectoryId(string token, string folderPath, int parentDirectoryId)
        {
            folderPath = folderPath.Trim();

            // Remove drive letter
            if (folderPath.Contains(":\\"))
            {
                folderPath = folderPath.Substring(folderPath.IndexOf(":\\") + 2);
            }

            // Convert Windows path to OneDrive format
            folderPath = folderPath.Replace("\\", "/").TrimStart('/');
            string encodedPath = Uri.EscapeDataString(folderPath).Replace("%2F", "/");

            // This URL gets all files in the specified path; folders are filtered out below
            string url = $"https://graph.microsoft.com/v1.0/me/drive/root:/{encodedPath}:/children";

            var driveItem = await _connection.GetResultAsync<OneDriveItemResponse>(url, token);

            foreach (var item in driveItem.value)
            {
                // Skip folders
                if (item.folder != null)
                {
                    continue;
                }

                string name = item.Name;
                int newFileId = 0;

                try
                {
                    string id = item.Id;
                    string extension = Path.GetExtension(name);
                    string nameWithoutExt = Path.GetFileNameWithoutExtension(name);
                    string fileLocation = string.IsNullOrWhiteSpace(folderPath)
                        ? "/"
                        : "/" + folderPath.Replace("\\", "/").Trim('/') + "/";

                    DateTime createdDate = item.CreationTime;
                    DateTime modifiedDate = item.LastWriteTime;
                    long fileSize = item.Length;

                    // Check if file already exists in DB (to handle modified files)
                    var existingFile = _filesRepositories.GetFile(parentDirectoryId, nameWithoutExt);

                    if (existingFile != null)
                    {
                        DateTime fsTime = modifiedDate;
                        DateTime dbTime = existingFile.FileModifiededDate;
                        bool isChanged = fsTime.AddSeconds(-1) > dbTime || fileSize != existingFile.FileSize;

                        if (isChanged)
                        {
                            Log.Information("File is modified on Date : {LastWritetime} | File Id : {id}",
                                modifiedDate, existingFile.FileId);
                        }
                        else
                        {
                            continue;
                        }
                    }

                    // Save new/modified file to DB with CopyStatus = 1 (pending)
                    newFileId = _filesRepositories.saveFiles(
                        new OneDriveFileInfo
                        {
                            Id = id,
                            DirectoryName = fileLocation,
                            Name = nameWithoutExt,        
                            Extension = extension,
                            CreationTime = createdDate,
                            LastWriteTime = modifiedDate,
                            LastAccessTime = modifiedDate,
                            Length = fileSize
                        },
                        parentDirectoryId
                    );

                    Log.Information("File details saved to DB | File Id: {fileid} | File Path: {directoryPath}", newFileId, name);

                    string downloadUrl = $"https://graph.microsoft.com/v1.0/me/drive/items/{id}/content";

                    using var requestMessage = new HttpRequestMessage(HttpMethod.Get, downloadUrl);
                    requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                    using var response = await _httpClient.SendAsync(requestMessage, HttpCompletionOption.ResponseHeadersRead);

                    if (!response.IsSuccessStatusCode)
                    {
                        string errorBody = await response.Content.ReadAsStringAsync();
                        throw new Exception($"Download failed: {response.StatusCode} - {errorBody}");
                    }

                    using var contentStream = await response.Content.ReadAsStreamAsync();
                    string destinationPath = _saveFiletoBackup.FileCopyToBackup(contentStream, name, newFileId);

                    //  Fixed: null guard in case GetDirectoryName returns null
                    string nativeDir = Path.GetDirectoryName(destinationPath) ?? destinationPath;
                    _filesRepositories.saveNativeLocation(newFileId, nativeDir);

                    Log.Information("Native location added to DB | File Id: {fileid} | File Path: {directoryPath}",
                        newFileId, name);

                    _filesRepositories.UpdateFileStatus(newFileId, 5);

                    Log.Information("File status set to 5 (Success) | File Id: {fileid} | File Path: {directoryPath}",
                        newFileId, name);
                }
                catch (Exception ex)
                {
                    Log.Error("Error processing file | File Id: {fileid} | File Path: {directoryPath} | Error: {errorMessage}",
                        newFileId, name, ex.Message);

                    //  Fixed: guard added so UpdateFileStatus(0, 3) is never called
                    if (newFileId > 0)
                    {
                        _filesRepositories.UpdateFileStatus(newFileId, 3);
                        Log.Information("File status set to 3 (Failed) | File Id: {fileid} | File Path: {directoryPath}",
                            newFileId, name);
                    }
                }
            }
        }
    }
}