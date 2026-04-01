using Microsoft.VisualBasic.ApplicationServices;

namespace OneDriveBackupUI
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            panel1 = new Panel();
            lblAccounts = new Label();
            cmbAccounts = new ComboBox();
            btnAddUser = new Button();
            btnRemoveAccount = new Button();
            btngetAccessToken = new Button();
            btnSelect = new Button();
            panel3 = new Panel();
            btnStartBackup = new Button();
            dataGridView1 = new DataGridView();
            FolderName = new DataGridViewTextBoxColumn();
            FolderId = new DataGridViewTextBoxColumn();
            btnReset = new Button();
            dataGridView2 = new DataGridView();
            panel2 = new Panel();
            textBox1 = new TextBox();
            textBox2 = new TextBox();
            panel1.SuspendLayout();
            panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dataGridView2).BeginInit();
            panel2.SuspendLayout();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.Controls.Add(lblAccounts);
            panel1.Controls.Add(cmbAccounts);
            panel1.Controls.Add(btnAddUser);
            panel1.Controls.Add(btnRemoveAccount);
            panel1.Controls.Add(btngetAccessToken);
            panel1.Controls.Add(btnSelect);
            panel1.Location = new Point(20, 18);
            panel1.Name = "panel1";
            panel1.Size = new Size(862, 71);
            panel1.TabIndex = 0;
            // 
            // lblAccounts
            // 
            lblAccounts.AutoSize = true;
            lblAccounts.Location = new Point(3, 28);
            lblAccounts.Name = "lblAccounts";
            lblAccounts.Size = new Size(77, 25);
            lblAccounts.TabIndex = 0;
            lblAccounts.Text = "Account";
            // 
            // cmbAccounts
            // 
            cmbAccounts.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAccounts.Location = new Point(90, 24);
            cmbAccounts.Name = "cmbAccounts";
            cmbAccounts.Size = new Size(200, 33);
            cmbAccounts.TabIndex = 1;
            // 
            // btnAddUser
            // 
            btnAddUser.Location = new Point(300, 22);
            btnAddUser.Name = "btnAddUser";
            btnAddUser.Size = new Size(100, 34);
            btnAddUser.TabIndex = 2;
            btnAddUser.Text = "Add User";
            btnAddUser.UseVisualStyleBackColor = true;
            btnAddUser.Click += btnAddUser_Click;
            // 
            // btnRemoveAccount
            // 
            btnRemoveAccount.Location = new Point(410, 22);
            btnRemoveAccount.Name = "btnRemoveAccount";
            btnRemoveAccount.Size = new Size(100, 34);
            btnRemoveAccount.TabIndex = 3;
            btnRemoveAccount.Text = "Remove";
            btnRemoveAccount.UseVisualStyleBackColor = true;
            btnRemoveAccount.Click += btnRemoveAccount_Click;
            // 
            // btngetAccessToken
            // 
            btngetAccessToken.Location = new Point(520, 22);
            btngetAccessToken.Name = "btngetAccessToken";
            btngetAccessToken.Size = new Size(120, 34);
            btngetAccessToken.TabIndex = 4;
            btngetAccessToken.Text = "Get Token";
            btngetAccessToken.UseVisualStyleBackColor = true;
            btngetAccessToken.Click += btnGetAccessToken_Click;
            // 
            // btnSelect
            // 
            btnSelect.Location = new Point(650, 22);
            btnSelect.Name = "btnSelect";
            btnSelect.Size = new Size(112, 34);
            btnSelect.TabIndex = 5;
            btnSelect.Text = "Select";
            btnSelect.UseVisualStyleBackColor = true;
            btnSelect.Click += btnSelect_Click;
            // 
            // panel3
            // 
            panel3.Controls.Add(textBox2);
            panel3.Controls.Add(btnStartBackup);
            panel3.Controls.Add(dataGridView1);
            panel3.Location = new Point(20, 95);
            panel3.Name = "panel3";
            panel3.Size = new Size(862, 261);
            panel3.TabIndex = 8;
            // 
            // btnStartBackup
            // 
            btnStartBackup.Location = new Point(738, 40);
            btnStartBackup.Name = "btnStartBackup";
            btnStartBackup.Size = new Size(112, 34);
            btnStartBackup.TabIndex = 0;
            btnStartBackup.Text = "Start Backup";
            btnStartBackup.UseVisualStyleBackColor = true;
            btnStartBackup.Click += btnStartBackup_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Columns.AddRange(new DataGridViewColumn[] { FolderName, FolderId });
            dataGridView1.Location = new Point(3, 40);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowHeadersWidth = 62;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.Size = new Size(712, 218);
            dataGridView1.TabIndex = 1;
            dataGridView1.Visible = false;
            // 
            // FolderName
            // 
            FolderName.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            FolderName.HeaderText = "Folder Name";
            FolderName.MinimumWidth = 8;
            FolderName.Name = "FolderName";
            // 
            // FolderId
            // 
            FolderId.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            FolderId.HeaderText = "Folder Id";
            FolderId.MinimumWidth = 8;
            FolderId.Name = "FolderId";
            // 
            // btnReset
            // 
            btnReset.Location = new Point(735, 47);
            btnReset.Name = "btnReset";
            btnReset.Size = new Size(112, 34);
            btnReset.TabIndex = 2;
            btnReset.Text = "Reset";
            btnReset.UseVisualStyleBackColor = true;
            btnReset.Click += btnReset_Click;
            // 
            // dataGridView2
            // 
            dataGridView2.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView2.Location = new Point(20, 47);
            dataGridView2.Name = "dataGridView2";
            dataGridView2.RowHeadersWidth = 62;
            dataGridView2.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView2.Size = new Size(709, 237);
            dataGridView2.TabIndex = 1;
            // 
            // panel2
            // 
            panel2.Controls.Add(textBox1);
            panel2.Controls.Add(dataGridView2);
            panel2.Controls.Add(btnReset);
            panel2.Location = new Point(23, 362);
            panel2.Name = "panel2";
            panel2.Size = new Size(859, 301);
            panel2.TabIndex = 9;
            // 
            // textBox1
            // 
            textBox1.Location = new Point(20, 10);
            textBox1.Name = "textBox1";
            textBox1.ReadOnly = true;
            textBox1.Size = new Size(709, 31);
            textBox1.TabIndex = 3;
            textBox1.Text = "Config data from database . You can reset it by select and click reset";
            // 
            // textBox2
            // 
            textBox2.Location = new Point(0, 3);
            textBox2.Name = "textBox2";
            textBox2.ReadOnly = true;
            textBox2.Size = new Size(709, 31);
            textBox2.TabIndex = 4;
            textBox2.Text = "Selected folder list ";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoScroll = true;
            ClientSize = new Size(895, 675);
            Controls.Add(panel2);
            Controls.Add(panel3);
            Controls.Add(panel1);
            Name = "Form1";
            Text = "OneDrive Backup";
            panel1.ResumeLayout(false);
            panel1.PerformLayout();
            panel3.ResumeLayout(false);
            panel3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            ((System.ComponentModel.ISupportInitialize)dataGridView2).EndInit();
            panel2.ResumeLayout(false);
            panel2.PerformLayout();
            ResumeLayout(false);
        }

        // ── Control declarations ──────────────────────────────────────────────────────

        private Panel panel1;
        private ComboBox cmbAccounts;
        private Label lblAccounts;
        private Button btnAddUser;
        private Button btnRemoveAccount;
        private Button btngetAccessToken;
        private Button btnSelect;
        private Panel panel3;
        private DataGridView dataGridView1;
        private DataGridViewTextBoxColumn FolderName;
        private DataGridViewTextBoxColumn FolderId;
        private Button btnReset;
        private DataGridView dataGridView2;
        private Button btnStartBackup;
        private Panel panel2;
        private TextBox textBox1;
        private TextBox textBox2;
    }
}