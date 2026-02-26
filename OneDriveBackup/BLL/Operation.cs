using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Azure;
using FileBackupServer.Interface;
using Microsoft.Data.SqlClient;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using Serilog;

namespace OneDriveBackup.BLL
{
    internal class Operation : IOperation
    {
        private readonly IDirectoryOperationInDB _directoryOperationInDB;
        private readonly IhttpclientConnection _connection;

        public Operation(IDirectoryOperationInDB directoryOperationInDB, IhttpclientConnection connection)
        {
            _directoryOperationInDB = directoryOperationInDB;
            _connection = connection;
        }

        // this for entry of main root folder
        public async Task StartBackupAsync(string token, string rootFolderPath)
        {
            // this url return /Logs
            string url = $"https://graph.microsoft.com/v1.0/me/drive/root:/{rootFolderPath}";
            var driveItem = await _connection.GetResultAsync<DriveItem>(url, token);

            if (driveItem == null)
            {
                Log.Error("Failed to get root metadata");
                return;
            }
            Log.Information("Graph Id = {Id}", driveItem.Id);
            string rootId = driveItem.Id;
            string rootName = driveItem.Name;
            DateTime createdDate = driveItem.CreatedDateTime;
            DateTime modifiedDate = driveItem.LastModifiedDateTime;
            string path = rootFolderPath;
            // Save root with REAL metadata
            int rootDirectoryId =
                _directoryOperationInDB.SaveDirectories(
                    new DriveItem
                    {
                        Path = path,
                        Id = rootId,
                        Name = rootName,
                        CreatedDateTime = createdDate,
                        LastModifiedDateTime = modifiedDate
                    },
                    0);

            Log.Information("==================================================");
            Log.Information("[SERVER ] Backup started | Root={Root}", rootFolderPath);
            Log.Information("==================================================");
        }

        // scan ittrative directories of root directory
        public async Task Scanittative(string token)
        {
            while (true)
            {
                // Get pending directories from DB
                var pendingDirectories = _directoryOperationInDB.GetDirectoriesId();

                if (pendingDirectories == null || pendingDirectories.Count == 0)
                {
                    Log.Information("No pending directories found.");
                    break;
                }

                foreach (var dir in pendingDirectories)
                {
                    try
                    {
                        Log.Information("[RECEIVER] Processing started | DirectoryId={Id} Path={Path}", dir.directoryId, dir.path);
                        _directoryOperationInDB.UpdateDirectoryStatus(dir.directoryId, 2); // Mark as in process
                        Log.Information("Directory copy status changed to 2   | Path={Path}", dir.path);

                        // this url return the children of the directory with given path and filter only folders
                        string url = $"https://graph.microsoft.com/v1.0/me/drive/root:/{dir.path}:/children?$filter=folder ne null";

                        var result = await _connection.GetResultAsync<DriveItemResponse>(url,token);
                        if (result == null) continue;

                        foreach (var item in result.value)
                        {
                            if(item.folder == null)
                                continue;

                            string id = item.Id;
                            string name = item.Name;
                            DateTime createdDate = item.CreatedDateTime;
                            DateTime modifiedDate = item.LastModifiedDateTime;
                            string fullPath = string.IsNullOrWhiteSpace(dir.path) ? name: dir.path.TrimEnd('/') + "/" + name;

                            int newDirectoryId = _directoryOperationInDB.SaveDirectories(
                                new DriveItem
                                {
                                    Id = id,
                                    Name = name,
                                    Path = fullPath,
                                    CreatedDateTime = createdDate,
                                    LastModifiedDateTime = modifiedDate
                                }
                                , dir.directoryId);

                            Log.Information("[SCAN] Directory discovered | Id={DirectoryId} Path={Path}", dir.directoryId, dir.path);
                        }
                        _directoryOperationInDB.UpdateDirectoryStatus(dir.directoryId, 5);

                        Log.Information("[RECEIVER] Processing completed | DirectoryId={Id}", dir.directoryId);
                    }
                    catch (Exception ex)
                    {
                        Log.Error(ex, "Error processing directory Id {Id} Path {Path}", dir.directoryId, dir.path);
                        _directoryOperationInDB.UpdateDirectoryStatus(dir.directoryId, 3); // Mark as failed
                    }
                }
            }
        } 
    }
}