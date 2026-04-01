namespace OneDriveBackupUI
{
    partial class Form2
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            panel2 = new Panel();
            panelFilters = new Panel();
            chkDateFilter = new CheckBox();
            cmbDateMode = new ComboBox();
            lblFrom = new Label();
            dtpFrom = new DateTimePicker();
            lblTo = new Label();
            dtpTo = new DateTimePicker();
            lblSearch = new Label();
            txtSearch = new TextBox();
            cmbSearchType = new ComboBox();
            btnClearFilters = new Button();
            btnAll = new Button();
            btnName = new Button();
            dataGridView1 = new DataGridView();
            Select = new DataGridViewCheckBoxColumn();
            DirectoryName = new DataGridViewTextBoxColumn();
            FolderId = new DataGridViewTextBoxColumn();
            panel2.SuspendLayout();
            panelFilters.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            SuspendLayout();
            // 
            // panel2
            // 
            panel2.Controls.Add(panelFilters);
            panel2.Controls.Add(btnAll);
            panel2.Controls.Add(btnName);
            panel2.Controls.Add(dataGridView1);
            panel2.Location = new Point(16, 12);
            panel2.Name = "panel2";
            panel2.Size = new Size(777, 491);
            panel2.TabIndex = 8;
            // 
            // panelFilters
            // 
            panelFilters.BackColor = Color.FromArgb(245, 247, 250);
            panelFilters.BorderStyle = BorderStyle.FixedSingle;
            panelFilters.Controls.Add(chkDateFilter);
            panelFilters.Controls.Add(cmbDateMode);
            panelFilters.Controls.Add(lblFrom);
            panelFilters.Controls.Add(dtpFrom);
            panelFilters.Controls.Add(lblTo);
            panelFilters.Controls.Add(dtpTo);
            panelFilters.Controls.Add(lblSearch);
            panelFilters.Controls.Add(txtSearch);
            panelFilters.Controls.Add(cmbSearchType);
            panelFilters.Controls.Add(btnClearFilters);
            panelFilters.Location = new Point(12, 16);
            panelFilters.Name = "panelFilters";
            panelFilters.Size = new Size(750, 105);
            panelFilters.TabIndex = 11;
            // 
            // chkDateFilter
            // 
            chkDateFilter.AutoSize = true;
            chkDateFilter.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            chkDateFilter.Location = new Point(3, 2);
            chkDateFilter.Name = "chkDateFilter";
            chkDateFilter.Size = new Size(137, 29);
            chkDateFilter.TabIndex = 0;
            chkDateFilter.Text = "Date Range";
            chkDateFilter.CheckedChanged += chkDateFilter_CheckedChanged;
            // 
            // cmbDateMode
            // 
            cmbDateMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDateMode.Enabled = false;
            cmbDateMode.Items.AddRange(new object[] { "Range", "Before", "After" });
            cmbDateMode.Location = new Point(143, 2);
            cmbDateMode.Name = "cmbDateMode";
            cmbDateMode.Size = new Size(90, 33);
            cmbDateMode.TabIndex = 1;
            cmbDateMode.SelectedIndexChanged += cmbDateMode_SelectedIndexChanged;
            // 
            // lblFrom
            // 
            lblFrom.AutoSize = true;
            lblFrom.Location = new Point(240, 6);
            lblFrom.Name = "lblFrom";
            lblFrom.Size = new Size(58, 25);
            lblFrom.TabIndex = 2;
            lblFrom.Text = "From:";
            // 
            // dtpFrom
            // 
            dtpFrom.Enabled = false;
            dtpFrom.Format = DateTimePickerFormat.Short;
            dtpFrom.Location = new Point(299, 6);
            dtpFrom.Name = "dtpFrom";
            dtpFrom.Size = new Size(130, 31);
            dtpFrom.TabIndex = 3;
            dtpFrom.Value = new DateTime(2026, 2, 23, 0, 0, 0, 0);
            // 
            // lblTo
            // 
            lblTo.AutoSize = true;
            lblTo.Location = new Point(436, 6);
            lblTo.Name = "lblTo";
            lblTo.Size = new Size(34, 25);
            lblTo.TabIndex = 4;
            lblTo.Text = "To:";
            // 
            // dtpTo
            // 
            dtpTo.Enabled = false;
            dtpTo.Format = DateTimePickerFormat.Short;
            dtpTo.Location = new Point(476, 6);
            dtpTo.Name = "dtpTo";
            dtpTo.Size = new Size(130, 31);
            dtpTo.TabIndex = 5;
            dtpTo.Value = new DateTime(2026, 3, 23, 0, 0, 0, 0);
            // 
            // lblSearch
            // 
            lblSearch.AutoSize = true;
            lblSearch.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblSearch.Location = new Point(10, 62);
            lblSearch.Name = "lblSearch";
            lblSearch.Size = new Size(74, 25);
            lblSearch.TabIndex = 6;
            lblSearch.Text = "Search:";
            // 
            // txtSearch
            // 
            txtSearch.Location = new Point(90, 56);
            txtSearch.Name = "txtSearch";
            txtSearch.PlaceholderText = "Search files or folders…";
            txtSearch.Size = new Size(250, 31);
            txtSearch.TabIndex = 7;
            // 
            // cmbSearchType
            // 
            cmbSearchType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbSearchType.Items.AddRange(new object[] { "All", "Files Only", "Folders Only" });
            cmbSearchType.Location = new Point(350, 59);
            cmbSearchType.Name = "cmbSearchType";
            cmbSearchType.Size = new Size(120, 33);
            cmbSearchType.TabIndex = 8;
            // 
            // btnClearFilters
            // 
            btnClearFilters.FlatStyle = FlatStyle.Flat;
            btnClearFilters.Font = new Font("Segoe UI", 9F);
            btnClearFilters.Location = new Point(635, 6);
            btnClearFilters.Name = "btnClearFilters";
            btnClearFilters.Size = new Size(100, 34);
            btnClearFilters.TabIndex = 11;
            btnClearFilters.Text = "✕  Clear";
            btnClearFilters.UseVisualStyleBackColor = true;
            btnClearFilters.Click += btnClearFilters_Click;
            // 
            // btnAll
            // 
            btnAll.Location = new Point(12, 445);
            btnAll.Name = "btnAll";
            btnAll.Size = new Size(112, 34);
            btnAll.TabIndex = 8;
            btnAll.Text = "All";
            btnAll.UseVisualStyleBackColor = true;
            btnAll.Click += btnAll_Click_1;
            // 
            // btnName
            // 
            btnName.Location = new Point(130, 445);
            btnName.Name = "btnName";
            btnName.Size = new Size(112, 34);
            btnName.TabIndex = 7;
            btnName.Text = "Done";
            btnName.UseVisualStyleBackColor = true;
            btnName.Click += btnName_Click;
            // 
            // dataGridView1
            // 
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Columns.AddRange(new DataGridViewColumn[] { Select, DirectoryName, FolderId });
            dataGridView1.Location = new Point(12, 127);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowHeadersWidth = 62;
            dataGridView1.Size = new Size(750, 312);
            dataGridView1.TabIndex = 1;
            // 
            // Select
            // 
            Select.FalseValue = false;
            Select.HeaderText = "Select";
            Select.MinimumWidth = 8;
            Select.Name = "Select";
            Select.TrueValue = true;
            Select.Width = 60;
            // 
            // DirectoryName
            // 
            DirectoryName.HeaderText = "Directory / File Name";
            DirectoryName.MinimumWidth = 8;
            DirectoryName.Name = "DirectoryName";
            DirectoryName.Width = 580;
            // 
            // FolderId
            // 
            FolderId.HeaderText = "FolderId";
            FolderId.MinimumWidth = 8;
            FolderId.Name = "FolderId";
            FolderId.Visible = false;
            FolderId.Width = 150;
            // 
            // Form2
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(801, 515);
            Controls.Add(panel2);
            Name = "Form2";
            Text = "Form2";
            Load += Form2_LoadAsync;
            panel2.ResumeLayout(false);
            panelFilters.ResumeLayout(false);
            panelFilters.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel panel2;
        private DataGridView dataGridView1;
        private DataGridViewCheckBoxColumn Select;
        private DataGridViewTextBoxColumn DirectoryName;
        private DataGridViewTextBoxColumn FolderId;
        private Button btnName;
        private Button btnAll;
        private Panel panelFilters;
        private CheckBox chkDateFilter;
        private ComboBox cmbDateMode;
        private Label lblFrom;
        private DateTimePicker dtpFrom;
        private Label lblTo;
        private DateTimePicker dtpTo;
        private Label lblSearch;
        private TextBox txtSearch;
        private ComboBox cmbSearchType;
        private Button btnClearFilters;
    }
}