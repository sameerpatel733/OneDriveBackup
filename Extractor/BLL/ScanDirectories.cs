using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using FileBackupServer.DAL;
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

        public async Task ScanDirectoryById(string directoryId, string token, string UserId, int configId)
        {
            var configData = _drepo.GetConfigWithSearchId(UserId, configId);
            int searchId = configData.SearchId;
            var filters = JsonSerializer.Deserialize<FilterOptions>(configData.ConfigJson);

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
                _drepo.UpdateDirectoryStatus(dirid, 2);

                //  CONDITION BASED LOGIC
                if (!string.IsNullOrWhiteSpace(filters?.SearchText) || filters?.IsDateFilterEnabled == true)
                {
                    try
                    {
                        // CASE 1: SearchText exists
                        Log.Information("[SCAN] Search mode | SearchText={Text}", filters.SearchText);

                        _drepo.SaveDirectories(
                            new DriveItem
                            {
                                Id = directoryId,                
                                Name = $"SearchId ={searchId.ToString()} ",               
                                Path = "Search Term ",               
                                CreatedDateTime = DateTime.Now,
                                LastModifiedDateTime = DateTime.Now
                            }, dirid, userId);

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
                    string url = $"https://graph.microsoft.com/v1.0/drives/{driveId}/items/{directoryId}/children";

                    Log.Information("[SCAN] No search text — listing all children");

                    var result = await _connection.GetResultAsync<DriveItemResponse>(url, token);

                    foreach (var item in result.value)
                    {
                        if (item.folder != null)
                        {
                            string fullPaths = item.ParentReference.Path + "/" + item.Name;

                            _drepo.SaveDirectories(
                                new DriveItem
                                {
                                    Id = item.Id,
                                    Name = item.Name,
                                    Path = fullPaths,
                                    CreatedDateTime = item.CreatedDateTime,
                                    LastModifiedDateTime = item.LastModifiedDateTime
                                }, dirid, userId);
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