using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace OneDriveBackupUI.Model
{
    public class DriveResponse
    {
        [JsonPropertyName("value")]
        public List<DriveItem> Value { get; set; }
    }
    public class DriveItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("folder")]
        public Folder folder { get; set; }
    }
    public class Folder
    {
        public int childCount { get; set; }
    }
}
