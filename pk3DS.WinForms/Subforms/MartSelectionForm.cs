using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public static class MartSelectionStore
{
    private const string Section = "MartSelection";

    public static HashSet<int> Load(string key, int totalCount, int defaultSpecialStart)
    {
        var fallback = new HashSet<int>();
        for (int i = Math.Max(0, defaultSpecialStart); i < totalCount; i++)
            fallback.Add(i);

        string raw = RandSettings.GetRawSetting(Section, key);
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        if (raw.Equals("NONE", StringComparison.OrdinalIgnoreCase))
            return [];

        var loaded = new HashSet<int>();
        foreach (string part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx) && idx >= 0 && idx < totalCount)
                loaded.Add(idx);
        }
        return loaded;
    }

    public static void Save(string key, IEnumerable<int> selectedIndices)
    {
        var sorted = selectedIndices.Distinct().OrderBy(i => i).ToArray();
        string encoded = sorted.Length == 0
            ? "NONE"
            : string.Join(",", sorted.Select(i => i.ToString(CultureInfo.InvariantCulture)));
        RandSettings.SetRawSetting(Section, key, encoded);
    }
}

public sealed class MartSelectionForm : Form
{
    public CheckedListBox CLB_Marts { get; }
    public Label L_SelectedCount { get; }
    public Button B_SpecialPreset { get; }
    public Button B_AllPreset { get; }
    public Button B_NonePreset { get; }

    private readonly int specialStartIndex;

    public HashSet<int> SelectedMartIndices { get; private set; }

    public MartSelectionForm(
        IReadOnlyList<string> martLocations,
        ISet<int> currentSelection,
        int specialStartIndex)
    {
        ArgumentNullException.ThrowIfNull(martLocations);
        this.specialStartIndex = Math.Clamp(specialStartIndex, 0, martLocations.Count);
        SelectedMartIndices = currentSelection != null ? [.. currentSelection] : [];

        Name = nameof(MartSelectionForm);
        Text = "Select Poké Marts to Randomize";
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Size = new Size(460, 470);
        MinimumSize = new Size(400, 360);

        L_SelectedCount = new Label
        {
            Name = "L_SelectedCount",
            AutoSize = true,
            Location = new Point(12, 12),
        };

        B_SpecialPreset = new Button
        {
            Name = "B_SpecialPreset",
            Text = "Special Marts Only",
            Location = new Point(12, 34),
            Size = new Size(134, 24),
            UseVisualStyleBackColor = true,
        };
        B_SpecialPreset.Click += (_, _) =>
        {
            for (int i = 0; i < CLB_Marts.Items.Count; i++)
                CLB_Marts.SetItemChecked(i, i >= this.specialStartIndex);
            UpdateCount();
        };

        B_AllPreset = new Button
        {
            Name = "B_AllPreset",
            Text = "All Marts",
            Location = new Point(152, 34),
            Size = new Size(88, 24),
            UseVisualStyleBackColor = true,
        };
        B_AllPreset.Click += (_, _) =>
        {
            for (int i = 0; i < CLB_Marts.Items.Count; i++)
                CLB_Marts.SetItemChecked(i, true);
            UpdateCount();
        };

        B_NonePreset = new Button
        {
            Name = "B_NonePreset",
            Text = "None",
            Location = new Point(246, 34),
            Size = new Size(76, 24),
            UseVisualStyleBackColor = true,
        };
        B_NonePreset.Click += (_, _) =>
        {
            for (int i = 0; i < CLB_Marts.Items.Count; i++)
                CLB_Marts.SetItemChecked(i, false);
            UpdateCount();
        };

        CLB_Marts = new CheckedListBox
        {
            Name = "CLB_Marts",
            CheckOnClick = true,
            Location = new Point(12, 66),
            Size = new Size(420, 316),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
        };
        for (int i = 0; i < martLocations.Count; i++)
        {
            CLB_Marts.Items.Add($"{i:00} - {martLocations[i]}", SelectedMartIndices.Contains(i));
        }
        CLB_Marts.ItemCheck += (_, _) =>
        {
            if (IsHandleCreated)
                BeginInvoke((Action)UpdateCount);
        };

        var bOk = new Button
        {
            Name = "B_OK",
            Text = "OK",
            Location = new Point(272, 392),
            Size = new Size(76, 26),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            UseVisualStyleBackColor = true,
            DialogResult = DialogResult.OK,
        };
        bOk.Click += (_, _) =>
        {
            SelectedMartIndices = new HashSet<int>(CLB_Marts.CheckedIndices.Cast<int>());
        };

        var bCancel = new Button
        {
            Name = "B_Cancel",
            Text = "Cancel",
            Location = new Point(356, 392),
            Size = new Size(76, 26),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            UseVisualStyleBackColor = true,
            DialogResult = DialogResult.Cancel,
        };

        AcceptButton = bOk;
        CancelButton = bCancel;

        Controls.AddRange([L_SelectedCount, B_SpecialPreset, B_AllPreset, B_NonePreset, CLB_Marts, bOk, bCancel]);
        UpdateCount();
    }

    public void UpdateCount()
    {
        L_SelectedCount.Text = $"Selected: {CLB_Marts.CheckedIndices.Count} / {CLB_Marts.Items.Count} marts";
    }
}
