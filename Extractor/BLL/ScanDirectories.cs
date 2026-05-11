using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using FileBackupServer.Interface;
using OneDriveBackup.Interface;
using OneDriveBackup.Models;
using Serilog;
using static System.Net.Mime.MediaTypeNames;

namespace FileBackupServer.BLL
{
    internal class ScanDirectories : IScanDirectories
    {
        private readonly IDirectoriesRepository _drepo;
        private readonly IhttpclientConnection _connection;

        public ScanDirectories(IDirectoriesRepository drepo, IhttpclientConnection connection)
        {
            _drepo = drepo;
            _connection = connection;
        }

        /// <summary>
        /// Scans the specified directory by its unique identifier, applying configured filters and updating directory
        /// status and entries in the database as appropriate.
        /// </summary>
        /// <returns>A task that represents the asynchronous scan operation.</returns>
        public async Task ScanDirectoryById(string directoryId, string token, string UserId, int configId)
        {
            //  Get config data from DB using configId and UserId
            var configData = _drepo.GetConfigWithSearchId(UserId, configId);

            // Deserialize the ConfigJson to get filter options
            int searchId = configData.SearchId;

            //  Get the details about filter options from the deserialized object
            var filters = JsonSerializer.Deserialize<FilterOptions>(configData.ConfigJson);

            // Get the directory unique id, path ,user id  details from DB using directoryId
            var dir = _drepo.GetDirectoryUniqueIdByPath(directoryId);

            if (dir == null || dir.Count == 0)
            {
                Log.Error("[EXTRACTOR] Directory not found in DB for UniqueId: {Id}", directoryId);
                return;
            }

            var dirid = dir[0].Item1;
            var path = dir[0].Item2;
            var userId = dir[0].Item3;

            try
            {
                Log.Information("[RECEIVER] Processing started | DirectoryId={Id} Path={Path}", dirid, path);
                // Update the status of directory in DB to "In Progress" (status code 2)
                _drepo.UpdateDirectoryStatus(dirid, 2);

                //  CONDITION BASED LOGIC
                if (!string.IsNullOrWhiteSpace(filters?.SearchText) || filters?.IsDateFilterEnabled == true)
                {
                    try
                    {
                        // CASE 1: SearchText exists
                        Log.Information("[SCAN] Search mode | SearchText={Text}", filters.SearchText);

                        // here we add a new entry in DB with searchId and SearchText, so that we can track the search operation and its result
                        _drepo.SaveDirectories(
                            new DriveItem
                            {
                                Id = directoryId,                
                                Name = $"SearchId ={searchId.ToString()} ",               
                                Path = "Search Term ",               
                                CreatedDateTime = DateTime.Now,
                                LastModifiedDateTime = DateTime.Now
                            }, dirid, userId,configId);

                        _drepo.UpdateDirectoryStatusForSearch(searchId.ToString(), 5);
                        Log.Information("[SCAN] Saved search entry | SearchId={Id} | Path={Path}",
                            searchId, filters.SearchText);
                    }
                    catch (Exception ex)
                    {
                        _drepo.UpdateDirectoryStatusForSearch(searchId.ToString(), 3);
                        Log.Information("[SCAN] Fail search entry | SearchId={Id} | Path={Path}",
                            searchId, filters.SearchText);
                    }
                }
                else
                {
                    //  CASE 2: No SearchText → normal flow
                    string driveId = directoryId.Split('!')[0];
                    Log.Information("[SCAN] No search text — listing all children");

                    // here we call the API to get the list of children of given directory, and then save the sub directories in DB
                    var result = await _connection.GetDriveItemChildrenAsync<DriveItemResponse>(driveId, directoryId, token);

                    foreach (var item in result.value)
                    {
                        if (item.folder != null)
                        {
                            // create full path of sub directory by combining parent directory path and sub directory name, and then save the sub directory details in DB
                            string fullPaths = item.ParentReference.Path + "/" + item.Name;

                            // here we add a new entry in DB with sub directory details, so that we can track the sub directories of given directory
                            _drepo.SaveDirectories(
                                new DriveItem
                                {
                                    Id = item.Id,
                                    Name = item.Name,
                                    Path = fullPaths,
                                    CreatedDateTime = item.CreatedDateTime,
                                    LastModifiedDateTime = item.LastModifiedDateTime
                                }, dirid, userId,configId);
                        }
                    }
                }

                _drepo.UpdateDirectoryStatus(dirid, 5);
                Log.Information("[RECEIVER] Processing completed | DirectoryId={Id}", dirid);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error processing directory Id {Id} Path {Path}", dirid, path);
                _drepo.UpdateDirectoryStatus(dirid, 3);
                throw;
            }
        }
    }
}