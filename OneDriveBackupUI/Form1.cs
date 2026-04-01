using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using OneDriveBackup.BLL;
using OneDriveBackupUI.DAL;
using OneDriveBackupUI.Model;
using RabbitMQ.Client;

namespace OneDriveBackupUI
{
    public partial class Form1 : Form
    {
        static readonly string clientId = "7b21c954-019a-4dc6-9c8f-503680686e6b";
        static readonly string connectionString = "Server=DESKTOP-18ECICS;Database=OneDriveBackup;Trusted_Connection=True;TrustServerCertificate=True;";

        private string _accessToken = "";
        private string _userId = "";
        private readonly HttpClientConnection _connection;
        private List<(string Id, string Name)> _allFolders = new();
        private HttpClient _searchClient;
        private string _searchQuery;
        private string _searchFilterType;
        private string _searchDateMode;
        private HashSet<string> _rootFolderIds;

        public Form1()
        {
            InitializeComponent();
            _connection = new HttpClientConnection(clientId, connectionString);
            LoadDataGrid();
            LoadAccountsDropdown();
        }

        AccountRepository repo = new AccountRepository(connectionString);

        // ── Config data grid ──────────────────────────────────────────────────────────

        public void LoadDataGrid()
        {
            if (string.IsNullOrEmpty(_userId)) return;
            dataGridView2.DataSource = databaseOperation.importconfigdata(_userId);
        }

        // ── Accounts dropdown ─────────────────────────────────────────────────────────
        private async Task LoadAccountsDropdown()
        {
            var accounts = await repo.GetAllAccountsAsync();

            cmbAccounts.Items.Clear();
            foreach (var (userId, username) in accounts)
                cmbAccounts.Items.Add(new AccountItem { UserId = userId, Display = username });

            if (cmbAccounts.Items.Count > 0)
                cmbAccounts.SelectedIndex = 0;
        }

        // ── Toolbar button handlers ───────────────────────────────────────────────────

        private async void btnAddUser_Click(object sender, EventArgs e)
        {
            try
            {
                btnAddUser.Enabled = false;
                var (userId, username) = await _connection.AddNewUserAsync();
                MessageBox.Show($"Account added: {username}");
                await LoadAccountsDropdown();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding user: {ex.Message}");
            }
            finally
            {
                btnAddUser.Enabled = true;
            }
        }

        private async void btnGetAccessToken_Click(object sender, EventArgs e)
        {
            try
            {
                var selected = cmbAccounts.SelectedItem as AccountItem;
                if (selected == null)
                {
                    MessageBox.Show("Please select an account.");
                    return;
                }

                //   Clear previous account's data before switching
                _accessToken = "";
                _userId = "";
                dataGridView1.Rows.Clear();  //   clear folder grid
                dataGridView2.DataSource = null; //   clear config grid

                _userId = selected.UserId;
                _accessToken = await _connection.GetTokenAsync(_userId);

                MessageBox.Show($"Access Token generated for: {selected.Display}");
                LoadDataGrid(); //   now loads correct account's configs
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error getting token: {ex.Message}");
            }
        }

        // ── Permission check ──────────────────────────────────────────────────────────

        private async Task<bool> CheckRequiredPermissionsAsync()
        {
            var required = new[] { "Files.Read", "Files.ReadWrite", "User.Read" };
            var missing = new List<string>();

            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _accessToken);

                // Test User.Read
                var userResponse = await client.GetAsync("https://graph.microsoft.com/v1.0/me");
                if (!userResponse.IsSuccessStatusCode)
                    missing.Add("User.Read");

                // Test Files.Read (access drive root)
                var driveResponse = await client.GetAsync("https://graph.microsoft.com/v1.0/me/drive/root");
                if (!driveResponse.IsSuccessStatusCode)
                {
                    missing.Add("Files.Read.All");
                    missing.Add("Files.ReadWrite.All");
                }

                if (missing.Count > 0)
                {
                    MessageBox.Show(
                        $"Missing required permissions:\n\n" +
                        string.Join("\n", missing.Select(p => $" {p}")) +
                        "\n\nPlease re-authenticate with the correct permissions.",
                        "Permission Check Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return false;
                }

                MessageBox.Show(
                    "All required permissions granted:\n\n" +
                    "User.Read\n" +
                    "Files.Read.All\n" +
                    "Files.ReadWrite.All",
                    "Permission Check Passed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error checking permissions:\n{ex.Message}",
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private async void btnSelect_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_accessToken))
            {
                MessageBox.Show("Please get an access token first.");
                return;
            }

            if (string.IsNullOrEmpty(_userId))
            {
                MessageBox.Show("Please select an account and get an access token first.");
                return;
            }

            bool hasPermissions = await CheckRequiredPermissionsAsync();
            if (!hasPermissions) return;

            //   Always new Form2 instance — never reuse
            var form2 = new Form2(_accessToken, _userId);
            form2.OnFoldersSelected += (s, selectedFolders) =>
            {
                dataGridView1.Rows.Clear(); //   clear old account's folders
                foreach (var kvp in selectedFolders)
                    AddFolderToGrid(kvp.Key, kvp.Value);
                LoadDataGrid(); //   refresh config grid after new selection
            };

            form2.ShowDialog();
            dataGridView1.Visible = true;

            if (dataGridView1.Rows.Count > 0)
                dataGridView1.Rows[0].Selected = true;
        }


        private void AddFolderToGrid(string id, string name)
        {
            // Avoid duplicate rows
            foreach (DataGridViewRow existing in dataGridView1.Rows)
            {
                if (existing.Cells["FolderId"].Value?.ToString() == id)
                    return;
            }

            int rowIndex = dataGridView1.Rows.Add();
            dataGridView1.Rows[rowIndex].Cells["FolderId"].Value = id;
            dataGridView1.Rows[rowIndex].Cells["FolderName"].Value = name;
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            var value = dataGridView2.SelectedRows[0].Cells[0].Value;
            if (value == null)
            {
                MessageBox.Show("Please select a row to reset");
                return;
            }
            int id = Convert.ToInt32(value);
            databaseOperation.updatestatusofconfig(id, _userId);
            MessageBox.Show($"Resetting config with ID: {id}");
            LoadDataGrid();
        }

        private async void btnRemoveAccount_Click(object sender, EventArgs e)
        {
            if (cmbAccounts.SelectedItem == null)
            {
                MessageBox.Show("Please select an account to remove.");
                return;
            }

            var selected = (AccountItem)cmbAccounts.SelectedItem;
            await repo.DeleteAccountAsync(selected.UserId);
            MessageBox.Show($"Account removed: {selected.Display}");
            LoadAccountsDropdown();
        }

        private async void btnStartBackup_Click(object sender, EventArgs e)
        {
            var factory = new ConnectionFactory { HostName = "localhost" };
            await using var connection = await factory.CreateConnectionAsync();
            await using var channel = await connection.CreateChannelAsync();

            await channel.QueueDeclareAsync(
                queue: "BackupQueue",
                durable: true,
                exclusive: false,
                autoDelete: false);

            byte[] body = Encoding.UTF8.GetBytes(_userId);

            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: "BackupQueue",
                body: body);

            MessageBox.Show("Backup started!");
        }
    }

    // ── Helper class for dropdown display ────────────────────────────────────────────
    public class AccountItem
    {
        public string UserId { get; set; }
        public string Display { get; set; }
        public override string ToString() => Display;
    }
}