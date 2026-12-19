namespace pk3DS.WinForms;

partial class RSTE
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
        this.components = new System.ComponentModel.Container();
        this.CB_TrainerID = new System.Windows.Forms.ComboBox();
        this.L_Team = new System.Windows.Forms.Label();
        this.PB_Team1 = new System.Windows.Forms.PictureBox();
        this.PB_Team2 = new System.Windows.Forms.PictureBox();
        this.PB_Team3 = new System.Windows.Forms.PictureBox();
        this.PB_Team4 = new System.Windows.Forms.PictureBox();
        this.PB_Team5 = new System.Windows.Forms.PictureBox();
        this.PB_Team6 = new System.Windows.Forms.PictureBox();
        this.mnuVSD = new System.Windows.Forms.ContextMenuStrip(this.components);
        this.mnuView = new System.Windows.Forms.ToolStripMenuItem();
        this.mnuSet = new System.Windows.Forms.ToolStripMenuItem();
        this.mnuDelete = new System.Windows.Forms.ToolStripMenuItem();
        this.TC_trpoke = new System.Windows.Forms.TabControl();
        this.Tab_Main = new System.Windows.Forms.TabPage();
        this.L_Species = new System.Windows.Forms.Label();
        this.CB_Species = new System.Windows.Forms.ComboBox();
        this.L_Forme = new System.Windows.Forms.Label();
        this.CB_Forme = new System.Windows.Forms.ComboBox();
        this.L_Level = new System.Windows.Forms.Label();
        this.NUD_Level = new System.Windows.Forms.NumericUpDown();
        this.L_Ability = new System.Windows.Forms.Label();
        this.CB_Ability = new System.Windows.Forms.ComboBox();
        this.L_Item = new System.Windows.Forms.Label();
        this.CB_Item = new System.Windows.Forms.ComboBox();
        this.L_ItemDisabledNote = new System.Windows.Forms.Label();
        this.L_IVs = new System.Windows.Forms.Label();
        this.NUD_IVs = new System.Windows.Forms.NumericUpDown();
        this.L_Gender = new System.Windows.Forms.Label();
        this.CB_Gender = new System.Windows.Forms.ComboBox();
        this.Tab_Moves = new System.Windows.Forms.TabPage();
        this.B_Clear = new System.Windows.Forms.Button();
        this.B_CurrentAttack = new System.Windows.Forms.Button();
        this.B_HighAttack = new System.Windows.Forms.Button();
        this.GB_Moves = new System.Windows.Forms.GroupBox();
        this.CB_Move1 = new System.Windows.Forms.ComboBox();
        this.CB_Move2 = new System.Windows.Forms.ComboBox();
        this.CB_Move3 = new System.Windows.Forms.ComboBox();
        this.CB_Move4 = new System.Windows.Forms.ComboBox();
        this.L_MovesDisabledNote = new System.Windows.Forms.Label();
        this.TC_trdata = new System.Windows.Forms.TabControl();
        this.Tab_Trainer = new System.Windows.Forms.TabPage();
        this.L_Trainer_Class = new System.Windows.Forms.Label();
        this.CB_Trainer_Class = new System.Windows.Forms.ComboBox();
        this.L_Battle_Type = new System.Windows.Forms.Label();
        this.CB_Battle_Type = new System.Windows.Forms.ComboBox();
        this.L_AI = new System.Windows.Forms.Label();
        this.CB_AI = new System.Windows.Forms.ComboBox();
        this.L_Money = new System.Windows.Forms.Label();
        this.CB_Money = new System.Windows.Forms.ComboBox();
        this.L_TPrize = new System.Windows.Forms.Label();
        this.CB_Prize = new System.Windows.Forms.ComboBox();
        this.L_Item_1 = new System.Windows.Forms.Label();
        this.CB_Item_1 = new System.Windows.Forms.ComboBox();
        this.L_Item_2 = new System.Windows.Forms.Label();
        this.CB_Item_2 = new System.Windows.Forms.ComboBox();
        this.L_Item_3 = new System.Windows.Forms.Label();
        this.CB_Item_3 = new System.Windows.Forms.ComboBox();
        this.L_Item_4 = new System.Windows.Forms.Label();
        this.CB_Item_4 = new System.Windows.Forms.ComboBox();
        this.GB_Flags = new System.Windows.Forms.GroupBox();
        this.checkBox_Moves = new System.Windows.Forms.CheckBox();
        this.checkBox_Item = new System.Windows.Forms.CheckBox();
        this.checkBox_Healer = new System.Windows.Forms.CheckBox();
        this.CHK_ProtectTrainer = new System.Windows.Forms.CheckBox();
        this.B_ProtectedList = new System.Windows.Forms.Button();
        this.Tab_Rand = new System.Windows.Forms.TabPage();
        this.B_Randomize = new System.Windows.Forms.Button();
        this.B_Dump = new System.Windows.Forms.Button();
        this.TC_rand = new System.Windows.Forms.TabControl();
        this.Tab_PKM1 = new System.Windows.Forms.TabPage();
        this.CHK_G1 = new System.Windows.Forms.CheckBox();
        this.CHK_G2 = new System.Windows.Forms.CheckBox();
        this.CHK_G3 = new System.Windows.Forms.CheckBox();
        this.CHK_G4 = new System.Windows.Forms.CheckBox();
        this.CHK_G5 = new System.Windows.Forms.CheckBox();
        this.CHK_G6 = new System.Windows.Forms.CheckBox();
        this.CHK_L = new System.Windows.Forms.CheckBox();
        this.CHK_E = new System.Windows.Forms.CheckBox();
        this.CHK_RandomPKM = new System.Windows.Forms.CheckBox();
        this.CHK_BST = new System.Windows.Forms.CheckBox();
        this.CHK_Level = new System.Windows.Forms.CheckBox();
        this.NUD_LevelBoost = new System.Windows.Forms.NumericUpDown();
        this.Tab_PKM2 = new System.Windows.Forms.TabPage();
        this.L_Moves = new System.Windows.Forms.Label();
        this.CB_Moves = new System.Windows.Forms.ComboBox();
        this.CHK_ForceHighPower = new System.Windows.Forms.CheckBox();
        this.NUD_ForceHighPower = new System.Windows.Forms.NumericUpDown();
        this.CHK_Damage = new System.Windows.Forms.CheckBox();
        this.NUD_Damage = new System.Windows.Forms.NumericUpDown();
        this.CHK_STAB = new System.Windows.Forms.CheckBox();
        this.NUD_STAB = new System.Windows.Forms.NumericUpDown();
        this.CHK_NoFixedDamage = new System.Windows.Forms.CheckBox();
        this.CHK_RandomAbilities = new System.Windows.Forms.CheckBox();
        this.CHK_MaxDiffPKM = new System.Windows.Forms.CheckBox();
        this.CHK_MaxAI = new System.Windows.Forms.CheckBox();
        this.Tab_Trainer1 = new System.Windows.Forms.TabPage();
        this.CHK_RandomClass = new System.Windows.Forms.CheckBox();
        this.CHK_IgnoreSpecialClass = new System.Windows.Forms.CheckBox();
        this.CHK_OnlySingles = new System.Windows.Forms.CheckBox();
        this.CHK_TypeTheme = new System.Windows.Forms.CheckBox();
        this.CHK_GymTrainers = new System.Windows.Forms.CheckBox();
        this.CHK_GymE4Only = new System.Windows.Forms.CheckBox();
        this.CHK_RandomMegaForm = new System.Windows.Forms.CheckBox();
        this.CHK_StoryMEvos = new System.Windows.Forms.CheckBox();
        this.L_MinPKM = new System.Windows.Forms.Label();
        this.NUD_RMin = new System.Windows.Forms.NumericUpDown();
        this.L_MaxPKM = new System.Windows.Forms.Label();
        this.NUD_RMax = new System.Windows.Forms.NumericUpDown();
        this.CHK_RandomGift = new System.Windows.Forms.CheckBox();
        this.NUD_GiftPercent = new System.Windows.Forms.NumericUpDown();
        this.L_GiftPct = new System.Windows.Forms.Label();
        this.CHK_RivalCarriesStarter = new System.Windows.Forms.CheckBox();
        this.Tab_Rules = new System.Windows.Forms.TabPage();
        this.L_AddPKM = new System.Windows.Forms.Label();
        this.L_AddBoss = new System.Windows.Forms.Label();
        this.NUD_AddBoss = new System.Windows.Forms.NumericUpDown();
        this.L_AddImp = new System.Windows.Forms.Label();
        this.NUD_AddImportant = new System.Windows.Forms.NumericUpDown();
        this.L_AddReg = new System.Windows.Forms.Label();
        this.NUD_AddRegular = new System.Windows.Forms.NumericUpDown();
        this.CHK_NoEarlyWG = new System.Windows.Forms.CheckBox();
        this.NUD_EarlyWGLevel = new System.Windows.Forms.NumericUpDown();
        this.CHK_AvoidDuplicates = new System.Windows.Forms.CheckBox();
        this.CHK_DiverseTypes = new System.Windows.Forms.CheckBox();
        this.CHK_NoPrematureEvos = new System.Windows.Forms.CheckBox();
        this.L_E4Unique = new System.Windows.Forms.Label();
        this.NUD_E4Unique = new System.Windows.Forms.NumericUpDown();
        this.L_EvoMode = new System.Windows.Forms.Label();
        this.CB_EvoMode = new System.Windows.Forms.ComboBox();
        this.NUD_ForceFullyEvolved = new System.Windows.Forms.NumericUpDown();
        this.Tab_Items = new System.Windows.Forms.TabPage();
        this.L_HeldItemMode = new System.Windows.Forms.Label();
        this.CB_HeldItemMode = new System.Windows.Forms.ComboBox();
        this.L_ItemTiers = new System.Windows.Forms.Label();
        this.CHK_ItemsBoss = new System.Windows.Forms.CheckBox();
        this.CHK_ItemsImportant = new System.Windows.Forms.CheckBox();
        this.CHK_ItemsRegular = new System.Windows.Forms.CheckBox();
        this.CHK_ItemsConsumable = new System.Windows.Forms.CheckBox();
        this.CHK_ItemsHighestOnly = new System.Windows.Forms.CheckBox();
        this.Tab_Protect = new System.Windows.Forms.TabPage();
        this.CHK_ProtectEnabled = new System.Windows.Forms.CheckBox();
        this.B_ConfigProtected = new System.Windows.Forms.Button();
        this.CHK_ProtSpecies = new System.Windows.Forms.CheckBox();
        this.CHK_ProtMoves = new System.Windows.Forms.CheckBox();
        this.CHK_ProtItems = new System.Windows.Forms.CheckBox();
        this.CHK_ProtLevels = new System.Windows.Forms.CheckBox();
        this.CHK_ProtTeamSize = new System.Windows.Forms.CheckBox();
        this.CHK_ProtOther = new System.Windows.Forms.CheckBox();
        this.L_ProtectNote = new System.Windows.Forms.Label();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team1)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team2)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team3)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team4)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team5)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team6)).BeginInit();
        this.mnuVSD.SuspendLayout();
        this.TC_trpoke.SuspendLayout();
        this.Tab_Main.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_Level)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_IVs)).BeginInit();
        this.Tab_Moves.SuspendLayout();
        this.GB_Moves.SuspendLayout();
        this.TC_trdata.SuspendLayout();
        this.Tab_Trainer.SuspendLayout();
        this.GB_Flags.SuspendLayout();
        this.Tab_Rand.SuspendLayout();
        this.TC_rand.SuspendLayout();
        this.Tab_PKM1.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_LevelBoost)).BeginInit();
        this.Tab_PKM2.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_ForceHighPower)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_Damage)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_STAB)).BeginInit();
        this.Tab_Trainer1.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_RMin)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_RMax)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_GiftPercent)).BeginInit();
        this.Tab_Rules.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddBoss)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddImportant)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddRegular)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_EarlyWGLevel)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_E4Unique)).BeginInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_ForceFullyEvolved)).BeginInit();
        this.Tab_Items.SuspendLayout();
        this.Tab_Protect.SuspendLayout();
        this.SuspendLayout();
        // 
        // CB_TrainerID
        // 
        this.CB_TrainerID.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
        this.CB_TrainerID.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_TrainerID.DropDownWidth = 200;
        this.CB_TrainerID.FormattingEnabled = true;
        this.CB_TrainerID.Location = new System.Drawing.Point(446, 6);
        this.CB_TrainerID.MaxDropDownItems = 12;
        this.CB_TrainerID.Name = "CB_TrainerID";
        this.CB_TrainerID.Size = new System.Drawing.Size(198, 21);
        this.CB_TrainerID.TabIndex = 64;
        this.CB_TrainerID.SelectedIndexChanged += new System.EventHandler(this.ChangeTrainerIndex);
        // 
        // L_Team
        // 
        this.L_Team.Location = new System.Drawing.Point(6, 298);
        this.L_Team.Name = "L_Team";
        this.L_Team.Size = new System.Drawing.Size(42, 16);
        this.L_Team.TabIndex = 445;
        this.L_Team.Text = "Team:";
        this.L_Team.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // PB_Team1
        // 
        this.PB_Team1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team1.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team1.ContextMenuStrip = this.mnuVSD;
        this.PB_Team1.Location = new System.Drawing.Point(54, 272);
        this.PB_Team1.Name = "PB_Team1";
        this.PB_Team1.Size = new System.Drawing.Size(92, 66);
        this.PB_Team1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team1.TabIndex = 444;
        this.PB_Team1.TabStop = false;
        this.PB_Team1.Click += new System.EventHandler(this.ClickSlot);
        // 
        // PB_Team2
        // 
        this.PB_Team2.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team2.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team2.ContextMenuStrip = this.mnuVSD;
        this.PB_Team2.Location = new System.Drawing.Point(154, 272);
        this.PB_Team2.Name = "PB_Team2";
        this.PB_Team2.Size = new System.Drawing.Size(92, 66);
        this.PB_Team2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team2.TabIndex = 443;
        this.PB_Team2.TabStop = false;
        this.PB_Team2.Click += new System.EventHandler(this.ClickSlot);
        // 
        // PB_Team3
        // 
        this.PB_Team3.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team3.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team3.ContextMenuStrip = this.mnuVSD;
        this.PB_Team3.Location = new System.Drawing.Point(254, 272);
        this.PB_Team3.Name = "PB_Team3";
        this.PB_Team3.Size = new System.Drawing.Size(92, 66);
        this.PB_Team3.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team3.TabIndex = 442;
        this.PB_Team3.TabStop = false;
        this.PB_Team3.Click += new System.EventHandler(this.ClickSlot);
        // 
        // PB_Team4
        // 
        this.PB_Team4.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team4.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team4.ContextMenuStrip = this.mnuVSD;
        this.PB_Team4.Location = new System.Drawing.Point(354, 272);
        this.PB_Team4.Name = "PB_Team4";
        this.PB_Team4.Size = new System.Drawing.Size(92, 66);
        this.PB_Team4.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team4.TabIndex = 441;
        this.PB_Team4.TabStop = false;
        this.PB_Team4.Click += new System.EventHandler(this.ClickSlot);
        // 
        // PB_Team5
        // 
        this.PB_Team5.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team5.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team5.ContextMenuStrip = this.mnuVSD;
        this.PB_Team5.Location = new System.Drawing.Point(454, 272);
        this.PB_Team5.Name = "PB_Team5";
        this.PB_Team5.Size = new System.Drawing.Size(92, 66);
        this.PB_Team5.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team5.TabIndex = 440;
        this.PB_Team5.TabStop = false;
        this.PB_Team5.Click += new System.EventHandler(this.ClickSlot);
        // 
        // PB_Team6
        // 
        this.PB_Team6.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
        this.PB_Team6.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
        this.PB_Team6.ContextMenuStrip = this.mnuVSD;
        this.PB_Team6.Location = new System.Drawing.Point(554, 272);
        this.PB_Team6.Name = "PB_Team6";
        this.PB_Team6.Size = new System.Drawing.Size(92, 66);
        this.PB_Team6.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
        this.PB_Team6.TabIndex = 439;
        this.PB_Team6.TabStop = false;
        this.PB_Team6.Click += new System.EventHandler(this.ClickSlot);
        // 
        // mnuVSD
        // 
        this.mnuVSD.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.mnuView,
            this.mnuSet,
            this.mnuDelete});
        this.mnuVSD.Name = "mnuVSD";
        this.mnuVSD.Size = new System.Drawing.Size(180, 70);
        // 
        // mnuView
        // 
        this.mnuView.Name = "mnuView";
        this.mnuView.Size = new System.Drawing.Size(179, 22);
        this.mnuView.Text = "View";
        this.mnuView.Click += new System.EventHandler(this.ClickView);
        // 
        // mnuSet
        // 
        this.mnuSet.Name = "mnuSet";
        this.mnuSet.Size = new System.Drawing.Size(179, 22);
        this.mnuSet.Text = "Set (Add / Overwrite)";
        this.mnuSet.Click += new System.EventHandler(this.ClickSet);
        // 
        // mnuDelete
        // 
        this.mnuDelete.Name = "mnuDelete";
        this.mnuDelete.Size = new System.Drawing.Size(179, 22);
        this.mnuDelete.Text = "Delete";
        this.mnuDelete.Click += new System.EventHandler(this.ClickDelete);
        // 
        // TC_trpoke
        // 
        this.TC_trpoke.Controls.Add(this.Tab_Main);
        this.TC_trpoke.Controls.Add(this.Tab_Moves);
        this.TC_trpoke.Location = new System.Drawing.Point(12, 12);
        this.TC_trpoke.Name = "TC_trpoke";
        this.TC_trpoke.SelectedIndex = 0;
        this.TC_trpoke.Size = new System.Drawing.Size(232, 250);
        this.TC_trpoke.TabIndex = 448;
        // 
        // Tab_Main
        // 
        this.Tab_Main.Controls.Add(this.CB_Gender);
        this.Tab_Main.Controls.Add(this.L_Gender);
        this.Tab_Main.Controls.Add(this.NUD_IVs);
        this.Tab_Main.Controls.Add(this.L_IVs);
        this.Tab_Main.Controls.Add(this.L_ItemDisabledNote);
        this.Tab_Main.Controls.Add(this.CB_Item);
        this.Tab_Main.Controls.Add(this.L_Item);
        this.Tab_Main.Controls.Add(this.CB_Ability);
        this.Tab_Main.Controls.Add(this.L_Ability);
        this.Tab_Main.Controls.Add(this.NUD_Level);
        this.Tab_Main.Controls.Add(this.L_Level);
        this.Tab_Main.Controls.Add(this.CB_Forme);
        this.Tab_Main.Controls.Add(this.L_Forme);
        this.Tab_Main.Controls.Add(this.CB_Species);
        this.Tab_Main.Controls.Add(this.L_Species);
        this.Tab_Main.Location = new System.Drawing.Point(4, 22);
        this.Tab_Main.Name = "Tab_Main";
        this.Tab_Main.Padding = new System.Windows.Forms.Padding(3);
        this.Tab_Main.Size = new System.Drawing.Size(224, 224);
        this.Tab_Main.TabIndex = 0;
        this.Tab_Main.Text = "Main";
        this.Tab_Main.UseVisualStyleBackColor = true;
        // 
        // L_Species
        // 
        this.L_Species.Location = new System.Drawing.Point(2, 12);
        this.L_Species.Name = "L_Species";
        this.L_Species.Size = new System.Drawing.Size(66, 21);
        this.L_Species.TabIndex = 0;
        this.L_Species.Text = "Species:";
        this.L_Species.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Species
        // 
        this.CB_Species.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Species.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Species.FormattingEnabled = true;
        this.CB_Species.Location = new System.Drawing.Point(72, 12);
        this.CB_Species.Name = "CB_Species";
        this.CB_Species.Size = new System.Drawing.Size(140, 21);
        this.CB_Species.TabIndex = 1;
        this.CB_Species.SelectedIndexChanged += new System.EventHandler(this.RefreshSpeciesAbility);
        // 
        // L_Forme
        // 
        this.L_Forme.Location = new System.Drawing.Point(2, 36);
        this.L_Forme.Name = "L_Forme";
        this.L_Forme.Size = new System.Drawing.Size(66, 21);
        this.L_Forme.TabIndex = 2;
        this.L_Forme.Text = "Form:";
        this.L_Forme.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Forme
        // 
        this.CB_Forme.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Forme.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Forme.FormattingEnabled = true;
        this.CB_Forme.Location = new System.Drawing.Point(72, 36);
        this.CB_Forme.Name = "CB_Forme";
        this.CB_Forme.Size = new System.Drawing.Size(140, 21);
        this.CB_Forme.TabIndex = 3;
        this.CB_Forme.SelectedIndexChanged += new System.EventHandler(this.RefreshFormAbility);
        // 
        // L_Level
        // 
        this.L_Level.Location = new System.Drawing.Point(2, 60);
        this.L_Level.Name = "L_Level";
        this.L_Level.Size = new System.Drawing.Size(66, 20);
        this.L_Level.TabIndex = 4;
        this.L_Level.Text = "Level:";
        this.L_Level.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // NUD_Level
        // 
        this.NUD_Level.Location = new System.Drawing.Point(72, 60);
        this.NUD_Level.Name = "NUD_Level";
        this.NUD_Level.Size = new System.Drawing.Size(58, 20);
        this.NUD_Level.TabIndex = 5;
        this.NUD_Level.ValueChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // L_Ability
        // 
        this.L_Ability.Location = new System.Drawing.Point(2, 84);
        this.L_Ability.Name = "L_Ability";
        this.L_Ability.Size = new System.Drawing.Size(66, 21);
        this.L_Ability.TabIndex = 6;
        this.L_Ability.Text = "Ability:";
        this.L_Ability.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Ability
        // 
        this.CB_Ability.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Ability.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Ability.FormattingEnabled = true;
        this.CB_Ability.Location = new System.Drawing.Point(72, 84);
        this.CB_Ability.Name = "CB_Ability";
        this.CB_Ability.Size = new System.Drawing.Size(140, 21);
        this.CB_Ability.TabIndex = 7;
        this.CB_Ability.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // L_Item
        // 
        this.L_Item.Location = new System.Drawing.Point(2, 108);
        this.L_Item.Name = "L_Item";
        this.L_Item.Size = new System.Drawing.Size(66, 21);
        this.L_Item.TabIndex = 8;
        this.L_Item.Text = "Held Item:";
        this.L_Item.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Item
        // 
        this.CB_Item.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Item.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Item.FormattingEnabled = true;
        this.CB_Item.Location = new System.Drawing.Point(72, 108);
        this.CB_Item.Name = "CB_Item";
        this.CB_Item.Size = new System.Drawing.Size(140, 21);
        this.CB_Item.TabIndex = 9;
        this.CB_Item.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // L_ItemDisabledNote
        // 
        this.L_ItemDisabledNote.ForeColor = System.Drawing.SystemColors.GrayText;
        this.L_ItemDisabledNote.Location = new System.Drawing.Point(72, 131);
        this.L_ItemDisabledNote.Name = "L_ItemDisabledNote";
        this.L_ItemDisabledNote.Size = new System.Drawing.Size(146, 15);
        this.L_ItemDisabledNote.TabIndex = 10;
        this.L_ItemDisabledNote.Text = "Enable 'Items' in Trainer tab";
        this.L_ItemDisabledNote.Visible = false;
        // 
        // L_IVs
        // 
        this.L_IVs.Location = new System.Drawing.Point(2, 152);
        this.L_IVs.Name = "L_IVs";
        this.L_IVs.Size = new System.Drawing.Size(66, 20);
        this.L_IVs.TabIndex = 11;
        this.L_IVs.Text = "IVs (0-255):";
        this.L_IVs.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // NUD_IVs
        // 
        this.NUD_IVs.Location = new System.Drawing.Point(72, 152);
        this.NUD_IVs.Maximum = new decimal(new int[] {
            255,
            0,
            0,
            0});
        this.NUD_IVs.Name = "NUD_IVs";
        this.NUD_IVs.Size = new System.Drawing.Size(58, 20);
        this.NUD_IVs.TabIndex = 12;
        this.NUD_IVs.ValueChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // L_Gender
        // 
        this.L_Gender.Location = new System.Drawing.Point(2, 178);
        this.L_Gender.Name = "L_Gender";
        this.L_Gender.Size = new System.Drawing.Size(66, 21);
        this.L_Gender.TabIndex = 13;
        this.L_Gender.Text = "Gender:";
        this.L_Gender.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Gender
        // 
        this.CB_Gender.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.CB_Gender.FormattingEnabled = true;
        this.CB_Gender.Location = new System.Drawing.Point(72, 178);
        this.CB_Gender.Name = "CB_Gender";
        this.CB_Gender.Size = new System.Drawing.Size(140, 21);
        this.CB_Gender.TabIndex = 14;
        this.CB_Gender.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // Tab_Moves
        // 
        this.Tab_Moves.Controls.Add(this.L_MovesDisabledNote);
        this.Tab_Moves.Controls.Add(this.B_Clear);
        this.Tab_Moves.Controls.Add(this.B_CurrentAttack);
        this.Tab_Moves.Controls.Add(this.B_HighAttack);
        this.Tab_Moves.Controls.Add(this.GB_Moves);
        this.Tab_Moves.Location = new System.Drawing.Point(4, 22);
        this.Tab_Moves.Name = "Tab_Moves";
        this.Tab_Moves.Padding = new System.Windows.Forms.Padding(3);
        this.Tab_Moves.Size = new System.Drawing.Size(224, 224);
        this.Tab_Moves.TabIndex = 1;
        this.Tab_Moves.Text = "Moves";
        this.Tab_Moves.UseVisualStyleBackColor = true;
        // 
        // B_Clear
        // 
        this.B_Clear.Location = new System.Drawing.Point(74, 4);
        this.B_Clear.Name = "B_Clear";
        this.B_Clear.Size = new System.Drawing.Size(75, 23);
        this.B_Clear.TabIndex = 0;
        this.B_Clear.Text = "Clear";
        this.B_Clear.UseVisualStyleBackColor = true;
        this.B_Clear.Click += new System.EventHandler(this.B_Clear_Click);
        // 
        // B_CurrentAttack
        // 
        this.B_CurrentAttack.Location = new System.Drawing.Point(16, 29);
        this.B_CurrentAttack.Name = "B_CurrentAttack";
        this.B_CurrentAttack.Size = new System.Drawing.Size(93, 38);
        this.B_CurrentAttack.TabIndex = 1;
        this.B_CurrentAttack.Text = "Current Level Levelup Moves";
        this.B_CurrentAttack.UseVisualStyleBackColor = true;
        this.B_CurrentAttack.Click += new System.EventHandler(this.B_CurrentAttack_Click);
        // 
        // B_HighAttack
        // 
        this.B_HighAttack.Location = new System.Drawing.Point(115, 29);
        this.B_HighAttack.Name = "B_HighAttack";
        this.B_HighAttack.Size = new System.Drawing.Size(93, 38);
        this.B_HighAttack.TabIndex = 2;
        this.B_HighAttack.Text = "High Attacking Levelup Moves";
        this.B_HighAttack.UseVisualStyleBackColor = true;
        this.B_HighAttack.Click += new System.EventHandler(this.B_HighAttack_Click);
        // 
        // GB_Moves
        // 
        this.GB_Moves.Controls.Add(this.CB_Move1);
        this.GB_Moves.Controls.Add(this.CB_Move2);
        this.GB_Moves.Controls.Add(this.CB_Move3);
        this.GB_Moves.Controls.Add(this.CB_Move4);
        this.GB_Moves.Location = new System.Drawing.Point(22, 70);
        this.GB_Moves.Name = "GB_Moves";
        this.GB_Moves.Size = new System.Drawing.Size(181, 114);
        this.GB_Moves.TabIndex = 3;
        this.GB_Moves.TabStop = false;
        this.GB_Moves.Text = "Moves";
        // 
        // CB_Move1
        // 
        this.CB_Move1.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Move1.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Move1.FormattingEnabled = true;
        this.CB_Move1.Location = new System.Drawing.Point(16, 17);
        this.CB_Move1.Name = "CB_Move1";
        this.CB_Move1.Size = new System.Drawing.Size(149, 21);
        this.CB_Move1.TabIndex = 0;
        this.CB_Move1.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // CB_Move2
        // 
        this.CB_Move2.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Move2.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Move2.FormattingEnabled = true;
        this.CB_Move2.Location = new System.Drawing.Point(16, 40);
        this.CB_Move2.Name = "CB_Move2";
        this.CB_Move2.Size = new System.Drawing.Size(149, 21);
        this.CB_Move2.TabIndex = 1;
        this.CB_Move2.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // CB_Move3
        // 
        this.CB_Move3.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Move3.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Move3.FormattingEnabled = true;
        this.CB_Move3.Location = new System.Drawing.Point(16, 63);
        this.CB_Move3.Name = "CB_Move3";
        this.CB_Move3.Size = new System.Drawing.Size(149, 21);
        this.CB_Move3.TabIndex = 2;
        this.CB_Move3.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // CB_Move4
        // 
        this.CB_Move4.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Move4.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Move4.FormattingEnabled = true;
        this.CB_Move4.Location = new System.Drawing.Point(16, 86);
        this.CB_Move4.Name = "CB_Move4";
        this.CB_Move4.Size = new System.Drawing.Size(149, 21);
        this.CB_Move4.TabIndex = 3;
        this.CB_Move4.SelectedIndexChanged += new System.EventHandler(this.OnPokemonFieldChanged);
        // 
        // L_MovesDisabledNote
        // 
        this.L_MovesDisabledNote.ForeColor = System.Drawing.SystemColors.GrayText;
        this.L_MovesDisabledNote.Location = new System.Drawing.Point(12, 189);
        this.L_MovesDisabledNote.Name = "L_MovesDisabledNote";
        this.L_MovesDisabledNote.Size = new System.Drawing.Size(200, 28);
        this.L_MovesDisabledNote.TabIndex = 4;
        this.L_MovesDisabledNote.Text = "Enable 'Moves' in the Trainer tab to edit custom moves.";
        this.L_MovesDisabledNote.TextAlign = System.Drawing.ContentAlignment.TopCenter;
        this.L_MovesDisabledNote.Visible = false;
        // 
        // TC_trdata
        // 
        this.TC_trdata.Controls.Add(this.Tab_Trainer);
        this.TC_trdata.Controls.Add(this.Tab_Rand);
        this.TC_trdata.Location = new System.Drawing.Point(252, 12);
        this.TC_trdata.Name = "TC_trdata";
        this.TC_trdata.SelectedIndex = 0;
        this.TC_trdata.Size = new System.Drawing.Size(392, 250);
        this.TC_trdata.TabIndex = 450;
        // 
        // Tab_Trainer
        // 
        this.Tab_Trainer.Controls.Add(this.B_ProtectedList);
        this.Tab_Trainer.Controls.Add(this.CHK_ProtectTrainer);
        this.Tab_Trainer.Controls.Add(this.GB_Flags);
        this.Tab_Trainer.Controls.Add(this.CB_Item_4);
        this.Tab_Trainer.Controls.Add(this.L_Item_4);
        this.Tab_Trainer.Controls.Add(this.CB_Item_3);
        this.Tab_Trainer.Controls.Add(this.L_Item_3);
        this.Tab_Trainer.Controls.Add(this.CB_Item_2);
        this.Tab_Trainer.Controls.Add(this.L_Item_2);
        this.Tab_Trainer.Controls.Add(this.CB_Item_1);
        this.Tab_Trainer.Controls.Add(this.L_Item_1);
        this.Tab_Trainer.Controls.Add(this.CB_Prize);
        this.Tab_Trainer.Controls.Add(this.L_TPrize);
        this.Tab_Trainer.Controls.Add(this.CB_Money);
        this.Tab_Trainer.Controls.Add(this.L_Money);
        this.Tab_Trainer.Controls.Add(this.CB_AI);
        this.Tab_Trainer.Controls.Add(this.L_AI);
        this.Tab_Trainer.Controls.Add(this.CB_Battle_Type);
        this.Tab_Trainer.Controls.Add(this.L_Battle_Type);
        this.Tab_Trainer.Controls.Add(this.CB_Trainer_Class);
        this.Tab_Trainer.Controls.Add(this.L_Trainer_Class);
        this.Tab_Trainer.Location = new System.Drawing.Point(4, 22);
        this.Tab_Trainer.Name = "Tab_Trainer";
        this.Tab_Trainer.Padding = new System.Windows.Forms.Padding(3);
        this.Tab_Trainer.Size = new System.Drawing.Size(384, 224);
        this.Tab_Trainer.TabIndex = 0;
        this.Tab_Trainer.Text = "Trainer";
        this.Tab_Trainer.UseVisualStyleBackColor = true;
        // 
        // L_Trainer_Class
        // 
        this.L_Trainer_Class.Location = new System.Drawing.Point(6, 10);
        this.L_Trainer_Class.Name = "L_Trainer_Class";
        this.L_Trainer_Class.Size = new System.Drawing.Size(76, 21);
        this.L_Trainer_Class.TabIndex = 0;
        this.L_Trainer_Class.Text = "Trainer Class:";
        this.L_Trainer_Class.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Trainer_Class
        // 
        this.CB_Trainer_Class.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
        this.CB_Trainer_Class.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Trainer_Class.DropDownWidth = 180;
        this.CB_Trainer_Class.FormattingEnabled = true;
        this.CB_Trainer_Class.Location = new System.Drawing.Point(86, 10);
        this.CB_Trainer_Class.Name = "CB_Trainer_Class";
        this.CB_Trainer_Class.Size = new System.Drawing.Size(172, 21);
        this.CB_Trainer_Class.TabIndex = 1;
        // 
        // L_Battle_Type
        // 
        this.L_Battle_Type.Location = new System.Drawing.Point(6, 36);
        this.L_Battle_Type.Name = "L_Battle_Type";
        this.L_Battle_Type.Size = new System.Drawing.Size(76, 21);
        this.L_Battle_Type.TabIndex = 2;
        this.L_Battle_Type.Text = "Battle Type:";
        this.L_Battle_Type.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Battle_Type
        // 
        this.CB_Battle_Type.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.CB_Battle_Type.FormattingEnabled = true;
        this.CB_Battle_Type.Location = new System.Drawing.Point(86, 36);
        this.CB_Battle_Type.Name = "CB_Battle_Type";
        this.CB_Battle_Type.Size = new System.Drawing.Size(172, 21);
        this.CB_Battle_Type.TabIndex = 3;
        // 
        // L_AI
        // 
        this.L_AI.Location = new System.Drawing.Point(6, 62);
        this.L_AI.Name = "L_AI";
        this.L_AI.Size = new System.Drawing.Size(76, 21);
        this.L_AI.TabIndex = 4;
        this.L_AI.Text = "AI Level:";
        this.L_AI.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_AI
        // 
        this.CB_AI.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
        this.CB_AI.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_AI.FormattingEnabled = true;
        this.CB_AI.Location = new System.Drawing.Point(86, 62);
        this.CB_AI.Name = "CB_AI";
        this.CB_AI.Size = new System.Drawing.Size(54, 21);
        this.CB_AI.TabIndex = 5;
        // 
        // L_Money
        // 
        this.L_Money.Location = new System.Drawing.Point(144, 62);
        this.L_Money.Name = "L_Money";
        this.L_Money.Size = new System.Drawing.Size(46, 21);
        this.L_Money.TabIndex = 6;
        this.L_Money.Text = "Money:";
        this.L_Money.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Money
        // 
        this.CB_Money.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.Suggest;
        this.CB_Money.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Money.FormattingEnabled = true;
        this.CB_Money.Location = new System.Drawing.Point(194, 62);
        this.CB_Money.Name = "CB_Money";
        this.CB_Money.Size = new System.Drawing.Size(64, 21);
        this.CB_Money.TabIndex = 7;
        // 
        // L_TPrize
        // 
        this.L_TPrize.Location = new System.Drawing.Point(6, 88);
        this.L_TPrize.Name = "L_TPrize";
        this.L_TPrize.Size = new System.Drawing.Size(76, 21);
        this.L_TPrize.TabIndex = 8;
        this.L_TPrize.Text = "Prize:";
        this.L_TPrize.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // CB_Prize
        // 
        this.CB_Prize.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Prize.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Prize.FormattingEnabled = true;
        this.CB_Prize.Location = new System.Drawing.Point(86, 88);
        this.CB_Prize.Name = "CB_Prize";
        this.CB_Prize.Size = new System.Drawing.Size(172, 21);
        this.CB_Prize.TabIndex = 9;
        // 
        // L_Item_1
        // 
        this.L_Item_1.AutoSize = true;
        this.L_Item_1.Location = new System.Drawing.Point(6, 118);
        this.L_Item_1.Name = "L_Item_1";
        this.L_Item_1.Size = new System.Drawing.Size(39, 13);
        this.L_Item_1.TabIndex = 10;
        this.L_Item_1.Text = "Item 1:";
        // 
        // CB_Item_1
        // 
        this.CB_Item_1.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Item_1.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Item_1.FormattingEnabled = true;
        this.CB_Item_1.Location = new System.Drawing.Point(51, 115);
        this.CB_Item_1.Name = "CB_Item_1";
        this.CB_Item_1.Size = new System.Drawing.Size(114, 21);
        this.CB_Item_1.TabIndex = 11;
        // 
        // L_Item_2
        // 
        this.L_Item_2.AutoSize = true;
        this.L_Item_2.Location = new System.Drawing.Point(6, 143);
        this.L_Item_2.Name = "L_Item_2";
        this.L_Item_2.Size = new System.Drawing.Size(39, 13);
        this.L_Item_2.TabIndex = 12;
        this.L_Item_2.Text = "Item 2:";
        // 
        // CB_Item_2
        // 
        this.CB_Item_2.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Item_2.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Item_2.FormattingEnabled = true;
        this.CB_Item_2.Location = new System.Drawing.Point(51, 140);
        this.CB_Item_2.Name = "CB_Item_2";
        this.CB_Item_2.Size = new System.Drawing.Size(114, 21);
        this.CB_Item_2.TabIndex = 13;
        // 
        // L_Item_3
        // 
        this.L_Item_3.AutoSize = true;
        this.L_Item_3.Location = new System.Drawing.Point(6, 168);
        this.L_Item_3.Name = "L_Item_3";
        this.L_Item_3.Size = new System.Drawing.Size(39, 13);
        this.L_Item_3.TabIndex = 14;
        this.L_Item_3.Text = "Item 3:";
        // 
        // CB_Item_3
        // 
        this.CB_Item_3.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Item_3.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Item_3.FormattingEnabled = true;
        this.CB_Item_3.Location = new System.Drawing.Point(51, 165);
        this.CB_Item_3.Name = "CB_Item_3";
        this.CB_Item_3.Size = new System.Drawing.Size(114, 21);
        this.CB_Item_3.TabIndex = 15;
        // 
        // L_Item_4
        // 
        this.L_Item_4.AutoSize = true;
        this.L_Item_4.Location = new System.Drawing.Point(6, 193);
        this.L_Item_4.Name = "L_Item_4";
        this.L_Item_4.Size = new System.Drawing.Size(39, 13);
        this.L_Item_4.TabIndex = 16;
        this.L_Item_4.Text = "Item 4:";
        // 
        // CB_Item_4
        // 
        this.CB_Item_4.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
        this.CB_Item_4.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
        this.CB_Item_4.FormattingEnabled = true;
        this.CB_Item_4.Location = new System.Drawing.Point(51, 190);
        this.CB_Item_4.Name = "CB_Item_4";
        this.CB_Item_4.Size = new System.Drawing.Size(114, 21);
        this.CB_Item_4.TabIndex = 17;
        // 
        // GB_Flags
        // 
        this.GB_Flags.Controls.Add(this.checkBox_Healer);
        this.GB_Flags.Controls.Add(this.checkBox_Item);
        this.GB_Flags.Controls.Add(this.checkBox_Moves);
        this.GB_Flags.Location = new System.Drawing.Point(278, 6);
        this.GB_Flags.Name = "GB_Flags";
        this.GB_Flags.Size = new System.Drawing.Size(98, 104);
        this.GB_Flags.TabIndex = 18;
        this.GB_Flags.TabStop = false;
        this.GB_Flags.Text = "Flags";
        // 
        // checkBox_Moves
        // 
        this.checkBox_Moves.AutoSize = true;
        this.checkBox_Moves.Location = new System.Drawing.Point(12, 22);
        this.checkBox_Moves.Name = "checkBox_Moves";
        this.checkBox_Moves.Size = new System.Drawing.Size(58, 17);
        this.checkBox_Moves.TabIndex = 0;
        this.checkBox_Moves.Text = "Moves";
        this.checkBox_Moves.UseVisualStyleBackColor = true;
        this.checkBox_Moves.CheckedChanged += new System.EventHandler(this.CheckBoxFlags_CheckedChanged);
        // 
        // checkBox_Item
        // 
        this.checkBox_Item.AutoSize = true;
        this.checkBox_Item.Location = new System.Drawing.Point(12, 46);
        this.checkBox_Item.Name = "checkBox_Item";
        this.checkBox_Item.Size = new System.Drawing.Size(51, 17);
        this.checkBox_Item.TabIndex = 1;
        this.checkBox_Item.Text = "Items";
        this.checkBox_Item.UseVisualStyleBackColor = true;
        this.checkBox_Item.CheckedChanged += new System.EventHandler(this.CheckBoxFlags_CheckedChanged);
        // 
        // checkBox_Healer
        // 
        this.checkBox_Healer.AutoSize = true;
        this.checkBox_Healer.Location = new System.Drawing.Point(12, 70);
        this.checkBox_Healer.Name = "checkBox_Healer";
        this.checkBox_Healer.Size = new System.Drawing.Size(57, 17);
        this.checkBox_Healer.TabIndex = 2;
        this.checkBox_Healer.Text = "Healer";
        this.checkBox_Healer.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtectTrainer
        // 
        this.CHK_ProtectTrainer.AutoSize = true;
        this.CHK_ProtectTrainer.Location = new System.Drawing.Point(176, 126);
        this.CHK_ProtectTrainer.Name = "CHK_ProtectTrainer";
        this.CHK_ProtectTrainer.Size = new System.Drawing.Size(60, 17);
        this.CHK_ProtectTrainer.TabIndex = 19;
        this.CHK_ProtectTrainer.Text = "Protect";
        this.CHK_ProtectTrainer.UseVisualStyleBackColor = true;
        this.CHK_ProtectTrainer.CheckedChanged += new System.EventHandler(this.CHK_ProtectTrainer_CheckedChanged);
        // 
        // B_ProtectedList
        // 
        this.B_ProtectedList.Location = new System.Drawing.Point(176, 150);
        this.B_ProtectedList.Name = "B_ProtectedList";
        this.B_ProtectedList.Size = new System.Drawing.Size(96, 24);
        this.B_ProtectedList.TabIndex = 20;
        this.B_ProtectedList.Text = "Protected (0)";
        this.B_ProtectedList.UseVisualStyleBackColor = true;
        this.B_ProtectedList.Click += new System.EventHandler(this.B_ProtectedList_Click);
        // 
        // Tab_Rand
        // 
        this.Tab_Rand.Controls.Add(this.TC_rand);
        this.Tab_Rand.Controls.Add(this.B_Randomize);
        this.Tab_Rand.Controls.Add(this.B_Dump);
        this.Tab_Rand.Location = new System.Drawing.Point(4, 22);
        this.Tab_Rand.Name = "Tab_Rand";
        this.Tab_Rand.Size = new System.Drawing.Size(384, 224);
        this.Tab_Rand.TabIndex = 1;
        this.Tab_Rand.Text = "Randomizer Options";
        this.Tab_Rand.UseVisualStyleBackColor = true;
        // 
        // B_Randomize
        // 
        this.B_Randomize.Location = new System.Drawing.Point(72, 6);
        this.B_Randomize.Name = "B_Randomize";
        this.B_Randomize.Size = new System.Drawing.Size(112, 24);
        this.B_Randomize.TabIndex = 0;
        this.B_Randomize.Text = "Randomize All";
        this.B_Randomize.UseVisualStyleBackColor = true;
        this.B_Randomize.Click += new System.EventHandler(this.B_Randomize_Click);
        // 
        // B_Dump
        // 
        this.B_Dump.Location = new System.Drawing.Point(198, 6);
        this.B_Dump.Name = "B_Dump";
        this.B_Dump.Size = new System.Drawing.Size(112, 24);
        this.B_Dump.TabIndex = 1;
        this.B_Dump.Text = "Dump to .TXT";
        this.B_Dump.UseVisualStyleBackColor = true;
        this.B_Dump.Click += new System.EventHandler(this.B_Dump_Click);
        // 
        // TC_rand
        // 
        this.TC_rand.Controls.Add(this.Tab_PKM1);
        this.TC_rand.Controls.Add(this.Tab_PKM2);
        this.TC_rand.Controls.Add(this.Tab_Trainer1);
        this.TC_rand.Controls.Add(this.Tab_Rules);
        this.TC_rand.Controls.Add(this.Tab_Items);
        this.TC_rand.Controls.Add(this.Tab_Protect);
        this.TC_rand.Location = new System.Drawing.Point(4, 34);
        this.TC_rand.Name = "TC_rand";
        this.TC_rand.SelectedIndex = 0;
        this.TC_rand.Size = new System.Drawing.Size(376, 186);
        this.TC_rand.TabIndex = 2;
        // 
        // Tab_PKM1
        // 
        this.Tab_PKM1.Controls.Add(this.NUD_LevelBoost);
        this.Tab_PKM1.Controls.Add(this.CHK_Level);
        this.Tab_PKM1.Controls.Add(this.CHK_BST);
        this.Tab_PKM1.Controls.Add(this.CHK_RandomPKM);
        this.Tab_PKM1.Controls.Add(this.CHK_E);
        this.Tab_PKM1.Controls.Add(this.CHK_L);
        this.Tab_PKM1.Controls.Add(this.CHK_G6);
        this.Tab_PKM1.Controls.Add(this.CHK_G5);
        this.Tab_PKM1.Controls.Add(this.CHK_G4);
        this.Tab_PKM1.Controls.Add(this.CHK_G3);
        this.Tab_PKM1.Controls.Add(this.CHK_G2);
        this.Tab_PKM1.Controls.Add(this.CHK_G1);
        this.Tab_PKM1.Location = new System.Drawing.Point(4, 22);
        this.Tab_PKM1.Name = "Tab_PKM1";
        this.Tab_PKM1.Padding = new System.Windows.Forms.Padding(3);
        this.Tab_PKM1.Size = new System.Drawing.Size(368, 160);
        this.Tab_PKM1.TabIndex = 0;
        this.Tab_PKM1.Text = "Main";
        this.Tab_PKM1.UseVisualStyleBackColor = true;
        // 
        // CHK_G1
        // 
        this.CHK_G1.AutoSize = true;
        this.CHK_G1.Checked = true;
        this.CHK_G1.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G1.Location = new System.Drawing.Point(6, 8);
        this.CHK_G1.Name = "CHK_G1";
        this.CHK_G1.Size = new System.Drawing.Size(55, 17);
        this.CHK_G1.TabIndex = 0;
        this.CHK_G1.Text = "Gen 1";
        this.CHK_G1.UseVisualStyleBackColor = true;
        // 
        // CHK_G2
        // 
        this.CHK_G2.AutoSize = true;
        this.CHK_G2.Checked = true;
        this.CHK_G2.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G2.Location = new System.Drawing.Point(6, 28);
        this.CHK_G2.Name = "CHK_G2";
        this.CHK_G2.Size = new System.Drawing.Size(55, 17);
        this.CHK_G2.TabIndex = 1;
        this.CHK_G2.Text = "Gen 2";
        this.CHK_G2.UseVisualStyleBackColor = true;
        // 
        // CHK_G3
        // 
        this.CHK_G3.AutoSize = true;
        this.CHK_G3.Checked = true;
        this.CHK_G3.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G3.Location = new System.Drawing.Point(6, 48);
        this.CHK_G3.Name = "CHK_G3";
        this.CHK_G3.Size = new System.Drawing.Size(55, 17);
        this.CHK_G3.TabIndex = 2;
        this.CHK_G3.Text = "Gen 3";
        this.CHK_G3.UseVisualStyleBackColor = true;
        // 
        // CHK_G4
        // 
        this.CHK_G4.AutoSize = true;
        this.CHK_G4.Checked = true;
        this.CHK_G4.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G4.Location = new System.Drawing.Point(6, 68);
        this.CHK_G4.Name = "CHK_G4";
        this.CHK_G4.Size = new System.Drawing.Size(55, 17);
        this.CHK_G4.TabIndex = 3;
        this.CHK_G4.Text = "Gen 4";
        this.CHK_G4.UseVisualStyleBackColor = true;
        // 
        // CHK_G5
        // 
        this.CHK_G5.AutoSize = true;
        this.CHK_G5.Checked = true;
        this.CHK_G5.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G5.Location = new System.Drawing.Point(76, 8);
        this.CHK_G5.Name = "CHK_G5";
        this.CHK_G5.Size = new System.Drawing.Size(55, 17);
        this.CHK_G5.TabIndex = 4;
        this.CHK_G5.Text = "Gen 5";
        this.CHK_G5.UseVisualStyleBackColor = true;
        // 
        // CHK_G6
        // 
        this.CHK_G6.AutoSize = true;
        this.CHK_G6.Checked = true;
        this.CHK_G6.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_G6.Location = new System.Drawing.Point(76, 28);
        this.CHK_G6.Name = "CHK_G6";
        this.CHK_G6.Size = new System.Drawing.Size(55, 17);
        this.CHK_G6.TabIndex = 5;
        this.CHK_G6.Text = "Gen 6";
        this.CHK_G6.UseVisualStyleBackColor = true;
        // 
        // CHK_L
        // 
        this.CHK_L.AutoSize = true;
        this.CHK_L.Checked = true;
        this.CHK_L.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_L.Location = new System.Drawing.Point(6, 100);
        this.CHK_L.Name = "CHK_L";
        this.CHK_L.Size = new System.Drawing.Size(98, 17);
        this.CHK_L.TabIndex = 6;
        this.CHK_L.Text = "Game Legends";
        this.CHK_L.UseVisualStyleBackColor = true;
        // 
        // CHK_E
        // 
        this.CHK_E.AutoSize = true;
        this.CHK_E.Checked = true;
        this.CHK_E.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_E.Location = new System.Drawing.Point(6, 122);
        this.CHK_E.Name = "CHK_E";
        this.CHK_E.Size = new System.Drawing.Size(98, 17);
        this.CHK_E.TabIndex = 7;
        this.CHK_E.Text = "Event Legends";
        this.CHK_E.UseVisualStyleBackColor = true;
        // 
        // CHK_RandomPKM
        // 
        this.CHK_RandomPKM.AutoSize = true;
        this.CHK_RandomPKM.Checked = true;
        this.CHK_RandomPKM.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_RandomPKM.Location = new System.Drawing.Point(166, 8);
        this.CHK_RandomPKM.Name = "CHK_RandomPKM";
        this.CHK_RandomPKM.Size = new System.Drawing.Size(114, 17);
        this.CHK_RandomPKM.TabIndex = 8;
        this.CHK_RandomPKM.Text = "Random Pokémon";
        this.CHK_RandomPKM.UseVisualStyleBackColor = true;
        this.CHK_RandomPKM.CheckedChanged += new System.EventHandler(this.CHK_RandomPKM_CheckedChanged);
        // 
        // CHK_BST
        // 
        this.CHK_BST.AutoSize = true;
        this.CHK_BST.Location = new System.Drawing.Point(166, 30);
        this.CHK_BST.Name = "CHK_BST";
        this.CHK_BST.Size = new System.Drawing.Size(117, 17);
        this.CHK_BST.TabIndex = 9;
        this.CHK_BST.Text = "Randomize by BST";
        this.CHK_BST.UseVisualStyleBackColor = true;
        // 
        // CHK_Level
        // 
        this.CHK_Level.AutoSize = true;
        this.CHK_Level.Location = new System.Drawing.Point(166, 100);
        this.CHK_Level.Name = "CHK_Level";
        this.CHK_Level.Size = new System.Drawing.Size(130, 17);
        this.CHK_Level.TabIndex = 10;
        this.CHK_Level.Text = "Multiply PKM Level by";
        this.CHK_Level.UseVisualStyleBackColor = true;
        this.CHK_Level.CheckedChanged += new System.EventHandler(this.CHK_Level_CheckedChanged);
        // 
        // NUD_LevelBoost
        // 
        this.NUD_LevelBoost.DecimalPlaces = 2;
        this.NUD_LevelBoost.Enabled = false;
        this.NUD_LevelBoost.Increment = new decimal(new int[] {
            5,
            0,
            0,
            131072});
        this.NUD_LevelBoost.Location = new System.Drawing.Point(298, 98);
        this.NUD_LevelBoost.Maximum = new decimal(new int[] {
            3,
            0,
            0,
            0});
        this.NUD_LevelBoost.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
        this.NUD_LevelBoost.Name = "NUD_LevelBoost";
        this.NUD_LevelBoost.Size = new System.Drawing.Size(54, 20);
        this.NUD_LevelBoost.TabIndex = 11;
        this.NUD_LevelBoost.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
        // 
        // Tab_PKM2
        // 
        this.Tab_PKM2.Controls.Add(this.CHK_MaxAI);
        this.Tab_PKM2.Controls.Add(this.CHK_MaxDiffPKM);
        this.Tab_PKM2.Controls.Add(this.CHK_RandomAbilities);
        this.Tab_PKM2.Controls.Add(this.CHK_NoFixedDamage);
        this.Tab_PKM2.Controls.Add(this.NUD_STAB);
        this.Tab_PKM2.Controls.Add(this.CHK_STAB);
        this.Tab_PKM2.Controls.Add(this.NUD_Damage);
        this.Tab_PKM2.Controls.Add(this.CHK_Damage);
        this.Tab_PKM2.Controls.Add(this.NUD_ForceHighPower);
        this.Tab_PKM2.Controls.Add(this.CHK_ForceHighPower);
        this.Tab_PKM2.Controls.Add(this.CB_Moves);
        this.Tab_PKM2.Controls.Add(this.L_Moves);
        this.Tab_PKM2.Location = new System.Drawing.Point(4, 22);
        this.Tab_PKM2.Name = "Tab_PKM2";
        this.Tab_PKM2.Padding = new System.Windows.Forms.Padding(3);
        this.Tab_PKM2.Size = new System.Drawing.Size(368, 160);
        this.Tab_PKM2.TabIndex = 1;
        this.Tab_PKM2.Text = "Stats/Moves";
        this.Tab_PKM2.UseVisualStyleBackColor = true;
        // 
        // L_Moves
        // 
        this.L_Moves.AutoSize = true;
        this.L_Moves.Location = new System.Drawing.Point(6, 9);
        this.L_Moves.Name = "L_Moves";
        this.L_Moves.Size = new System.Drawing.Size(42, 13);
        this.L_Moves.TabIndex = 0;
        this.L_Moves.Text = "Moves:";
        // 
        // CB_Moves
        // 
        this.CB_Moves.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.CB_Moves.FormattingEnabled = true;
        this.CB_Moves.Items.AddRange(new object[] {
            "Don't Modify",
            "Randomize All",
            "Use Levelup Only",
            "Metronome Mode"});
        this.CB_Moves.Location = new System.Drawing.Point(54, 6);
        this.CB_Moves.Name = "CB_Moves";
        this.CB_Moves.Size = new System.Drawing.Size(145, 21);
        this.CB_Moves.TabIndex = 1;
        this.CB_Moves.SelectedIndexChanged += new System.EventHandler(this.CB_Moves_SelectedIndexChanged);
        // 
        // CHK_ForceHighPower
        // 
        this.CHK_ForceHighPower.AutoSize = true;
        this.CHK_ForceHighPower.Location = new System.Drawing.Point(6, 32);
        this.CHK_ForceHighPower.Name = "CHK_ForceHighPower";
        this.CHK_ForceHighPower.Size = new System.Drawing.Size(203, 17);
        this.CHK_ForceHighPower.TabIndex = 2;
        this.CHK_ForceHighPower.Text = "Force High-Powered Attacks at Level";
        this.CHK_ForceHighPower.UseVisualStyleBackColor = true;
        this.CHK_ForceHighPower.CheckedChanged += new System.EventHandler(this.CHK_ForceHighPower_CheckedChanged);
        // 
        // NUD_ForceHighPower
        // 
        this.NUD_ForceHighPower.Location = new System.Drawing.Point(224, 30);
        this.NUD_ForceHighPower.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.NUD_ForceHighPower.Name = "NUD_ForceHighPower";
        this.NUD_ForceHighPower.Size = new System.Drawing.Size(44, 20);
        this.NUD_ForceHighPower.TabIndex = 3;
        this.NUD_ForceHighPower.Value = new decimal(new int[] {
            50,
            0,
            0,
            0});
        // 
        // CHK_Damage
        // 
        this.CHK_Damage.AutoSize = true;
        this.CHK_Damage.Checked = true;
        this.CHK_Damage.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_Damage.Location = new System.Drawing.Point(6, 54);
        this.CHK_Damage.Name = "CHK_Damage";
        this.CHK_Damage.Size = new System.Drawing.Size(192, 17);
        this.CHK_Damage.TabIndex = 4;
        this.CHK_Damage.Text = "Ensure at least # Damaging Moves";
        this.CHK_Damage.UseVisualStyleBackColor = true;
        this.CHK_Damage.CheckedChanged += new System.EventHandler(this.CHK_Damage_CheckedChanged);
        // 
        // NUD_Damage
        // 
        this.NUD_Damage.Location = new System.Drawing.Point(224, 52);
        this.NUD_Damage.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
        this.NUD_Damage.Name = "NUD_Damage";
        this.NUD_Damage.Size = new System.Drawing.Size(40, 20);
        this.NUD_Damage.TabIndex = 5;
        this.NUD_Damage.Value = new decimal(new int[] {
            2,
            0,
            0,
            0});
        // 
        // CHK_STAB
        // 
        this.CHK_STAB.AutoSize = true;
        this.CHK_STAB.Checked = true;
        this.CHK_STAB.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_STAB.Location = new System.Drawing.Point(6, 76);
        this.CHK_STAB.Name = "CHK_STAB";
        this.CHK_STAB.Size = new System.Drawing.Size(172, 17);
        this.CHK_STAB.TabIndex = 6;
        this.CHK_STAB.Text = "Ensure at least # STAB Moves";
        this.CHK_STAB.UseVisualStyleBackColor = true;
        this.CHK_STAB.CheckedChanged += new System.EventHandler(this.CHK_STAB_CheckedChanged);
        // 
        // NUD_STAB
        // 
        this.NUD_STAB.Location = new System.Drawing.Point(224, 74);
        this.NUD_STAB.Maximum = new decimal(new int[] {
            4,
            0,
            0,
            0});
        this.NUD_STAB.Name = "NUD_STAB";
        this.NUD_STAB.Size = new System.Drawing.Size(40, 20);
        this.NUD_STAB.TabIndex = 7;
        this.NUD_STAB.Value = new decimal(new int[] {
            2,
            0,
            0,
            0});
        // 
        // CHK_NoFixedDamage
        // 
        this.CHK_NoFixedDamage.AutoSize = true;
        this.CHK_NoFixedDamage.Checked = true;
        this.CHK_NoFixedDamage.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_NoFixedDamage.Location = new System.Drawing.Point(6, 98);
        this.CHK_NoFixedDamage.Name = "CHK_NoFixedDamage";
        this.CHK_NoFixedDamage.Size = new System.Drawing.Size(281, 17);
        this.CHK_NoFixedDamage.TabIndex = 8;
        this.CHK_NoFixedDamage.Text = "No Fixed Damage Moves (Dragon Rage/Sonic Boom)";
        this.CHK_NoFixedDamage.UseVisualStyleBackColor = true;
        // 
        // CHK_RandomAbilities
        // 
        this.CHK_RandomAbilities.AutoSize = true;
        this.CHK_RandomAbilities.Checked = true;
        this.CHK_RandomAbilities.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_RandomAbilities.Location = new System.Drawing.Point(6, 126);
        this.CHK_RandomAbilities.Name = "CHK_RandomAbilities";
        this.CHK_RandomAbilities.Size = new System.Drawing.Size(183, 17);
        this.CHK_RandomAbilities.TabIndex = 9;
        this.CHK_RandomAbilities.Text = "Random Abilities (1, 2, or Hidden)";
        this.CHK_RandomAbilities.UseVisualStyleBackColor = true;
        // 
        // CHK_MaxDiffPKM
        // 
        this.CHK_MaxDiffPKM.AutoSize = true;
        this.CHK_MaxDiffPKM.Checked = true;
        this.CHK_MaxDiffPKM.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_MaxDiffPKM.Location = new System.Drawing.Point(224, 118);
        this.CHK_MaxDiffPKM.Name = "CHK_MaxDiffPKM";
        this.CHK_MaxDiffPKM.Size = new System.Drawing.Size(64, 17);
        this.CHK_MaxDiffPKM.TabIndex = 10;
        this.CHK_MaxDiffPKM.Text = "Max IVs";
        this.CHK_MaxDiffPKM.UseVisualStyleBackColor = true;
        // 
        // CHK_MaxAI
        // 
        this.CHK_MaxAI.AutoSize = true;
        this.CHK_MaxAI.Checked = true;
        this.CHK_MaxAI.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_MaxAI.Location = new System.Drawing.Point(224, 136);
        this.CHK_MaxAI.Name = "CHK_MaxAI";
        this.CHK_MaxAI.Size = new System.Drawing.Size(95, 17);
        this.CHK_MaxAI.TabIndex = 11;
        this.CHK_MaxAI.Text = "Max Trainer AI";
        this.CHK_MaxAI.UseVisualStyleBackColor = true;
        // 
        // Tab_Trainer1
        // 
        this.Tab_Trainer1.Controls.Add(this.CHK_RivalCarriesStarter);
        this.Tab_Trainer1.Controls.Add(this.L_GiftPct);
        this.Tab_Trainer1.Controls.Add(this.NUD_GiftPercent);
        this.Tab_Trainer1.Controls.Add(this.CHK_RandomGift);
        this.Tab_Trainer1.Controls.Add(this.NUD_RMax);
        this.Tab_Trainer1.Controls.Add(this.L_MaxPKM);
        this.Tab_Trainer1.Controls.Add(this.NUD_RMin);
        this.Tab_Trainer1.Controls.Add(this.L_MinPKM);
        this.Tab_Trainer1.Controls.Add(this.CHK_StoryMEvos);
        this.Tab_Trainer1.Controls.Add(this.CHK_RandomMegaForm);
        this.Tab_Trainer1.Controls.Add(this.CHK_GymE4Only);
        this.Tab_Trainer1.Controls.Add(this.CHK_GymTrainers);
        this.Tab_Trainer1.Controls.Add(this.CHK_TypeTheme);
        this.Tab_Trainer1.Controls.Add(this.CHK_OnlySingles);
        this.Tab_Trainer1.Controls.Add(this.CHK_IgnoreSpecialClass);
        this.Tab_Trainer1.Controls.Add(this.CHK_RandomClass);
        this.Tab_Trainer1.Location = new System.Drawing.Point(4, 22);
        this.Tab_Trainer1.Name = "Tab_Trainer1";
        this.Tab_Trainer1.Size = new System.Drawing.Size(368, 160);
        this.Tab_Trainer1.TabIndex = 2;
        this.Tab_Trainer1.Text = "Trainer";
        this.Tab_Trainer1.UseVisualStyleBackColor = true;
        // 
        // CHK_RandomClass
        // 
        this.CHK_RandomClass.AutoSize = true;
        this.CHK_RandomClass.Checked = true;
        this.CHK_RandomClass.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_RandomClass.Location = new System.Drawing.Point(6, 4);
        this.CHK_RandomClass.Name = "CHK_RandomClass";
        this.CHK_RandomClass.Size = new System.Drawing.Size(141, 17);
        this.CHK_RandomClass.TabIndex = 0;
        this.CHK_RandomClass.Text = "Random Trainer Classes";
        this.CHK_RandomClass.UseVisualStyleBackColor = true;
        this.CHK_RandomClass.CheckedChanged += new System.EventHandler(this.CHK_RandomClass_CheckedChanged);
        // 
        // CHK_IgnoreSpecialClass
        // 
        this.CHK_IgnoreSpecialClass.AutoSize = true;
        this.CHK_IgnoreSpecialClass.Checked = true;
        this.CHK_IgnoreSpecialClass.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_IgnoreSpecialClass.Location = new System.Drawing.Point(22, 22);
        this.CHK_IgnoreSpecialClass.Name = "CHK_IgnoreSpecialClass";
        this.CHK_IgnoreSpecialClass.Size = new System.Drawing.Size(133, 17);
        this.CHK_IgnoreSpecialClass.TabIndex = 1;
        this.CHK_IgnoreSpecialClass.Text = "Ignore Special Classes";
        this.CHK_IgnoreSpecialClass.UseVisualStyleBackColor = true;
        // 
        // CHK_OnlySingles
        // 
        this.CHK_OnlySingles.AutoSize = true;
        this.CHK_OnlySingles.Checked = true;
        this.CHK_OnlySingles.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_OnlySingles.Location = new System.Drawing.Point(22, 40);
        this.CHK_OnlySingles.Name = "CHK_OnlySingles";
        this.CHK_OnlySingles.Size = new System.Drawing.Size(113, 17);
        this.CHK_OnlySingles.TabIndex = 2;
        this.CHK_OnlySingles.Text = "Only Single Battles";
        this.CHK_OnlySingles.UseVisualStyleBackColor = true;
        // 
        // CHK_TypeTheme
        // 
        this.CHK_TypeTheme.AutoSize = true;
        this.CHK_TypeTheme.Location = new System.Drawing.Point(6, 60);
        this.CHK_TypeTheme.Name = "CHK_TypeTheme";
        this.CHK_TypeTheme.Size = new System.Drawing.Size(127, 17);
        this.CHK_TypeTheme.TabIndex = 3;
        this.CHK_TypeTheme.Text = "Type Theme Trainers";
        this.CHK_TypeTheme.UseVisualStyleBackColor = true;
        this.CHK_TypeTheme.CheckedChanged += new System.EventHandler(this.CHK_TypeTheme_CheckedChanged);
        // 
        // CHK_GymTrainers
        // 
        this.CHK_GymTrainers.AutoSize = true;
        this.CHK_GymTrainers.Enabled = false;
        this.CHK_GymTrainers.Location = new System.Drawing.Point(22, 78);
        this.CHK_GymTrainers.Name = "CHK_GymTrainers";
        this.CHK_GymTrainers.Size = new System.Drawing.Size(124, 17);
        this.CHK_GymTrainers.TabIndex = 4;
        this.CHK_GymTrainers.Text = "Theme Gym Trainers";
        this.CHK_GymTrainers.UseVisualStyleBackColor = true;
        // 
        // CHK_GymE4Only
        // 
        this.CHK_GymE4Only.AutoSize = true;
        this.CHK_GymE4Only.Enabled = false;
        this.CHK_GymE4Only.Location = new System.Drawing.Point(22, 96);
        this.CHK_GymE4Only.Name = "CHK_GymE4Only";
        this.CHK_GymE4Only.Size = new System.Drawing.Size(128, 17);
        this.CHK_GymE4Only.TabIndex = 5;
        this.CHK_GymE4Only.Text = "Theme Gym/E4 Only";
        this.CHK_GymE4Only.UseVisualStyleBackColor = true;
        // 
        // CHK_RandomMegaForm
        // 
        this.CHK_RandomMegaForm.AutoSize = true;
        this.CHK_RandomMegaForm.Location = new System.Drawing.Point(6, 116);
        this.CHK_RandomMegaForm.Name = "CHK_RandomMegaForm";
        this.CHK_RandomMegaForm.Size = new System.Drawing.Size(127, 17);
        this.CHK_RandomMegaForm.TabIndex = 6;
        this.CHK_RandomMegaForm.Text = "Random Mega Forms";
        this.CHK_RandomMegaForm.UseVisualStyleBackColor = true;
        // 
        // CHK_StoryMEvos
        // 
        this.CHK_StoryMEvos.AutoSize = true;
        this.CHK_StoryMEvos.Checked = true;
        this.CHK_StoryMEvos.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_StoryMEvos.Location = new System.Drawing.Point(6, 134);
        this.CHK_StoryMEvos.Name = "CHK_StoryMEvos";
        this.CHK_StoryMEvos.Size = new System.Drawing.Size(166, 17);
        this.CHK_StoryMEvos.TabIndex = 7;
        this.CHK_StoryMEvos.Text = "Ensure Story Mega Evolutions";
        this.CHK_StoryMEvos.UseVisualStyleBackColor = true;
        // 
        // L_MinPKM
        // 
        this.L_MinPKM.Location = new System.Drawing.Point(214, 8);
        this.L_MinPKM.Name = "L_MinPKM";
        this.L_MinPKM.Size = new System.Drawing.Size(64, 20);
        this.L_MinPKM.TabIndex = 8;
        this.L_MinPKM.Text = "Min PKM:";
        this.L_MinPKM.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // NUD_RMin
        // 
        this.NUD_RMin.Location = new System.Drawing.Point(284, 6);
        this.NUD_RMin.Maximum = new decimal(new int[] {
            6,
            0,
            0,
            0});
        this.NUD_RMin.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.NUD_RMin.Name = "NUD_RMin";
        this.NUD_RMin.Size = new System.Drawing.Size(46, 20);
        this.NUD_RMin.TabIndex = 9;
        this.NUD_RMin.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
        // 
        // L_MaxPKM
        // 
        this.L_MaxPKM.Location = new System.Drawing.Point(214, 32);
        this.L_MaxPKM.Name = "L_MaxPKM";
        this.L_MaxPKM.Size = new System.Drawing.Size(64, 20);
        this.L_MaxPKM.TabIndex = 10;
        this.L_MaxPKM.Text = "Max PKM:";
        this.L_MaxPKM.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
        // 
        // NUD_RMax
        // 
        this.NUD_RMax.Location = new System.Drawing.Point(284, 30);
        this.NUD_RMax.Maximum = new decimal(new int[] {
            6,
            0,
            0,
            0});
        this.NUD_RMax.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.NUD_RMax.Name = "NUD_RMax";
        this.NUD_RMax.Size = new System.Drawing.Size(46, 20);
        this.NUD_RMax.TabIndex = 11;
        this.NUD_RMax.Value = new decimal(new int[] {
            6,
            0,
            0,
            0});
        // 
        // CHK_RandomGift
        // 
        this.CHK_RandomGift.AutoSize = true;
        this.CHK_RandomGift.Checked = true;
        this.CHK_RandomGift.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_RandomGift.Location = new System.Drawing.Point(214, 60);
        this.CHK_RandomGift.Name = "CHK_RandomGift";
        this.CHK_RandomGift.Size = new System.Drawing.Size(113, 17);
        this.CHK_RandomGift.TabIndex = 12;
        this.CHK_RandomGift.Text = "After-Battle Gifts";
        this.CHK_RandomGift.UseVisualStyleBackColor = true;
        this.CHK_RandomGift.CheckedChanged += new System.EventHandler(this.CHK_RandomGift_CheckedChanged);
        // 
        // NUD_GiftPercent
        // 
        this.NUD_GiftPercent.Location = new System.Drawing.Point(230, 80);
        this.NUD_GiftPercent.Name = "NUD_GiftPercent";
        this.NUD_GiftPercent.Size = new System.Drawing.Size(48, 20);
        this.NUD_GiftPercent.TabIndex = 13;
        this.NUD_GiftPercent.Value = new decimal(new int[] {
            15,
            0,
            0,
            0});
        this.NUD_GiftPercent.ValueChanged += new System.EventHandler(this.ChangeGiftPercent);
        // 
        // L_GiftPct
        // 
        this.L_GiftPct.AutoSize = true;
        this.L_GiftPct.Location = new System.Drawing.Point(282, 83);
        this.L_GiftPct.Name = "L_GiftPct";
        this.L_GiftPct.Size = new System.Drawing.Size(15, 13);
        this.L_GiftPct.TabIndex = 14;
        this.L_GiftPct.Text = "%";
        // 
        // CHK_RivalCarriesStarter
        // 
        this.CHK_RivalCarriesStarter.AutoSize = true;
        this.CHK_RivalCarriesStarter.Location = new System.Drawing.Point(214, 116);
        this.CHK_RivalCarriesStarter.Name = "CHK_RivalCarriesStarter";
        this.CHK_RivalCarriesStarter.Size = new System.Drawing.Size(130, 17);
        this.CHK_RivalCarriesStarter.TabIndex = 15;
        this.CHK_RivalCarriesStarter.Text = "Rival Carries Starter";
        this.CHK_RivalCarriesStarter.UseVisualStyleBackColor = true;
        // 
        // Tab_Rules
        // 
        this.Tab_Rules.Controls.Add(this.NUD_ForceFullyEvolved);
        this.Tab_Rules.Controls.Add(this.CB_EvoMode);
        this.Tab_Rules.Controls.Add(this.L_EvoMode);
        this.Tab_Rules.Controls.Add(this.NUD_E4Unique);
        this.Tab_Rules.Controls.Add(this.L_E4Unique);
        this.Tab_Rules.Controls.Add(this.CHK_NoPrematureEvos);
        this.Tab_Rules.Controls.Add(this.CHK_DiverseTypes);
        this.Tab_Rules.Controls.Add(this.CHK_AvoidDuplicates);
        this.Tab_Rules.Controls.Add(this.NUD_EarlyWGLevel);
        this.Tab_Rules.Controls.Add(this.CHK_NoEarlyWG);
        this.Tab_Rules.Controls.Add(this.NUD_AddRegular);
        this.Tab_Rules.Controls.Add(this.L_AddReg);
        this.Tab_Rules.Controls.Add(this.NUD_AddImportant);
        this.Tab_Rules.Controls.Add(this.L_AddImp);
        this.Tab_Rules.Controls.Add(this.NUD_AddBoss);
        this.Tab_Rules.Controls.Add(this.L_AddBoss);
        this.Tab_Rules.Controls.Add(this.L_AddPKM);
        this.Tab_Rules.Location = new System.Drawing.Point(4, 22);
        this.Tab_Rules.Name = "Tab_Rules";
        this.Tab_Rules.Size = new System.Drawing.Size(368, 160);
        this.Tab_Rules.TabIndex = 3;
        this.Tab_Rules.Text = "Rules";
        this.Tab_Rules.UseVisualStyleBackColor = true;
        // 
        // L_AddPKM
        // 
        this.L_AddPKM.AutoSize = true;
        this.L_AddPKM.Location = new System.Drawing.Point(6, 10);
        this.L_AddPKM.Name = "L_AddPKM";
        this.L_AddPKM.Size = new System.Drawing.Size(34, 13);
        this.L_AddPKM.TabIndex = 0;
        this.L_AddPKM.Text = "Extra:";
        // 
        // L_AddBoss
        // 
        this.L_AddBoss.AutoSize = true;
        this.L_AddBoss.Location = new System.Drawing.Point(48, 10);
        this.L_AddBoss.Name = "L_AddBoss";
        this.L_AddBoss.Size = new System.Drawing.Size(33, 13);
        this.L_AddBoss.TabIndex = 1;
        this.L_AddBoss.Text = "Boss:";
        // 
        // NUD_AddBoss
        // 
        this.NUD_AddBoss.Location = new System.Drawing.Point(82, 7);
        this.NUD_AddBoss.Maximum = new decimal(new int[] {
            5,
            0,
            0,
            0});
        this.NUD_AddBoss.Name = "NUD_AddBoss";
        this.NUD_AddBoss.Size = new System.Drawing.Size(36, 20);
        this.NUD_AddBoss.TabIndex = 2;
        // 
        // L_AddImp
        // 
        this.L_AddImp.AutoSize = true;
        this.L_AddImp.Location = new System.Drawing.Point(124, 10);
        this.L_AddImp.Name = "L_AddImp";
        this.L_AddImp.Size = new System.Drawing.Size(27, 13);
        this.L_AddImp.TabIndex = 3;
        this.L_AddImp.Text = "Imp:";
        // 
        // NUD_AddImportant
        // 
        this.NUD_AddImportant.Location = new System.Drawing.Point(154, 7);
        this.NUD_AddImportant.Maximum = new decimal(new int[] {
            5,
            0,
            0,
            0});
        this.NUD_AddImportant.Name = "NUD_AddImportant";
        this.NUD_AddImportant.Size = new System.Drawing.Size(36, 20);
        this.NUD_AddImportant.TabIndex = 4;
        // 
        // L_AddReg
        // 
        this.L_AddReg.AutoSize = true;
        this.L_AddReg.Location = new System.Drawing.Point(196, 10);
        this.L_AddReg.Name = "L_AddReg";
        this.L_AddReg.Size = new System.Drawing.Size(30, 13);
        this.L_AddReg.TabIndex = 5;
        this.L_AddReg.Text = "Reg:";
        // 
        // NUD_AddRegular
        // 
        this.NUD_AddRegular.Location = new System.Drawing.Point(228, 7);
        this.NUD_AddRegular.Maximum = new decimal(new int[] {
            5,
            0,
            0,
            0});
        this.NUD_AddRegular.Name = "NUD_AddRegular";
        this.NUD_AddRegular.Size = new System.Drawing.Size(36, 20);
        this.NUD_AddRegular.TabIndex = 6;
        // 
        // CHK_NoEarlyWG
        // 
        this.CHK_NoEarlyWG.AutoSize = true;
        this.CHK_NoEarlyWG.Location = new System.Drawing.Point(6, 35);
        this.CHK_NoEarlyWG.Name = "CHK_NoEarlyWG";
        this.CHK_NoEarlyWG.Size = new System.Drawing.Size(159, 17);
        this.CHK_NoEarlyWG.TabIndex = 7;
        this.CHK_NoEarlyWG.Text = "No Wonder Guard below Lv";
        this.CHK_NoEarlyWG.UseVisualStyleBackColor = true;
        this.CHK_NoEarlyWG.CheckedChanged += new System.EventHandler(this.CHK_NoEarlyWG_CheckedChanged);
        // 
        // NUD_EarlyWGLevel
        // 
        this.NUD_EarlyWGLevel.Enabled = false;
        this.NUD_EarlyWGLevel.Location = new System.Drawing.Point(190, 33);
        this.NUD_EarlyWGLevel.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.NUD_EarlyWGLevel.Name = "NUD_EarlyWGLevel";
        this.NUD_EarlyWGLevel.Size = new System.Drawing.Size(44, 20);
        this.NUD_EarlyWGLevel.TabIndex = 8;
        this.NUD_EarlyWGLevel.Value = new decimal(new int[] {
            20,
            0,
            0,
            0});
        // 
        // CHK_AvoidDuplicates
        // 
        this.CHK_AvoidDuplicates.AutoSize = true;
        this.CHK_AvoidDuplicates.Location = new System.Drawing.Point(6, 59);
        this.CHK_AvoidDuplicates.Name = "CHK_AvoidDuplicates";
        this.CHK_AvoidDuplicates.Size = new System.Drawing.Size(141, 17);
        this.CHK_AvoidDuplicates.TabIndex = 9;
        this.CHK_AvoidDuplicates.Text = "Avoid Duplicate Species";
        this.CHK_AvoidDuplicates.UseVisualStyleBackColor = true;
        // 
        // CHK_DiverseTypes
        // 
        this.CHK_DiverseTypes.AutoSize = true;
        this.CHK_DiverseTypes.Location = new System.Drawing.Point(190, 59);
        this.CHK_DiverseTypes.Name = "CHK_DiverseTypes";
        this.CHK_DiverseTypes.Size = new System.Drawing.Size(93, 17);
        this.CHK_DiverseTypes.TabIndex = 10;
        this.CHK_DiverseTypes.Text = "Diverse Types";
        this.CHK_DiverseTypes.UseVisualStyleBackColor = true;
        // 
        // CHK_NoPrematureEvos
        // 
        this.CHK_NoPrematureEvos.AutoSize = true;
        this.CHK_NoPrematureEvos.Location = new System.Drawing.Point(6, 83);
        this.CHK_NoPrematureEvos.Name = "CHK_NoPrematureEvos";
        this.CHK_NoPrematureEvos.Size = new System.Drawing.Size(143, 17);
        this.CHK_NoPrematureEvos.TabIndex = 11;
        this.CHK_NoPrematureEvos.Text = "No Premature Evolutions";
        this.CHK_NoPrematureEvos.UseVisualStyleBackColor = true;
        // 
        // L_E4Unique
        // 
        this.L_E4Unique.AutoSize = true;
        this.L_E4Unique.Location = new System.Drawing.Point(190, 84);
        this.L_E4Unique.Name = "L_E4Unique";
        this.L_E4Unique.Size = new System.Drawing.Size(96, 13);
        this.L_E4Unique.TabIndex = 12;
        this.L_E4Unique.Text = "E4 Exclusive (0-6):";
        // 
        // NUD_E4Unique
        // 
        this.NUD_E4Unique.Location = new System.Drawing.Point(300, 81);
        this.NUD_E4Unique.Maximum = new decimal(new int[] {
            6,
            0,
            0,
            0});
        this.NUD_E4Unique.Name = "NUD_E4Unique";
        this.NUD_E4Unique.Size = new System.Drawing.Size(42, 20);
        this.NUD_E4Unique.TabIndex = 13;
        // 
        // L_EvoMode
        // 
        this.L_EvoMode.AutoSize = true;
        this.L_EvoMode.Location = new System.Drawing.Point(6, 115);
        this.L_EvoMode.Name = "L_EvoMode";
        this.L_EvoMode.Size = new System.Drawing.Size(59, 13);
        this.L_EvoMode.TabIndex = 14;
        this.L_EvoMode.Text = "Team Evo:";
        // 
        // CB_EvoMode
        // 
        this.CB_EvoMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.CB_EvoMode.FormattingEnabled = true;
        this.CB_EvoMode.Items.AddRange(new object[] {
            "Unchanged",
            "Evolve Legally (by Evo Level)",
            "Fully Evolve Own Line at Lv"});
        this.CB_EvoMode.Location = new System.Drawing.Point(74, 112);
        this.CB_EvoMode.Name = "CB_EvoMode";
        this.CB_EvoMode.Size = new System.Drawing.Size(200, 21);
        this.CB_EvoMode.TabIndex = 15;
        this.CB_EvoMode.SelectedIndexChanged += new System.EventHandler(this.CB_EvoMode_SelectedIndexChanged);
        // 
        // NUD_ForceFullyEvolved
        // 
        this.NUD_ForceFullyEvolved.Location = new System.Drawing.Point(280, 112);
        this.NUD_ForceFullyEvolved.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
        this.NUD_ForceFullyEvolved.Name = "NUD_ForceFullyEvolved";
        this.NUD_ForceFullyEvolved.Size = new System.Drawing.Size(46, 20);
        this.NUD_ForceFullyEvolved.TabIndex = 16;
        this.NUD_ForceFullyEvolved.Value = new decimal(new int[] {
            50,
            0,
            0,
            0});
        // 
        // Tab_Items
        // 
        this.Tab_Items.Controls.Add(this.CHK_ItemsHighestOnly);
        this.Tab_Items.Controls.Add(this.CHK_ItemsConsumable);
        this.Tab_Items.Controls.Add(this.CHK_ItemsRegular);
        this.Tab_Items.Controls.Add(this.CHK_ItemsImportant);
        this.Tab_Items.Controls.Add(this.CHK_ItemsBoss);
        this.Tab_Items.Controls.Add(this.L_ItemTiers);
        this.Tab_Items.Controls.Add(this.CB_HeldItemMode);
        this.Tab_Items.Controls.Add(this.L_HeldItemMode);
        this.Tab_Items.Location = new System.Drawing.Point(4, 22);
        this.Tab_Items.Name = "Tab_Items";
        this.Tab_Items.Size = new System.Drawing.Size(368, 160);
        this.Tab_Items.TabIndex = 4;
        this.Tab_Items.Text = "Items";
        this.Tab_Items.UseVisualStyleBackColor = true;
        // 
        // L_HeldItemMode
        // 
        this.L_HeldItemMode.AutoSize = true;
        this.L_HeldItemMode.Location = new System.Drawing.Point(6, 12);
        this.L_HeldItemMode.Name = "L_HeldItemMode";
        this.L_HeldItemMode.Size = new System.Drawing.Size(60, 13);
        this.L_HeldItemMode.TabIndex = 0;
        this.L_HeldItemMode.Text = "Held Items:";
        // 
        // CB_HeldItemMode
        // 
        this.CB_HeldItemMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
        this.CB_HeldItemMode.FormattingEnabled = true;
        this.CB_HeldItemMode.Items.AddRange(new object[] {
            "Unchanged",
            "Random (All)",
            "Sensible (Competitive)"});
        this.CB_HeldItemMode.Location = new System.Drawing.Point(76, 9);
        this.CB_HeldItemMode.Name = "CB_HeldItemMode";
        this.CB_HeldItemMode.Size = new System.Drawing.Size(195, 21);
        this.CB_HeldItemMode.TabIndex = 1;
        this.CB_HeldItemMode.SelectedIndexChanged += new System.EventHandler(this.CB_HeldItemMode_SelectedIndexChanged);
        // 
        // L_ItemTiers
        // 
        this.L_ItemTiers.AutoSize = true;
        this.L_ItemTiers.Location = new System.Drawing.Point(6, 41);
        this.L_ItemTiers.Name = "L_ItemTiers";
        this.L_ItemTiers.Size = new System.Drawing.Size(50, 13);
        this.L_ItemTiers.TabIndex = 2;
        this.L_ItemTiers.Text = "Apply to:";
        // 
        // CHK_ItemsBoss
        // 
        this.CHK_ItemsBoss.AutoSize = true;
        this.CHK_ItemsBoss.Checked = true;
        this.CHK_ItemsBoss.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ItemsBoss.Location = new System.Drawing.Point(76, 40);
        this.CHK_ItemsBoss.Name = "CHK_ItemsBoss";
        this.CHK_ItemsBoss.Size = new System.Drawing.Size(60, 17);
        this.CHK_ItemsBoss.TabIndex = 3;
        this.CHK_ItemsBoss.Text = "Bosses";
        this.CHK_ItemsBoss.UseVisualStyleBackColor = true;
        // 
        // CHK_ItemsImportant
        // 
        this.CHK_ItemsImportant.AutoSize = true;
        this.CHK_ItemsImportant.Checked = true;
        this.CHK_ItemsImportant.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ItemsImportant.Location = new System.Drawing.Point(148, 40);
        this.CHK_ItemsImportant.Name = "CHK_ItemsImportant";
        this.CHK_ItemsImportant.Size = new System.Drawing.Size(70, 17);
        this.CHK_ItemsImportant.TabIndex = 4;
        this.CHK_ItemsImportant.Text = "Important";
        this.CHK_ItemsImportant.UseVisualStyleBackColor = true;
        // 
        // CHK_ItemsRegular
        // 
        this.CHK_ItemsRegular.AutoSize = true;
        this.CHK_ItemsRegular.Checked = true;
        this.CHK_ItemsRegular.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ItemsRegular.Location = new System.Drawing.Point(232, 40);
        this.CHK_ItemsRegular.Name = "CHK_ItemsRegular";
        this.CHK_ItemsRegular.Size = new System.Drawing.Size(63, 17);
        this.CHK_ItemsRegular.TabIndex = 5;
        this.CHK_ItemsRegular.Text = "Regular";
        this.CHK_ItemsRegular.UseVisualStyleBackColor = true;
        // 
        // CHK_ItemsConsumable
        // 
        this.CHK_ItemsConsumable.AutoSize = true;
        this.CHK_ItemsConsumable.Location = new System.Drawing.Point(6, 68);
        this.CHK_ItemsConsumable.Name = "CHK_ItemsConsumable";
        this.CHK_ItemsConsumable.Size = new System.Drawing.Size(113, 17);
        this.CHK_ItemsConsumable.TabIndex = 6;
        this.CHK_ItemsConsumable.Text = "Consumables Only";
        this.CHK_ItemsConsumable.UseVisualStyleBackColor = true;
        // 
        // CHK_ItemsHighestOnly
        // 
        this.CHK_ItemsHighestOnly.AutoSize = true;
        this.CHK_ItemsHighestOnly.Location = new System.Drawing.Point(156, 68);
        this.CHK_ItemsHighestOnly.Name = "CHK_ItemsHighestOnly";
        this.CHK_ItemsHighestOnly.Size = new System.Drawing.Size(113, 17);
        this.CHK_ItemsHighestOnly.TabIndex = 7;
        this.CHK_ItemsHighestOnly.Text = "Highest-Level Only";
        this.CHK_ItemsHighestOnly.UseVisualStyleBackColor = true;
        // 
        // Tab_Protect
        // 
        this.Tab_Protect.Controls.Add(this.L_ProtectNote);
        this.Tab_Protect.Controls.Add(this.CHK_ProtOther);
        this.Tab_Protect.Controls.Add(this.CHK_ProtTeamSize);
        this.Tab_Protect.Controls.Add(this.CHK_ProtLevels);
        this.Tab_Protect.Controls.Add(this.CHK_ProtItems);
        this.Tab_Protect.Controls.Add(this.CHK_ProtMoves);
        this.Tab_Protect.Controls.Add(this.CHK_ProtSpecies);
        this.Tab_Protect.Controls.Add(this.B_ConfigProtected);
        this.Tab_Protect.Controls.Add(this.CHK_ProtectEnabled);
        this.Tab_Protect.Location = new System.Drawing.Point(4, 22);
        this.Tab_Protect.Name = "Tab_Protect";
        this.Tab_Protect.Size = new System.Drawing.Size(368, 160);
        this.Tab_Protect.TabIndex = 5;
        this.Tab_Protect.Text = "Protect";
        this.Tab_Protect.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtectEnabled
        // 
        this.CHK_ProtectEnabled.AutoSize = true;
        this.CHK_ProtectEnabled.Checked = true;
        this.CHK_ProtectEnabled.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtectEnabled.Location = new System.Drawing.Point(6, 12);
        this.CHK_ProtectEnabled.Name = "CHK_ProtectEnabled";
        this.CHK_ProtectEnabled.Size = new System.Drawing.Size(116, 17);
        this.CHK_ProtectEnabled.TabIndex = 0;
        this.CHK_ProtectEnabled.Text = "Protect Locked (0)";
        this.CHK_ProtectEnabled.UseVisualStyleBackColor = true;
        this.CHK_ProtectEnabled.CheckedChanged += new System.EventHandler(this.CHK_ProtectEnabled_CheckedChanged);
        // 
        // B_ConfigProtected
        // 
        this.B_ConfigProtected.Location = new System.Drawing.Point(252, 8);
        this.B_ConfigProtected.Name = "B_ConfigProtected";
        this.B_ConfigProtected.Size = new System.Drawing.Size(104, 24);
        this.B_ConfigProtected.TabIndex = 1;
        this.B_ConfigProtected.Text = "Configure...";
        this.B_ConfigProtected.UseVisualStyleBackColor = true;
        this.B_ConfigProtected.Click += new System.EventHandler(this.B_ProtectedList_Click);
        // 
        // CHK_ProtSpecies
        // 
        this.CHK_ProtSpecies.AutoSize = true;
        this.CHK_ProtSpecies.Checked = true;
        this.CHK_ProtSpecies.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtSpecies.Location = new System.Drawing.Point(6, 42);
        this.CHK_ProtSpecies.Name = "CHK_ProtSpecies";
        this.CHK_ProtSpecies.Size = new System.Drawing.Size(105, 17);
        this.CHK_ProtSpecies.TabIndex = 2;
        this.CHK_ProtSpecies.Text = "Species && Forms";
        this.CHK_ProtSpecies.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtMoves
        // 
        this.CHK_ProtMoves.AutoSize = true;
        this.CHK_ProtMoves.Checked = true;
        this.CHK_ProtMoves.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtMoves.Location = new System.Drawing.Point(130, 42);
        this.CHK_ProtMoves.Name = "CHK_ProtMoves";
        this.CHK_ProtMoves.Size = new System.Drawing.Size(72, 17);
        this.CHK_ProtMoves.TabIndex = 3;
        this.CHK_ProtMoves.Text = "Movesets";
        this.CHK_ProtMoves.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtItems
        // 
        this.CHK_ProtItems.AutoSize = true;
        this.CHK_ProtItems.Checked = true;
        this.CHK_ProtItems.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtItems.Location = new System.Drawing.Point(234, 42);
        this.CHK_ProtItems.Name = "CHK_ProtItems";
        this.CHK_ProtItems.Size = new System.Drawing.Size(76, 17);
        this.CHK_ProtItems.TabIndex = 4;
        this.CHK_ProtItems.Text = "Held Items";
        this.CHK_ProtItems.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtLevels
        // 
        this.CHK_ProtLevels.AutoSize = true;
        this.CHK_ProtLevels.Checked = true;
        this.CHK_ProtLevels.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtLevels.Location = new System.Drawing.Point(6, 68);
        this.CHK_ProtLevels.Name = "CHK_ProtLevels";
        this.CHK_ProtLevels.Size = new System.Drawing.Size(57, 17);
        this.CHK_ProtLevels.TabIndex = 5;
        this.CHK_ProtLevels.Text = "Levels";
        this.CHK_ProtLevels.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtTeamSize
        // 
        this.CHK_ProtTeamSize.AutoSize = true;
        this.CHK_ProtTeamSize.Checked = true;
        this.CHK_ProtTeamSize.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtTeamSize.Location = new System.Drawing.Point(130, 68);
        this.CHK_ProtTeamSize.Name = "CHK_ProtTeamSize";
        this.CHK_ProtTeamSize.Size = new System.Drawing.Size(76, 17);
        this.CHK_ProtTeamSize.TabIndex = 6;
        this.CHK_ProtTeamSize.Text = "Team Size";
        this.CHK_ProtTeamSize.UseVisualStyleBackColor = true;
        // 
        // CHK_ProtOther
        // 
        this.CHK_ProtOther.AutoSize = true;
        this.CHK_ProtOther.Checked = true;
        this.CHK_ProtOther.CheckState = System.Windows.Forms.CheckState.Checked;
        this.CHK_ProtOther.Location = new System.Drawing.Point(234, 68);
        this.CHK_ProtOther.Name = "CHK_ProtOther";
        this.CHK_ProtOther.Size = new System.Drawing.Size(87, 17);
        this.CHK_ProtOther.TabIndex = 7;
        this.CHK_ProtOther.Text = "AI / Abils / IVs";
        this.CHK_ProtOther.UseVisualStyleBackColor = true;
        // 
        // L_ProtectNote
        // 
        this.L_ProtectNote.AutoSize = true;
        this.L_ProtectNote.ForeColor = System.Drawing.SystemColors.GrayText;
        this.L_ProtectNote.Location = new System.Drawing.Point(6, 104);
        this.L_ProtectNote.Name = "L_ProtectNote";
        this.L_ProtectNote.Size = new System.Drawing.Size(268, 13);
        this.L_ProtectNote.TabIndex = 8;
        this.L_ProtectNote.Text = "Use Protect or Configure... to lock trainers (no auto-lock).";
        // 
        // RSTE
        // 
        this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
        this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        this.ClientSize = new System.Drawing.Size(656, 352);
        this.Controls.Add(this.TC_trpoke);
        this.Controls.Add(this.L_Team);
        this.Controls.Add(this.PB_Team1);
        this.Controls.Add(this.PB_Team2);
        this.Controls.Add(this.PB_Team3);
        this.Controls.Add(this.PB_Team4);
        this.Controls.Add(this.PB_Team5);
        this.Controls.Add(this.PB_Team6);
        this.Controls.Add(this.CB_TrainerID);
        this.Controls.Add(this.TC_trdata);
        this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.Name = "RSTE";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Trainer Editor";
        this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.IsFormClosing);
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team1)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team2)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team3)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team4)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team5)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.PB_Team6)).EndInit();
        this.mnuVSD.ResumeLayout(false);
        this.TC_trpoke.ResumeLayout(false);
        this.Tab_Main.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)(this.NUD_Level)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_IVs)).EndInit();
        this.Tab_Moves.ResumeLayout(false);
        this.GB_Moves.ResumeLayout(false);
        this.TC_trdata.ResumeLayout(false);
        this.Tab_Trainer.ResumeLayout(false);
        this.Tab_Trainer.PerformLayout();
        this.GB_Flags.ResumeLayout(false);
        this.GB_Flags.PerformLayout();
        this.Tab_Rand.ResumeLayout(false);
        this.TC_rand.ResumeLayout(false);
        this.Tab_PKM1.ResumeLayout(false);
        this.Tab_PKM1.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_LevelBoost)).EndInit();
        this.Tab_PKM2.ResumeLayout(false);
        this.Tab_PKM2.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_ForceHighPower)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_Damage)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_STAB)).EndInit();
        this.Tab_Trainer1.ResumeLayout(false);
        this.Tab_Trainer1.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_RMin)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_RMax)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_GiftPercent)).EndInit();
        this.Tab_Rules.ResumeLayout(false);
        this.Tab_Rules.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddBoss)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddImportant)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_AddRegular)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_EarlyWGLevel)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_E4Unique)).EndInit();
        ((System.ComponentModel.ISupportInitialize)(this.NUD_ForceFullyEvolved)).EndInit();
        this.Tab_Items.ResumeLayout(false);
        this.Tab_Items.PerformLayout();
        this.Tab_Protect.ResumeLayout(false);
        this.Tab_Protect.PerformLayout();
        this.ResumeLayout(false);
    }

    #endregion

    private System.Windows.Forms.ComboBox CB_TrainerID;
    private System.Windows.Forms.Label L_Team;
    private System.Windows.Forms.PictureBox PB_Team1;
    private System.Windows.Forms.PictureBox PB_Team2;
    private System.Windows.Forms.PictureBox PB_Team3;
    private System.Windows.Forms.PictureBox PB_Team4;
    private System.Windows.Forms.PictureBox PB_Team5;
    private System.Windows.Forms.PictureBox PB_Team6;
    private System.Windows.Forms.ContextMenuStrip mnuVSD;
    private System.Windows.Forms.ToolStripMenuItem mnuView;
    private System.Windows.Forms.ToolStripMenuItem mnuSet;
    private System.Windows.Forms.ToolStripMenuItem mnuDelete;
    private System.Windows.Forms.TabControl TC_trpoke;
    private System.Windows.Forms.TabPage Tab_Main;
    private System.Windows.Forms.Label L_Species;
    private System.Windows.Forms.ComboBox CB_Species;
    private System.Windows.Forms.Label L_Forme;
    private System.Windows.Forms.ComboBox CB_Forme;
    private System.Windows.Forms.Label L_Level;
    private System.Windows.Forms.NumericUpDown NUD_Level;
    private System.Windows.Forms.Label L_Ability;
    private System.Windows.Forms.ComboBox CB_Ability;
    private System.Windows.Forms.Label L_Item;
    private System.Windows.Forms.ComboBox CB_Item;
    private System.Windows.Forms.Label L_ItemDisabledNote;
    private System.Windows.Forms.Label L_IVs;
    private System.Windows.Forms.NumericUpDown NUD_IVs;
    private System.Windows.Forms.Label L_Gender;
    private System.Windows.Forms.ComboBox CB_Gender;
    private System.Windows.Forms.TabPage Tab_Moves;
    private System.Windows.Forms.Button B_Clear;
    private System.Windows.Forms.Button B_CurrentAttack;
    private System.Windows.Forms.Button B_HighAttack;
    private System.Windows.Forms.GroupBox GB_Moves;
    private System.Windows.Forms.ComboBox CB_Move1;
    private System.Windows.Forms.ComboBox CB_Move2;
    private System.Windows.Forms.ComboBox CB_Move3;
    private System.Windows.Forms.ComboBox CB_Move4;
    private System.Windows.Forms.Label L_MovesDisabledNote;
    private System.Windows.Forms.TabControl TC_trdata;
    private System.Windows.Forms.TabPage Tab_Trainer;
    private System.Windows.Forms.Label L_Trainer_Class;
    private System.Windows.Forms.ComboBox CB_Trainer_Class;
    private System.Windows.Forms.Label L_Battle_Type;
    private System.Windows.Forms.ComboBox CB_Battle_Type;
    private System.Windows.Forms.Label L_AI;
    private System.Windows.Forms.ComboBox CB_AI;
    private System.Windows.Forms.Label L_Money;
    private System.Windows.Forms.ComboBox CB_Money;
    private System.Windows.Forms.Label L_TPrize;
    private System.Windows.Forms.ComboBox CB_Prize;
    private System.Windows.Forms.Label L_Item_1;
    private System.Windows.Forms.ComboBox CB_Item_1;
    private System.Windows.Forms.Label L_Item_2;
    private System.Windows.Forms.ComboBox CB_Item_2;
    private System.Windows.Forms.Label L_Item_3;
    private System.Windows.Forms.ComboBox CB_Item_3;
    private System.Windows.Forms.Label L_Item_4;
    private System.Windows.Forms.ComboBox CB_Item_4;
    private System.Windows.Forms.GroupBox GB_Flags;
    private System.Windows.Forms.CheckBox checkBox_Moves;
    private System.Windows.Forms.CheckBox checkBox_Item;
    private System.Windows.Forms.CheckBox checkBox_Healer;
    private System.Windows.Forms.CheckBox CHK_ProtectTrainer;
    private System.Windows.Forms.Button B_ProtectedList;
    private System.Windows.Forms.TabPage Tab_Rand;
    private System.Windows.Forms.Button B_Randomize;
    private System.Windows.Forms.Button B_Dump;
    private System.Windows.Forms.TabControl TC_rand;
    private System.Windows.Forms.TabPage Tab_PKM1;
    private System.Windows.Forms.CheckBox CHK_G1;
    private System.Windows.Forms.CheckBox CHK_G2;
    private System.Windows.Forms.CheckBox CHK_G3;
    private System.Windows.Forms.CheckBox CHK_G4;
    private System.Windows.Forms.CheckBox CHK_G5;
    private System.Windows.Forms.CheckBox CHK_G6;
    private System.Windows.Forms.CheckBox CHK_L;
    private System.Windows.Forms.CheckBox CHK_E;
    private System.Windows.Forms.CheckBox CHK_RandomPKM;
    private System.Windows.Forms.CheckBox CHK_BST;
    private System.Windows.Forms.CheckBox CHK_Level;
    private System.Windows.Forms.NumericUpDown NUD_LevelBoost;
    private System.Windows.Forms.TabPage Tab_PKM2;
    private System.Windows.Forms.Label L_Moves;
    private System.Windows.Forms.ComboBox CB_Moves;
    private System.Windows.Forms.CheckBox CHK_ForceHighPower;
    private System.Windows.Forms.NumericUpDown NUD_ForceHighPower;
    private System.Windows.Forms.CheckBox CHK_Damage;
    private System.Windows.Forms.NumericUpDown NUD_Damage;
    private System.Windows.Forms.CheckBox CHK_STAB;
    private System.Windows.Forms.NumericUpDown NUD_STAB;
    private System.Windows.Forms.CheckBox CHK_NoFixedDamage;
    private System.Windows.Forms.CheckBox CHK_RandomAbilities;
    private System.Windows.Forms.CheckBox CHK_MaxDiffPKM;
    private System.Windows.Forms.CheckBox CHK_MaxAI;
    private System.Windows.Forms.TabPage Tab_Trainer1;
    private System.Windows.Forms.CheckBox CHK_RandomClass;
    private System.Windows.Forms.CheckBox CHK_IgnoreSpecialClass;
    private System.Windows.Forms.CheckBox CHK_OnlySingles;
    private System.Windows.Forms.CheckBox CHK_TypeTheme;
    private System.Windows.Forms.CheckBox CHK_GymTrainers;
    private System.Windows.Forms.CheckBox CHK_GymE4Only;
    private System.Windows.Forms.CheckBox CHK_RandomMegaForm;
    private System.Windows.Forms.CheckBox CHK_StoryMEvos;
    private System.Windows.Forms.Label L_MinPKM;
    private System.Windows.Forms.NumericUpDown NUD_RMin;
    private System.Windows.Forms.Label L_MaxPKM;
    private System.Windows.Forms.NumericUpDown NUD_RMax;
    private System.Windows.Forms.CheckBox CHK_RandomGift;
    private System.Windows.Forms.NumericUpDown NUD_GiftPercent;
    private System.Windows.Forms.Label L_GiftPct;
    private System.Windows.Forms.CheckBox CHK_RivalCarriesStarter;
    private System.Windows.Forms.TabPage Tab_Rules;
    private System.Windows.Forms.Label L_AddPKM;
    private System.Windows.Forms.Label L_AddBoss;
    private System.Windows.Forms.NumericUpDown NUD_AddBoss;
    private System.Windows.Forms.Label L_AddImp;
    private System.Windows.Forms.NumericUpDown NUD_AddImportant;
    private System.Windows.Forms.Label L_AddReg;
    private System.Windows.Forms.NumericUpDown NUD_AddRegular;
    private System.Windows.Forms.CheckBox CHK_NoEarlyWG;
    private System.Windows.Forms.NumericUpDown NUD_EarlyWGLevel;
    private System.Windows.Forms.CheckBox CHK_AvoidDuplicates;
    private System.Windows.Forms.CheckBox CHK_DiverseTypes;
    private System.Windows.Forms.CheckBox CHK_NoPrematureEvos;
    private System.Windows.Forms.Label L_E4Unique;
    private System.Windows.Forms.NumericUpDown NUD_E4Unique;
    private System.Windows.Forms.Label L_EvoMode;
    private System.Windows.Forms.ComboBox CB_EvoMode;
    private System.Windows.Forms.NumericUpDown NUD_ForceFullyEvolved;
    private System.Windows.Forms.TabPage Tab_Items;
    private System.Windows.Forms.Label L_HeldItemMode;
    private System.Windows.Forms.ComboBox CB_HeldItemMode;
    private System.Windows.Forms.Label L_ItemTiers;
    private System.Windows.Forms.CheckBox CHK_ItemsBoss;
    private System.Windows.Forms.CheckBox CHK_ItemsImportant;
    private System.Windows.Forms.CheckBox CHK_ItemsRegular;
    private System.Windows.Forms.CheckBox CHK_ItemsConsumable;
    private System.Windows.Forms.CheckBox CHK_ItemsHighestOnly;
    private System.Windows.Forms.TabPage Tab_Protect;
    private System.Windows.Forms.CheckBox CHK_ProtectEnabled;
    private System.Windows.Forms.Button B_ConfigProtected;
    private System.Windows.Forms.CheckBox CHK_ProtSpecies;
    private System.Windows.Forms.CheckBox CHK_ProtMoves;
    private System.Windows.Forms.CheckBox CHK_ProtItems;
    private System.Windows.Forms.CheckBox CHK_ProtLevels;
    private System.Windows.Forms.CheckBox CHK_ProtTeamSize;
    private System.Windows.Forms.CheckBox CHK_ProtOther;
    private System.Windows.Forms.Label L_ProtectNote;
}
