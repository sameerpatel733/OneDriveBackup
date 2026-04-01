using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.VisualBasic.ApplicationServices;
using OneDriveBackup.BLL;
using OneDriveBackupUI.DAL;
using OneDriveBackupUI.Model;

namespace OneDriveBackupUI
{
    public partial class Form2 : Form
    {
        static readonly string clientId = "7b21c954-019a-4dc6-9c8f-503680686e6b";
        static readonly string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";
        string token;
        private List<(string Id, string Name)> _allFolders = new List<(string, string)>();
        HttpClientConnection connection = new HttpClientConnection(clientId, connectionString);
        string _userId;


        public Form2(string accessToken, string userId)
        {
            InitializeComponent();
            token = accessToken;
            _userId = userId;
            ids = new Dictionary<string, string>();
        }
        private async void Form2_LoadAsync(object sender, EventArgs e)
        {
            ids.Clear();           
            _allFolders.Clear();   
            dataGridView1.Rows.Clear();
            await LoadOneDriveFiles(token);
        }

        public async Task LoadOneDriveFiles(string accessToken)
        {
            dataGridView1.Rows.Clear();
            _allFolders.Clear();

            string url = "https://graph.microsoft.com/v1.0/me/drive/root/children";
            var result = await connection.GetResultAsync<DriveResponse>(url, accessToken);

            foreach (var file in result.Value)
            {
                if (file.folder != null) // only folders
                {
                    string id = file.Id;
                    string name = file.Name;

                    _allFolders.Add((id, name));
                    this.Invoke((Action)(() =>
                    {
                        AddRowToGrid(id, name);
                    }));
                }
            }
        }

        public Dictionary<string, string> GetSelectedFolderIds()
        {
            var selectedIds = new Dictionary<string, string>();

            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                bool isChecked = row.Cells["Select"].Value as bool? == true;
                if (isChecked)
                {
                    string id = row.Cells["FolderId"].Value?.ToString();
                    string name = row.Cells["DirectoryName"].Value?.ToString();
                    if (!string.IsNullOrEmpty(id) || !string.IsNullOrEmpty(name))
                        selectedIds.Add(id, name);
                }
            }
            return selectedIds;
        }

        // Update AddRowToGrid to restore checked state
        private void AddRowToGrid(string id, string name)
        {
            int rowIndex = dataGridView1.Rows.Add();
            dataGridView1.Rows[rowIndex].Cells["Select"].Value = ids.ContainsKey(id); // ← restore check
            dataGridView1.Rows[rowIndex].Cells["DirectoryName"].Value = name;
            dataGridView1.Rows[rowIndex].Cells["FolderId"].Value = id;
        }

        Dictionary<string, string> ids = new Dictionary<string, string>();

        private void JsonObj()
        {
            var obj = new Backupconfig
            {
                ClientId = clientId,
                Accesstoken = token,
                Folders = ids.Select(x => new BackupFolder
                {
                    FolderId = x.Key,
                    FolderName = x.Value
                }).ToList(),
            };

            int configId = databaseOperation.Insert(JsonSerializer.Serialize(obj), _userId);

            var filter = new FilterOptions
            {
                SearchText = !string.IsNullOrWhiteSpace(txtSearch.Text)
                    ? txtSearch.Text
                    : null,

                SearchType = !string.IsNullOrWhiteSpace(txtSearch.Text)
                    ? cmbSearchType.SelectedItem?.ToString()
                    : null,

                IsDateFilterEnabled = chkDateFilter.Checked,

                DateMode = chkDateFilter.Checked
                    ? cmbDateMode.SelectedItem?.ToString()
                    : null,

                FromDate = chkDateFilter.Checked
                    ? dtpFrom.Value
                    : (DateTime?)null,

                ToDate = chkDateFilter.Checked
                    ? dtpTo.Value
                    : (DateTime?)null
            };
            databaseOperation.InsertInSearchMaster(JsonSerializer.Serialize(filter), _userId,configId);
        }

        public event EventHandler<Dictionary<string, string>>? OnFoldersSelected;
        private void btnName_Click(object sender, EventArgs e)
        {
            ids = GetSelectedFolderIds();

            if (ids.Count == 0)
            {
                MessageBox.Show("Please select at least one folder.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            JsonObj();
            OnFoldersSelected?.Invoke(this, ids);
            this.Close();
        }

        private void btnAll_Click_1(object sender, EventArgs e)
        {
            foreach (var (Id, Name) in _allFolders)
            {
                if (!ids.ContainsKey(Id))
                    ids[Id] = Name;
            }

            // Check all visible rows
            foreach (DataGridViewRow row in dataGridView1.Rows)
                row.Cells["Select"].Value = true;

            MessageBox.Show($"{ids.Count} folders selected.");
        }

        private void btnClearFilters_Click(object sender, EventArgs e)
        {

        }

        private void chkDateFilter_CheckedChanged(object sender, EventArgs e)
        {
            if (chkDateFilter.Checked)
            {
                cmbDateMode.Enabled = true;
            }
            else
            {
                cmbDateMode.Enabled = false;
            }
        }

        private void cmbDateMode_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbDateMode.SelectedIndex == 0)
            {
                dtpFrom.Enabled = true;
                dtpTo.Enabled = true;
            }
            else if (cmbDateMode.SelectedIndex == 1)
            {
                dtpFrom.Enabled = true;
                dtpTo.Enabled = false;
            }
            else if (cmbDateMode.SelectedIndex == 2)
            {
                dtpTo.Enabled = true;
                dtpFrom.Enabled = false;
            }
        }
    }
}
