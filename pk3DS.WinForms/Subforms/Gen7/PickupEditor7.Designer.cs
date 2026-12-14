namespace pk3DS.WinForms;

partial class PickupEditor7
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
        this.B_Save = new System.Windows.Forms.Button();
        this.B_Cancel = new System.Windows.Forms.Button();
        this.B_Randomize = new System.Windows.Forms.Button();
        this.dgvCommon = new System.Windows.Forms.DataGridView();
        this.B_AddRow = new System.Windows.Forms.Button();
        this.B_DeleteRow = new System.Windows.Forms.Button();
        this.PNL_RandOptions = new System.Windows.Forms.Panel();
        this.B_Exclusions = new System.Windows.Forms.Button();
        this.CHK_BanOP = new System.Windows.Forms.CheckBox();
        this.CHK_BanBad = new System.Windows.Forms.CheckBox();
        ((System.ComponentModel.ISupportInitialize)(this.dgvCommon)).BeginInit();
        this.PNL_RandOptions.SuspendLayout();
        this.SuspendLayout();
        // 
        // B_Save
        // 
        this.B_Save.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.B_Save.Location = new System.Drawing.Point(597, 362);
        this.B_Save.Name = "B_Save";
        this.B_Save.Size = new System.Drawing.Size(75, 23);
        this.B_Save.TabIndex = 7;
        this.B_Save.Text = "Save";
        this.B_Save.UseVisualStyleBackColor = true;
        this.B_Save.Click += new System.EventHandler(this.B_Save_Click);
        // 
        // B_Cancel
        // 
        this.B_Cancel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.B_Cancel.Location = new System.Drawing.Point(516, 362);
        this.B_Cancel.Name = "B_Cancel";
        this.B_Cancel.Size = new System.Drawing.Size(75, 23);
        this.B_Cancel.TabIndex = 8;
        this.B_Cancel.Text = "Cancel";
        this.B_Cancel.UseVisualStyleBackColor = true;
        this.B_Cancel.Click += new System.EventHandler(this.B_Cancel_Click);
        // 
        // B_Randomize
        // 
        this.B_Randomize.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.B_Randomize.Location = new System.Drawing.Point(12, 362);
        this.B_Randomize.Name = "B_Randomize";
        this.B_Randomize.Size = new System.Drawing.Size(75, 23);
        this.B_Randomize.TabIndex = 9;
        this.B_Randomize.Text = "Randomize";
        this.B_Randomize.UseVisualStyleBackColor = true;
        this.B_Randomize.Click += new System.EventHandler(this.B_Randomize_Click);
        // 
        // dgvCommon
        // 
        this.dgvCommon.AllowUserToResizeColumns = false;
        this.dgvCommon.AllowUserToResizeRows = false;
        this.dgvCommon.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
                                                                       | System.Windows.Forms.AnchorStyles.Left) 
                                                                      | System.Windows.Forms.AnchorStyles.Right)));
        this.dgvCommon.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.dgvCommon.Location = new System.Drawing.Point(12, 12);
        this.dgvCommon.Name = "dgvCommon";
        this.dgvCommon.Size = new System.Drawing.Size(656, 300);
        this.dgvCommon.TabIndex = 10;
        // 
        // B_AddRow
        // 
        this.B_AddRow.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.B_AddRow.Location = new System.Drawing.Point(93, 362);
        this.B_AddRow.Name = "B_AddRow";
        this.B_AddRow.Size = new System.Drawing.Size(75, 23);
        this.B_AddRow.TabIndex = 11;
        this.B_AddRow.Text = "Add Row";
        this.B_AddRow.UseVisualStyleBackColor = true;
        this.B_AddRow.Click += new System.EventHandler(this.B_AddRow_Click);
        // 
        // B_DeleteRow
        // 
        this.B_DeleteRow.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.B_DeleteRow.Location = new System.Drawing.Point(174, 362);
        this.B_DeleteRow.Name = "B_DeleteRow";
        this.B_DeleteRow.Size = new System.Drawing.Size(75, 23);
        this.B_DeleteRow.TabIndex = 12;
        this.B_DeleteRow.Text = "Delete Row";
        this.B_DeleteRow.UseVisualStyleBackColor = true;
        this.B_DeleteRow.Click += new System.EventHandler(this.B_DeleteRow_Click);
        // 
        // PNL_RandOptions
        // 
        this.PNL_RandOptions.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.PNL_RandOptions.Controls.Add(this.B_Exclusions);
        this.PNL_RandOptions.Controls.Add(this.CHK_BanOP);
        this.PNL_RandOptions.Controls.Add(this.CHK_BanBad);
        this.PNL_RandOptions.Location = new System.Drawing.Point(12, 326);
        this.PNL_RandOptions.Name = "PNL_RandOptions";
        this.PNL_RandOptions.Size = new System.Drawing.Size(656, 27);
        this.PNL_RandOptions.TabIndex = 13;
        // 
        // CHK_BanBad
        // 
        this.CHK_BanBad.AutoSize = true;
        this.CHK_BanBad.Checked = true;
        this.CHK_BanBad.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_BanBad.Location = new System.Drawing.Point(3, 5);
        this.CHK_BanBad.Name = "CHK_BanBad";
        this.CHK_BanBad.Size = new System.Drawing.Size(98, 17);
        this.CHK_BanBad.TabIndex = 0;
        this.CHK_BanBad.Text = "Ban Bad Items";
        this.CHK_BanBad.UseVisualStyleBackColor = true;
        // 
        // CHK_BanOP
        // 
        this.CHK_BanOP.AutoSize = true;
        this.CHK_BanOP.Location = new System.Drawing.Point(116, 5);
        this.CHK_BanOP.Name = "CHK_BanOP";
        this.CHK_BanOP.Size = new System.Drawing.Size(94, 17);
        this.CHK_BanOP.TabIndex = 1;
        this.CHK_BanOP.Text = "Ban OP Items";
        this.CHK_BanOP.UseVisualStyleBackColor = true;
        // 
        // B_Exclusions
        // 
        this.B_Exclusions.Location = new System.Drawing.Point(224, 2);
        this.B_Exclusions.Name = "B_Exclusions";
        this.B_Exclusions.Size = new System.Drawing.Size(200, 23);
        this.B_Exclusions.TabIndex = 2;
        this.B_Exclusions.Text = "Excluded Items...";
        this.B_Exclusions.UseVisualStyleBackColor = true;
        this.B_Exclusions.Click += new System.EventHandler(this.B_Exclusions_Click);
        // 
        // PickupEditor7
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(680, 392);
        this.Controls.Add(this.PNL_RandOptions);
        this.Controls.Add(this.B_DeleteRow);
        this.Controls.Add(this.B_AddRow);
        this.Controls.Add(this.dgvCommon);
        this.Controls.Add(this.B_Randomize);
        this.Controls.Add(this.B_Cancel);
        this.Controls.Add(this.B_Save);
        this.MaximizeBox = false;
        this.MinimumSize = new System.Drawing.Size(600, 431);
        this.Name = "PickupEditor7";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Pickup Editor";
        ((System.ComponentModel.ISupportInitialize)(this.dgvCommon)).EndInit();
        this.PNL_RandOptions.ResumeLayout(false);
        this.PNL_RandOptions.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();

    }

    #endregion
    private System.Windows.Forms.Button B_Save;
    private System.Windows.Forms.Button B_Cancel;
    private System.Windows.Forms.Button B_Randomize;
    private System.Windows.Forms.DataGridView dgvCommon;
    private System.Windows.Forms.Button B_AddRow;
    private System.Windows.Forms.Button B_DeleteRow;
    private System.Windows.Forms.Panel PNL_RandOptions;
    private System.Windows.Forms.CheckBox CHK_BanBad;
    private System.Windows.Forms.CheckBox CHK_BanOP;
    private System.Windows.Forms.Button B_Exclusions;
}