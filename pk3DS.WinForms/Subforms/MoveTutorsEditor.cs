using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class MoveTutorsEditor : Form
{
    private sealed class ComboMoveItem(ushort id, string text)
    {
        public ushort Id { get; } = id;
        public string Text { get; } = text;
    }

    private readonly EditorSession session;
    private readonly MoveTutorHandler handler;
    private readonly (ushort Move, ushort BP)[] initialSlots;
    private readonly List<MoveTutorSlot> slots;
    private readonly string[] moveNames;
    private readonly List<MoveTutorMoveInfo> validMoves;
    private readonly HashSet<int> validMoveIds;
    private HashSet<int> excludedMoves;

    private readonly Label L_Summary;
    private readonly Label L_Warning;
    private readonly ComboBox CB_Location;
    private readonly GroupBox GB_Randomizer;
    private readonly GroupBox GB_Compat;

    private readonly CheckBox CHK_AvoidTMs;
    private readonly CheckBox CHK_ForceGoodDamaging;
    private readonly NumericUpDown NUD_GoodDamagingPct;
    private readonly CheckBox CHK_ExcludeMoves;
    private readonly Button B_ConfigureExcluded;
    private readonly CheckBox CHK_SetFixedBP;
    private readonly NumericUpDown NUD_FixedBP;

    private readonly RadioButton RB_CompatUnchanged;
    private readonly RadioButton RB_CompatSameType;
    private readonly RadioButton RB_CompatRandom;
    private readonly RadioButton RB_CompatFull;
    private readonly CheckBox CHK_FollowEvos;

    private readonly DataGridView DGV_Tutors;
    private readonly DataGridViewComboBoxColumn COL_Move;
    private readonly Button B_Randomize;
    private readonly Button B_Reset;
    private readonly Button B_Save;
    private readonly Button B_Cancel;

    private bool isPopulatingGrid;

    private string PresetsDirectory => Path.Combine(Application.StartupPath, "MoveTutorPresets");
    private string LastExcludedPath => Path.Combine(PresetsDirectory, $"last_excluded_{handler.GameKey}.txt");

    public MoveTutorsEditor()
    {
        Name = "MoveTutorsEditor";
        Text = "Move Tutors Editor & Randomizer";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(780, 560);
        Size = new Size(860, 640);

        moveNames = Main.Config.GetText(TextName.MoveNames);
        handler = new MoveTutorHandler(Main.Config, Main.RomFSPath, Main.ExeFSPath);

        try
        {
            slots = handler.Load();
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Could not load Move Tutors.", ex.Message);
            Dispose();
            return;
        }
        initialSlots = slots.Select(s => (s.CurrentMove, s.CurrentBP)).ToArray();

        validMoves = handler.GetValidMoveInfos();
        validMoveIds = [.. validMoves.Select(m => (int)m.Id)];

        excludedMoves = File.Exists(LastExcludedPath)
            ? MoveTutorsExclusionForm.ReadExcludedFile(LastExcludedPath, validMoveIds)
            : handler.GetDefaultBrokenMoves();

        var summaryFont = new Font(Font, FontStyle.Bold);
        L_Summary = new Label
        {
            AutoSize = true,
            Location = new Point(12, 12),
            Font = summaryFont,
        };
        Disposed += (_, _) => summaryFont.Dispose();

        var lblLocation = new Label
        {
            Text = "Location:",
            AutoSize = true,
            Location = new Point(628, 12),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        CB_Location = new ComboBox
        {
            Location = new Point(686, 8),
            Size = new Size(146, 23),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        CB_Location.Items.Add("All Locations");
        CB_Location.Items.AddRange(handler.LocationNames);
        CB_Location.SelectedIndex = 0;
        CB_Location.SelectedIndexChanged += (_, _) => PopulateGrid();

        L_Warning = new Label
        {
            AutoSize = true,
            Location = new Point(12, 34),
            ForeColor = Color.DarkOrange,
        };

        GB_Randomizer = new GroupBox
        {
            Text = "Randomizer Options",
            Location = new Point(12, 56),
            Size = new Size(430, 126),
        };

        CHK_AvoidTMs = new CheckBox
        {
            Name = "CHK_AvoidTMs",
            Text = "Avoid current TMs/HMs",
            AutoSize = true,
            Location = new Point(12, 22),
            Checked = true,
        };

        CHK_ForceGoodDamaging = new CheckBox
        {
            Name = "CHK_ForceGoodDamaging",
            Text = "Force Good Damaging Moves (%)",
            AutoSize = true,
            Location = new Point(12, 47),
        };
        NUD_GoodDamagingPct = new NumericUpDown
        {
            Name = "NUD_GoodDamagingPct",
            Location = new Point(226, 44),
            Size = new Size(56, 23),
            Minimum = 0,
            Maximum = 100,
            Value = 50,
            Enabled = false,
        };
        CHK_ForceGoodDamaging.CheckedChanged += (_, _) => NUD_GoodDamagingPct.Enabled = CHK_ForceGoodDamaging.Checked;

        CHK_ExcludeMoves = new CheckBox
        {
            Name = "CHK_ExcludeMoves",
            AutoSize = true,
            Location = new Point(12, 73),
            Checked = true,
        };
        B_ConfigureExcluded = new Button
        {
            Text = "Configure...",
            Location = new Point(328, 69),
            Size = new Size(90, 23),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        B_ConfigureExcluded.Click += B_ConfigureExcluded_Click;
        CHK_ExcludeMoves.CheckedChanged += (_, _) => B_ConfigureExcluded.Enabled = CHK_ExcludeMoves.Checked;

        CHK_SetFixedBP = new CheckBox
        {
            Name = "CHK_SetFixedBP",
            Text = "Set All BP Cost (unlocked rows)",
            AutoSize = true,
            Location = new Point(12, 98),
        };
        NUD_FixedBP = new NumericUpDown
        {
            Name = "NUD_FixedBP",
            Location = new Point(226, 95),
            Size = new Size(56, 23),
            Minimum = 0,
            Maximum = 999,
            Value = 4,
            Enabled = false,
        };
        CHK_SetFixedBP.CheckedChanged += (_, _) => NUD_FixedBP.Enabled = CHK_SetFixedBP.Checked;

        GB_Randomizer.Controls.AddRange(
        [
            CHK_AvoidTMs,
            CHK_ForceGoodDamaging, NUD_GoodDamagingPct,
            CHK_ExcludeMoves, B_ConfigureExcluded,
            CHK_SetFixedBP, NUD_FixedBP,
        ]);

        GB_Compat = new GroupBox
        {
            Text = "Move Tutor Compatibility (Personal)",
            Location = new Point(450, 56),
            Size = new Size(382, 126),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
        };

        RB_CompatUnchanged = new RadioButton
        {
            Name = "RB_CompatUnchanged",
            Text = "Unchanged (keep current Pokémon compatibility)",
            AutoSize = true,
            Location = new Point(12, 22),
            Checked = true,
        };
        RB_CompatSameType = new RadioButton
        {
            Name = "RB_CompatSameType",
            Text = "Random (Prefer Same Type)",
            AutoSize = true,
            Location = new Point(12, 44),
        };
        RB_CompatRandom = new RadioButton
        {
            Name = "RB_CompatRandom",
            Text = "Random (Completely)",
            AutoSize = true,
            Location = new Point(12, 66),
        };
        RB_CompatFull = new RadioButton
        {
            Name = "RB_CompatFull",
            Text = "Full Compatibility (all Pokémon learn all)",
            AutoSize = true,
            Location = new Point(12, 88),
        };
        CHK_FollowEvos = new CheckBox
        {
            Name = "CHK_FollowEvos",
            Text = "Follow Evolutions",
            AutoSize = true,
            Location = new Point(236, 55),
            Checked = true,
            Enabled = false,
        };

        EventHandler compatChanged = (_, _) =>
            CHK_FollowEvos.Enabled = RB_CompatSameType.Checked || RB_CompatRandom.Checked;
        RB_CompatUnchanged.CheckedChanged += compatChanged;
        RB_CompatSameType.CheckedChanged += compatChanged;
        RB_CompatRandom.CheckedChanged += compatChanged;
        RB_CompatFull.CheckedChanged += compatChanged;

        GB_Compat.Controls.AddRange(
        [
            RB_CompatUnchanged, RB_CompatSameType, RB_CompatRandom, RB_CompatFull, CHK_FollowEvos,
        ]);

        DGV_Tutors = new DataGridView
        {
            Location = new Point(12, 190),
            Size = new Size(820, 360),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            EditMode = DataGridViewEditMode.EditOnEnter,
        };

        var colLock = new DataGridViewCheckBoxColumn
        {
            HeaderText = "Lock",
            ToolTipText = "Protect row from Randomize",
            FillWeight = 8,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        var colIndex = new DataGridViewTextBoxColumn
        {
            HeaderText = "#",
            ReadOnly = true,
            FillWeight = 8,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        colIndex.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

        var colLocation = new DataGridViewTextBoxColumn
        {
            HeaderText = "Location",
            ReadOnly = true,
            FillWeight = 22,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        var colOriginal = new DataGridViewTextBoxColumn
        {
            HeaderText = "Original Move",
            ReadOnly = true,
            FillWeight = 24,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var comboItems = BuildMoveComboItems();
        COL_Move = new DataGridViewComboBoxColumn
        {
            HeaderText = "Move",
            DataSource = comboItems,
            DisplayMember = nameof(ComboMoveItem.Text),
            ValueMember = nameof(ComboMoveItem.Id),
            ValueType = typeof(ushort),
            FlatStyle = FlatStyle.Flat,
            FillWeight = 30,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };

        var colBP = new DataGridViewTextBoxColumn
        {
            HeaderText = "BP",
            FillWeight = 8,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        };
        colBP.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

        DGV_Tutors.Columns.AddRange(colLock, colIndex, colLocation, colOriginal, COL_Move, colBP);
        DGV_Tutors.CurrentCellDirtyStateChanged += DGV_Tutors_CurrentCellDirtyStateChanged;
        DGV_Tutors.CellValueChanged += DGV_Tutors_CellValueChanged;
        DGV_Tutors.DataError += (_, e) => e.ThrowException = false;

        B_Randomize = new Button
        {
            Text = "Randomize",
            Location = new Point(12, 560),
            Size = new Size(120, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };
        B_Randomize.Click += B_Randomize_Click;

        B_Reset = new Button
        {
            Text = "Reset",
            Location = new Point(140, 560),
            Size = new Size(90, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
        };

        B_Save = new Button
        {
            Text = "Save",
            Location = new Point(666, 560),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        B_Cancel = new Button
        {
            Text = "Cancel",
            Location = new Point(752, 560),
            Size = new Size(80, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        Controls.AddRange(
        [
            L_Summary, lblLocation, CB_Location, L_Warning,
            GB_Randomizer, GB_Compat, DGV_Tutors,
            B_Randomize, B_Reset, B_Save, B_Cancel,
        ]);

        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            B_Reset,
            hasChanges: HasUnsavedChanges,
            onSave: SaveChanges,
            onReset: ResetChanges,
            onBeforeClose: () =>
            {
                RandSettings.SetFormSettings(this, GB_Randomizer.Controls);
                RandSettings.SetFormSettings(this, GB_Compat.Controls);
            },
            saveTargetDescription: "Writes updated Move Tutor moves, BP costs, and compatibility to the ROM.",
            wireSaveCancelClicks: true,
            wireResetClick: true);

        RandSettings.GetFormSettings(this, GB_Randomizer.Controls);
        RandSettings.GetFormSettings(this, GB_Compat.Controls);
        B_ConfigureExcluded.Enabled = CHK_ExcludeMoves.Checked;
        NUD_GoodDamagingPct.Enabled = CHK_ForceGoodDamaging.Checked;
        NUD_FixedBP.Enabled = CHK_SetFixedBP.Checked;
        CHK_FollowEvos.Enabled = RB_CompatSameType.Checked || RB_CompatRandom.Checked;
        if (!handler.HasTMsLoaded)
        {
            CHK_AvoidTMs.Checked = false;
            CHK_AvoidTMs.Enabled = false;
        }

        var tip = new ToolTip();
        Disposed += (_, _) => tip.Dispose();
        tip.SetToolTip(CHK_AvoidTMs, "Avoids assigning moves that are already taught by current TMs/HMs in code.bin.");
        tip.SetToolTip(CHK_ForceGoodDamaging, "Guarantees at least this percentage of randomized tutor moves are strong damaging moves (Power >= 60, Accuracy >= 85).");
        tip.SetToolTip(CHK_ExcludeMoves, "Excludes the selected moves from the tutor randomizer pool.");
        tip.SetToolTip(B_ConfigureExcluded, "Opens the interactive list to customize excluded tutor moves and load/save presets.");
        tip.SetToolTip(CHK_SetFixedBP, "Sets a uniform BP cost on all unlocked Move Tutor rows when randomizing.");
        tip.SetToolTip(RB_CompatUnchanged, "Leaves every Pokémon's Personal tutor compatibility flags untouched.");
        tip.SetToolTip(RB_CompatSameType, "Randomizes tutor compatibility favoring STAB (90%), Normal (50%), and other types (25%).");
        tip.SetToolTip(RB_CompatRandom, "Randomizes tutor compatibility with an independent 50% chance per Pokémon.");
        tip.SetToolTip(RB_CompatFull, "Allows every Pokémon to learn every Move Tutor move.");
        tip.SetToolTip(CHK_FollowEvos, "Evolved Pokémon inherit all tutor compatibility from their pre-evolutions.");

        UpdateExclusionLabel();
        UpdateSummary();
        PopulateGrid();
    }

    private List<ComboMoveItem> BuildMoveComboItems()
    {
        var seen = new HashSet<ushort>();
        var items = new List<ComboMoveItem>();

        foreach (var m in validMoves)
        {
            if (seen.Add(m.Id))
                items.Add(new ComboMoveItem(m.Id, m.Name));
        }

        // Ensure any currently-present move IDs (even custom/legacy) are selectable without DataError
        foreach (var s in slots)
        {
            if (seen.Add(s.OriginalMove))
                items.Add(new ComboMoveItem(s.OriginalMove, GetMoveName(s.OriginalMove)));
            if (seen.Add(s.CurrentMove))
                items.Add(new ComboMoveItem(s.CurrentMove, GetMoveName(s.CurrentMove)));
        }

        return items;
    }

    private string GetMoveName(ushort moveId)
    {
        if (moveId < moveNames.Length && !string.IsNullOrWhiteSpace(moveNames[moveId]))
            return moveNames[moveId];
        return $"Move #{moveId}";
    }

    private void UpdateExclusionLabel()
    {
        CHK_ExcludeMoves.Text = $"Exclude Selected Moves ({excludedMoves.Count})";
    }

    private void UpdateSummary()
    {
        int paired = slots.Count(s => s.IsPaired);
        L_Summary.Text = handler.GameKey == "ORAS"
            ? $"ORAS — {slots.Count} Battle Resort Move Tutors ({paired}/{slots.Count} Shop + Compatibility paired)"
            : $"USUM — {slots.Count} Beach && Battle Tree Move Tutors ({paired}/{slots.Count} Shop.cro + code.bin paired)";

        var warnings = new List<string>();
        if (handler.UnpairedCount > 0)
            warnings.Add($"{handler.UnpairedCount} slot(s) could not pair Shop and Compatibility tables 1-to-1.");
        if (!handler.HasTMsLoaded)
            warnings.Add("Could not read current TMs/HMs from code.bin; Avoid current TMs/HMs has no effect.");

        L_Warning.Text = string.Join(" ", warnings);
        L_Warning.Visible = warnings.Count > 0;
    }

    private void PopulateGrid()
    {
        isPopulatingGrid = true;
        DGV_Tutors.SuspendLayout();
        try
        {
            DGV_Tutors.Rows.Clear();
            int locFilter = CB_Location.SelectedIndex - 1; // -1 = All Locations

            foreach (var slot in slots)
            {
                if (locFilter >= 0 && slot.LocationIndex != locFilter)
                    continue;

                int rowIdx = DGV_Tutors.Rows.Add(
                    slot.IsLocked,
                    slot.Index + 1,
                    slot.LocationName,
                    GetMoveName(slot.OriginalMove),
                    slot.CurrentMove,
                    slot.CurrentBP.ToString());

                var row = DGV_Tutors.Rows[rowIdx];
                row.Tag = slot;
                ApplyRowStyle(row, slot);
            }
        }
        finally
        {
            DGV_Tutors.ResumeLayout();
            isPopulatingGrid = false;
        }
    }

    private static void ApplyRowStyle(DataGridViewRow row, MoveTutorSlot slot)
    {
        bool changed = slot.CurrentMove != slot.OriginalMove || slot.CurrentBP != slot.OriginalBP;
        Color back = slot.IsLocked
            ? Color.FromArgb(255, 248, 225)
            : changed ? Color.FromArgb(232, 244, 255) : SystemColors.Window;
        row.DefaultCellStyle.BackColor = back;
    }

    private void DGV_Tutors_CurrentCellDirtyStateChanged(object sender, EventArgs e)
    {
        if (DGV_Tutors.IsCurrentCellDirty && DGV_Tutors.CurrentCell is DataGridViewCheckBoxCell or DataGridViewComboBoxCell)
            DGV_Tutors.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void DGV_Tutors_CellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        if (isPopulatingGrid || e.RowIndex < 0)
            return;

        var row = DGV_Tutors.Rows[e.RowIndex];
        if (row.Tag is not MoveTutorSlot slot)
            return;

        if (e.ColumnIndex == 0) // Lock
        {
            slot.IsLocked = row.Cells[0].Value is bool b && b;
            ApplyRowStyle(row, slot);
        }
        else if (e.ColumnIndex == 4) // Move
        {
            if (row.Cells[4].Value is ushort moveId)
            {
                slot.CurrentMove = moveId;
                ApplyRowStyle(row, slot);
            }
        }
        else if (e.ColumnIndex == 5) // BP
        {
            string raw = row.Cells[5].Value?.ToString()?.Trim() ?? string.Empty;
            if (ushort.TryParse(raw, out ushort bp) && bp <= 999)
            {
                slot.CurrentBP = bp;
                ApplyRowStyle(row, slot);
            }
            else
            {
                isPopulatingGrid = true;
                row.Cells[5].Value = slot.CurrentBP.ToString();
                isPopulatingGrid = false;
            }
        }
    }

    private MoveTutorCompatibilityMode GetSelectedCompatMode()
    {
        if (RB_CompatSameType.Checked)
            return MoveTutorCompatibilityMode.PreferSameType;
        if (RB_CompatRandom.Checked)
            return MoveTutorCompatibilityMode.RandomCompletely;
        if (RB_CompatFull.Checked)
            return MoveTutorCompatibilityMode.Full;
        return MoveTutorCompatibilityMode.Unchanged;
    }

    private void B_ConfigureExcluded_Click(object sender, EventArgs e)
    {
        using var dlg = new MoveTutorsExclusionForm(
            validMoves,
            excludedMoves,
            handler.GetDefaultBrokenMoves(),
            handler.GetQuickToggleGroups(),
            PresetsDirectory);

        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            excludedMoves = dlg.ExcludedMoves;
            MoveTutorsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedMoves, validMoves);
            UpdateExclusionLabel();
        }
    }

    private void B_Randomize_Click(object sender, EventArgs e)
    {
        DGV_Tutors.EndEdit();
        var opts = new MoveTutorRandomizerOptions
        {
            AvoidTMsHMs = CHK_AvoidTMs.Checked,
            ForceGoodDamaging = CHK_ForceGoodDamaging.Checked,
            GoodDamagingPercent = (int)NUD_GoodDamagingPct.Value,
            ExcludeSelectedMoves = CHK_ExcludeMoves.Checked,
            CustomExcludedMoves = excludedMoves,
            SetFixedBP = CHK_SetFixedBP.Checked,
            FixedBPValue = (ushort)NUD_FixedBP.Value,
        };

        try
        {
            handler.Randomize(slots, opts);
            PopulateGrid();
        }
        catch (InvalidOperationException ex)
        {
            WinFormsUtil.Alert(ex.Message);
        }
    }

    private bool HasUnsavedChanges()
    {
        DGV_Tutors.EndEdit();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].CurrentMove != initialSlots[i].Move || slots[i].CurrentBP != initialSlots[i].BP)
                return true;
        }
        return false;
    }

    private void ResetChanges()
    {
        DGV_Tutors.EndEdit();
        foreach (var slot in slots)
        {
            slot.CurrentMove = slot.OriginalMove;
            slot.CurrentBP = slot.OriginalBP;
        }
        PopulateGrid();
    }

    private void SaveChanges()
    {
        DGV_Tutors.EndEdit();
        var compatMode = GetSelectedCompatMode();
        bool followEvos = CHK_FollowEvos.Checked;
        handler.Save(slots, compatMode, followEvos);
        MoveTutorsExclusionForm.WriteExcludedFile(LastExcludedPath, excludedMoves, validMoves);
    }
}
