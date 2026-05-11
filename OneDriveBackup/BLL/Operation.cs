wusing System;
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

        /// <summary>
        ///  this for entry of main root folder
        /// </summary>
        /// <exception cref="Exception"></exception>
        public async Task StartBackupAsync(string token, string uniquedirectoryid,string userId,int dataSetId)
        {
            // Get root metadata from Graph API
            var driveItem = await _connection.GetUserDriveItemAsync<DriveItem>(userId, uniquedirectoryid, token);

            if (driveItem == null)
            {
                Log.Error("Failed to get root metadata for directory: {DirectoryId}", uniquedirectoryid);
                throw new Exception("Graph API returned null.");
            }
 
            // Save root with REAL metadata
            int rootDirectoryId =
                _directoryOperationInDB.SaveDirectories(
                    new DriveItem
                    {
                        Path = driveItem.ParentReference.Path + "/" + driveItem.Name,
                        Id = driveItem.Id,
                        Name = driveItem.Name,
                        CreatedDateTime = driveItem.CreatedDateTime,
                        LastModifiedDateTime = driveItem.LastModifiedDateTime
                    },
                    0,userId,dataSetId);

            Log.Information("==================================================");
            Log.Information("[SERVER ] Backup started | Root={Root}", uniquedirectoryid);
            Log.Information("==================================================");
        }
    }
}