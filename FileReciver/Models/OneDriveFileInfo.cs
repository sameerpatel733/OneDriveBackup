using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OneDriveBackup.Models
{
    public class OneDriveItemResponse
    {
        public List<OneDriveFileInfo> value { get; set; }
    }

    public class OneDriveFileInfo
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }               // maps to FileId in DB

        public string Path { get; set; }           // maps to FileOriginalPath

        public string DirectoryName { get; set; }    // maps to FileOriginalLocation

        [JsonPropertyName("name")]
        public string Name { get; set; }             //   stored WITHOUT extension in DB

        public string Extension { get; set; }        // maps to FileOriginalExtension

        [JsonPropertyName("createdDateTime")]
        public DateTime CreationTime { get; set; }   // maps to FileCreatedDate

        [JsonPropertyName("lastModifiedDateTime")]
        public DateTime LastWriteTime { get; set; }  // maps to FileModifiedDate

        public DateTime LastAccessTime { get; set; } // maps to FileLastAccessDate

        [JsonPropertyName("size")]
        public long Length { get; set; }             // maps to FileSize

        [JsonPropertyName("folder")]
        public Folder folder { get; set; }           // null if item is a file
        [JsonPropertyName("parentReference")]
        public ParentReference ParentReference { get; set; }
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