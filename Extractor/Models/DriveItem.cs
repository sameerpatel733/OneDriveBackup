using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace OneDriveBackup.Models
{
    public class DriveItemResponse
    {
        public List<DriveItem> value { get; set; }
    }
    public class DriveItem
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("createdDateTime")]
        public DateTime CreatedDateTime { get; set; }

        [JsonPropertyName("lastModifiedDateTime")]
        public DateTime LastModifiedDateTime { get; set; }

        [JsonPropertyName("folder")]
        public Folder folder { get; set; }

        [JsonPropertyName("parentReference")]
        public ParentReference ParentReference { get; set; }

        public string? Path { get; set; }
    }
    public class Folder
    {
        public int childCount { get; set; }
    }

    public class ParentReference
    {
        [JsonPropertyName("path")]
        public string Path { get; set; }
        public string Id { get; set; }
    }
}
