namespace pk3DS.WinForms;

partial class PickupEditor6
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
        this.dgvCommon = new System.Windows.Forms.DataGridView();
        this.L_TM = new System.Windows.Forms.Label();
        this.dgvRare = new System.Windows.Forms.DataGridView();
        this.L_HM = new System.Windows.Forms.Label();
        this.label1 = new System.Windows.Forms.Label();
        this.label2 = new System.Windows.Forms.Label();
        this.B_Save = new System.Windows.Forms.Button();
        this.B_Cancel = new System.Windows.Forms.Button();
        this.B_Randomize = new System.Windows.Forms.Button();
        this.PNL_RandOptions = new System.Windows.Forms.Panel();
        this.B_Exclusions = new System.Windows.Forms.Button();
        this.CHK_BanOP = new System.Windows.Forms.CheckBox();
        this.CHK_BanBad = new System.Windows.Forms.CheckBox();
        ((System.ComponentModel.ISupportInitialize)(this.dgvCommon)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.dgvRare)).BeginInit();
        this.PNL_RandOptions.SuspendLayout();
        this.SuspendLayout();
        // 
        // dgvCommon
        // 
        this.dgvCommon.AllowUserToAddRows = false;
        this.dgvCommon.AllowUserToDeleteRows = false;
        this.dgvCommon.AllowUserToResizeColumns = false;
        this.dgvCommon.AllowUserToResizeRows = false;
        this.dgvCommon.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
                                                                      | System.Windows.Forms.AnchorStyles.Left)));
        this.dgvCommon.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.dgvCommon.Location = new System.Drawing.Point(9, 25);
        this.dgvCommon.Name = "dgvCommon";
        this.dgvCommon.Size = new System.Drawing.Size(240, 300);
        this.dgvCommon.TabIndex = 1;
        // 
        // L_TM
        // 
        this.L_TM.AutoSize = true;
        this.L_TM.Location = new System.Drawing.Point(9, 9);
        this.L_TM.Name = "L_TM";
        this.L_TM.Size = new System.Drawing.Size(97, 13);
        this.L_TM.TabIndex = 2;
        this.L_TM.Text = "Common (30%-4%):";
        // 
        // dgvRare
        // 
        this.dgvRare.AllowUserToAddRows = false;
        this.dgvRare.AllowUserToDeleteRows = false;
        this.dgvRare.AllowUserToResizeColumns = false;
        this.dgvRare.AllowUserToResizeRows = false;
        this.dgvRare.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
                                                                    | System.Windows.Forms.AnchorStyles.Left)));
        this.dgvRare.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.dgvRare.Location = new System.Drawing.Point(256, 25);
        this.dgvRare.Name = "dgvRare";
        this.dgvRare.Size = new System.Drawing.Size(240, 300);
        this.dgvRare.TabIndex = 3;
        // 
        // L_HM
        // 
        this.L_HM.AutoSize = true;
        this.L_HM.Location = new System.Drawing.Point(253, 9);
        this.L_HM.Name = "L_HM";
        this.L_HM.Size = new System.Drawing.Size(56, 13);
        this.L_HM.TabIndex = 4;
        this.L_HM.Text = "Rare (1%):";
        // 
        // label1
        // 
        this.label1.AutoSize = true;
        this.label1.Location = new System.Drawing.Point(112, 9);
        this.label1.Name = "label1";
        this.label1.Size = new System.Drawing.Size(100, 13);
        this.label1.TabIndex = 5;
        this.label1.Text = "(level-1)/10, take 9.";
        // 
        // label2
        // 
        this.label2.AutoSize = true;
        this.label2.Location = new System.Drawing.Point(315, 9);
        this.label2.Name = "label2";
        this.label2.Size = new System.Drawing.Size(100, 13);
        this.label2.TabIndex = 6;
        this.label2.Text = "(level-1)/10, take 2.";
        // 
        // B_Save
        // 
        this.B_Save.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.B_Save.Location = new System.Drawing.Point(421, 362);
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
        this.B_Cancel.Location = new System.Drawing.Point(340, 362);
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
        this.B_Randomize.Location = new System.Drawing.Point(9, 362);
        this.B_Randomize.Name = "B_Randomize";
        this.B_Randomize.Size = new System.Drawing.Size(75, 23);
        this.B_Randomize.TabIndex = 9;
        this.B_Randomize.Text = "Randomize";
        this.B_Randomize.UseVisualStyleBackColor = true;
        this.B_Randomize.Click += new System.EventHandler(this.B_Randomize_Click);
        // 
        // PNL_RandOptions
        // 
        this.PNL_RandOptions.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
        this.PNL_RandOptions.Controls.Add(this.B_Exclusions);
        this.PNL_RandOptions.Controls.Add(this.CHK_BanOP);
        this.PNL_RandOptions.Controls.Add(this.CHK_BanBad);
        this.PNL_RandOptions.Location = new System.Drawing.Point(9, 329);
        this.PNL_RandOptions.Name = "PNL_RandOptions";
        this.PNL_RandOptions.Size = new System.Drawing.Size(487, 27);
        this.PNL_RandOptions.TabIndex = 10;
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
        this.CHK_BanOP.Location = new System.Drawing.Point(112, 5);
        this.CHK_BanOP.Name = "CHK_BanOP";
        this.CHK_BanOP.Size = new System.Drawing.Size(94, 17);
        this.CHK_BanOP.TabIndex = 1;
        this.CHK_BanOP.Text = "Ban OP Items";
        this.CHK_BanOP.UseVisualStyleBackColor = true;
        // 
        // B_Exclusions
        // 
        this.B_Exclusions.Location = new System.Drawing.Point(220, 2);
        this.B_Exclusions.Name = "B_Exclusions";
        this.B_Exclusions.Size = new System.Drawing.Size(200, 23);
        this.B_Exclusions.TabIndex = 2;
        this.B_Exclusions.Text = "Excluded Items...";
        this.B_Exclusions.UseVisualStyleBackColor = true;
        this.B_Exclusions.Click += new System.EventHandler(this.B_Exclusions_Click);
        // 
        // Pickup
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(504, 392);
        this.Controls.Add(this.PNL_RandOptions);
        this.Controls.Add(this.B_Randomize);
        this.Controls.Add(this.B_Cancel);
        this.Controls.Add(this.B_Save);
        this.Controls.Add(this.label2);
        this.Controls.Add(this.label1);
        this.Controls.Add(this.L_HM);
        this.Controls.Add(this.dgvRare);
        this.Controls.Add(this.L_TM);
        this.Controls.Add(this.dgvCommon);
        this.MaximizeBox = false;
        this.MaximumSize = new System.Drawing.Size(520, 700);
        this.MinimumSize = new System.Drawing.Size(520, 431);
        this.Name = "PickupEditor6";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Pickup Editor";
        ((System.ComponentModel.ISupportInitialize)(this.dgvCommon)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.dgvRare)).EndInit();
        this.PNL_RandOptions.ResumeLayout(false);
        this.PNL_RandOptions.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();

    }

    #endregion

    private System.Windows.Forms.DataGridView dgvCommon;
    private System.Windows.Forms.Label L_TM;
    private System.Windows.Forms.DataGridView dgvRare;
    private System.Windows.Forms.Label L_HM;
    private System.Windows.Forms.Label label1;
    private System.Windows.Forms.Label label2;
    private System.Windows.Forms.Button B_Save;
    private System.Windows.Forms.Button B_Cancel;
    private System.Windows.Forms.Button B_Randomize;
    private System.Windows.Forms.Panel PNL_RandOptions;
    private System.Windows.Forms.CheckBox CHK_BanBad;
    private System.Windows.Forms.CheckBox CHK_BanOP;
    private System.Windows.Forms.Button B_Exclusions;
}