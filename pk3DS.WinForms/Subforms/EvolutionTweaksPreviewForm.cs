using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using pk3DS.Core.Randomizers;

namespace pk3DS.WinForms;

public sealed class EvolutionTweaksPreviewForm : Form
{
    private readonly EvolutionTweakPreviewResult preview;
    private readonly Action<int> jumpToSpecies;
    private readonly List<EvolutionTweakCategory?> filterCategories = [];

    public ComboBox CB_CategoryFilter { get; }
    public TextBox TB_Search { get; }
    public Label L_Summary { get; }
    public DataGridView DGV_Changes { get; }

    public EvolutionTweaksPreviewForm(EvolutionTweakPreviewResult preview, Action<int> jumpToSpecies = null)
    {
        this.preview = preview ?? throw new ArgumentNullException(nameof(preview));
        this.jumpToSpecies = jumpToSpecies;

        Name = nameof(EvolutionTweaksPreviewForm);
        Text = "Evolution Tweaks Preview";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Size = new Size(860, 540);
        MinimumSize = new Size(680, 380);

        var lFilter = new Label
        {
            Name = "L_CategoryFilter",
            Text = "Filter:",
            AutoSize = true,
            Location = new Point(12, 15),
        };

        CB_CategoryFilter = new ComboBox
        {
            Name = "CB_CategoryFilter",
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(52, 11),
            Size = new Size(210, 21),
        };
        PopulateFilterItems();
        CB_CategoryFilter.SelectedIndexChanged += (_, _) => ApplyFilter();

        var lSearch = new Label
        {
            Name = "L_Search",
            Text = "Search:",
            AutoSize = true,
            Location = new Point(276, 15),
        };

        TB_Search = new TextBox
        {
            Name = "TB_Search",
            Location = new Point(326, 12),
            Size = new Size(210, 20),
        };
        TB_Search.TextChanged += (_, _) => ApplyFilter();

        L_Summary = new Label
        {
            Name = "L_Summary",
            Location = new Point(12, 40),
            Size = new Size(820, 20),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            Text = $"Affected Pokémon: {preview.AffectedPokemonCount} | Total changes: {preview.Changes.Count} | Friendship: {preview.FriendshipStatus}",
        };

        DGV_Changes = new DataGridView
        {
            Name = "DGV_Changes",
            Location = new Point(12, 66),
            Size = new Size(820, 388),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };

        var colIdx = new DataGridViewTextBoxColumn
        {
            Name = "Col_Slot",
            HeaderText = "Slot",
            FillWeight = 8,
            MinimumWidth = 44,
        };
        var colPokemon = new DataGridViewTextBoxColumn
        {
            Name = "Col_Pokemon",
            HeaderText = "Pokémon",
            FillWeight = 22,
            MinimumWidth = 130,
        };
        var colType = new DataGridViewTextBoxColumn
        {
            Name = "Col_Type",
            HeaderText = "Change Type",
            FillWeight = 20,
            MinimumWidth = 120,
        };
        var colBefore = new DataGridViewTextBoxColumn
        {
            Name = "Col_Before",
            HeaderText = "Before",
            FillWeight = 25,
            MinimumWidth = 150,
        };
        var colAfter = new DataGridViewTextBoxColumn
        {
            Name = "Col_After",
            HeaderText = "After",
            FillWeight = 25,
            MinimumWidth = 150,
        };

        DGV_Changes.Columns.AddRange([colIdx, colPokemon, colType, colBefore, colAfter]);
        DGV_Changes.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                TryJumpRow(e.RowIndex);
        };

        var lHint = new Label
        {
            Name = "L_Hint",
            AutoSize = true,
            ForeColor = SystemColors.GrayText,
            Location = new Point(12, 468),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
            Text = "Tip: double-click any Pokémon row to jump directly to it in the Evolution Editor.",
        };

        var bClose = new Button
        {
            Name = "B_Close",
            Text = "Close",
            Location = new Point(742, 463),
            Size = new Size(90, 26),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            UseVisualStyleBackColor = true,
            DialogResult = DialogResult.Cancel,
        };

        CancelButton = bClose;
        Controls.AddRange([lFilter, CB_CategoryFilter, lSearch, TB_Search, L_Summary, DGV_Changes, lHint, bClose]);
        ApplyFilter();
    }

    private void PopulateFilterItems()
    {
        filterCategories.Clear();
        CB_CategoryFilter.Items.Clear();

        filterCategories.Add(null);
        CB_CategoryFilter.Items.Add($"All Changes ({preview.Changes.Count})");

        foreach (EvolutionTweakCategory cat in Enum.GetValues(typeof(EvolutionTweakCategory)))
        {
            int count = preview.Changes.Count(c => c.Category == cat);
            if (count <= 0)
                continue;
            filterCategories.Add(cat);
            CB_CategoryFilter.Items.Add($"{EvolutionRandomizer.GetCategoryLabel(cat)} ({count})");
        }

        CB_CategoryFilter.SelectedIndex = 0;
    }

    public void SelectCategoryFilter(EvolutionTweakCategory? category)
    {
        int idx = filterCategories.IndexOf(category);
        if (idx >= 0)
            CB_CategoryFilter.SelectedIndex = idx;
    }

    public void ApplyFilter()
    {
        EvolutionTweakCategory? selectedCat = CB_CategoryFilter.SelectedIndex >= 0 && CB_CategoryFilter.SelectedIndex < filterCategories.Count
            ? filterCategories[CB_CategoryFilter.SelectedIndex]
            : null;
        string query = (TB_Search.Text ?? string.Empty).Trim();

        var rows = preview.Changes.Where(c =>
            (!selectedCat.HasValue || c.Category == selectedCat.Value)
            && (query.Length == 0
                || c.SpeciesName.Contains(query, StringComparison.OrdinalIgnoreCase)
                || c.BeforeText.Contains(query, StringComparison.OrdinalIgnoreCase)
                || c.AfterText.Contains(query, StringComparison.OrdinalIgnoreCase)
                || c.CategoryLabel.Contains(query, StringComparison.OrdinalIgnoreCase)));

        DGV_Changes.Rows.Clear();
        foreach (var ch in rows)
        {
            int r = DGV_Changes.Rows.Add(
                ch.SlotIndex > 0 ? ch.SlotIndex.ToString() : "-",
                ch.SpeciesName,
                ch.CategoryLabel,
                ch.BeforeText,
                ch.AfterText);
            DGV_Changes.Rows[r].Tag = ch.SpeciesIndex;
        }
    }

    public bool TryJumpRow(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= DGV_Changes.Rows.Count)
            return false;
        if (DGV_Changes.Rows[rowIndex].Tag is not int speciesIdx || speciesIdx <= 0)
            return false;

        jumpToSpecies?.Invoke(speciesIdx);
        Close();
        return true;
    }
}
