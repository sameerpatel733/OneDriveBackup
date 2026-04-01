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
        public async Task StartBackupAsync(string token, string uniquedirectoryid,string userId)
        {
            string url = $"https://graph.microsoft.com/v1.0/users/{userId}/drive/items/{uniquedirectoryid}";
            var driveItem = await _connection.GetResultAsync<DriveItem>(url, token);
            
            if (driveItem == null)
            {
                Log.Error("Failed to get root metadata");
                throw new Exception("Graph API call failed");
            }

            Log.Information("Graph Id = {Id}", driveItem.Id);
            string rootId = driveItem.Id;
            string rootName = driveItem.Name;
            DateTime createdDate = driveItem.CreatedDateTime;
            DateTime modifiedDate = driveItem.LastModifiedDateTime;
            string path = driveItem.ParentReference.Path + "/" + driveItem.Name; 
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
                    0,userId);

            Log.Information("==================================================");
            Log.Information("[SERVER ] Backup started | Root={Root}", uniquedirectoryid);
            Log.Information("==================================================");
        }
    }
}