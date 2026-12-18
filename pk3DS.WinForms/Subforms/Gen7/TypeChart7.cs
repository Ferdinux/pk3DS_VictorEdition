using pk3DS.Core;
using pk3DS.Core.Structures;
using System;
using System.IO;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public partial class TypeChart7 : Form
{
    private readonly int offset = Main.Config.ORAS ? 0x000DB428 : 0x000D12A8;
    private readonly string codebin;
    private readonly byte[] chart = new byte[TypeCount * TypeCount];
    private readonly byte[] exefs;
    private readonly string[] types = Main.Config.GetText(TextName.Types);
    private const int TypeCount = 18;
    private const int TypeWidth = 32;

    private readonly EditorSession session;
    private readonly byte[] origChart;

    public TypeChart7()
    {
        InitializeComponent();

        if (Main.ExeFSPath == null)
        { WinFormsUtil.Alert("No exeFS code to load."); Close(); return; }

        codebin = Core.CTR.ExeFS.FindCodeBin(Main.ExeFSPath);
        if (codebin == null)
        { WinFormsUtil.Alert("No .code.bin detected."); Close(); return; }

        exefs = File.ReadAllBytes(codebin);
        if (exefs.Length % 0x200 != 0) { WinFormsUtil.Alert(".code.bin not decompressed. Aborting."); Close(); return; }
        offset = Util.IndexOfBytes(exefs, Signature, 0x400000, 0) + Signature.Length;

        Array.Copy(exefs, offset, chart, 0, chart.Length);
        origChart = EditorSession.CloneBytes(chart);
        PopulateChart();
        session = EditorSession.AttachExisting(
            this,
            B_Save,
            B_Cancel,
            resetButton: null,
            hasChanges: () => !EditorSession.BytesEqual(chart, origChart),
            onSave: () =>
            {
                chart.CopyTo(exefs, offset);
                File.WriteAllBytes(codebin, exefs);
            },
            onReset: () =>
            {
                EditorSession.RestoreBytes(chart, origChart);
                PopulateChart();
            },
            onDiscard: () => EditorSession.RestoreBytes(chart, origChart),
            saveTargetDescription: "Writes updated Type Chart multipliers to ExeFS code.bin.");
    }

    private readonly byte[] Signature =
    [
        0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x02, 0x00, 0x00, 0x00,
        0xC3, 0x00, 0x00, 0x00, 0xCB, 0x00, 0x00, 0x00, 0xD3, 0x00, 0x00, 0x00, 0xDB, 0x00, 0x00, 0x00,
        0xF3, 0x00, 0x00, 0x00, 0xFB, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00,
        0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x02, 0x00, 0x00, 0x00,
    ];

    private void PopulateChart()
    {
        PB_Chart.Image = TypeChart.GetGrid(TypeWidth, TypeCount, chart);
    }

    private void B_Save_Click(object sender, EventArgs e)
    {
        session.RequestSave();
    }

    private void B_Cancel_Click(object sender, EventArgs e)
    {
        session.RequestCancel();
    }

    private void MoveMouse(object sender, MouseEventArgs e)
    {
        TypeChart6.GetCoordinate((PictureBox)sender, e, out int X, out int Y);
        int index = (Y * TypeCount) + X;
        if (index >= chart.Length)
            return;
        UpdateLabel(X, Y, chart[index]);
    }

    private void ClickMouse(object sender, MouseEventArgs e)
    {
        TypeChart6.GetCoordinate((PictureBox)sender, e, out int X, out int Y);
        int index = (Y * TypeCount) + X;
        if (index >= chart.Length)
            return;

        chart[index] = TypeChart6.ToggleEffectiveness(chart[index], e.Button == MouseButtons.Left);

        UpdateLabel(X, Y, chart[index]);
        PopulateChart();
    }

    private void UpdateLabel(int X, int Y, int value)
    {
        if (value >= effects.Length || X >= types.Length || Y >= types.Length)
            return; // clicking and moving outside the box has invalid values
        L_Hover.Text = $"[{X:00}x{Y:00}: {value:00}] {types[Y]} attacking {types[X]} {effects[value]}";
    }

    private readonly string[] effects =
    [
        "has no effect!",
        "",
        "is not very effective.",
        "",
        "does regular damage.",
        "", "", "",
        "is super effective!",
    ];
}