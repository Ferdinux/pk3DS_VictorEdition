using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace pk3DS.WinForms;

/// <summary>
/// Manages uniform Save / Reset / Cancel / dirty-close confirmation behavior across pk3DS editor windows.
/// </summary>
public sealed class EditorSession
{
    private const int BarHeight = 42;
    private static readonly ConditionalWeakTable<Form, EditorSession> Registry = new();

    private readonly Form form;
    private readonly Func<bool> hasChanges;
    private readonly Action onSave;
    private readonly Action onReset;
    private readonly Action onDiscard;
    private readonly Action onBeforeClose;
    private readonly string saveTargetDescription;

    private bool closingViaSession;

    internal static Func<MessageBoxButtons, string[], DialogResult> PromptOverride { get; set; }
    internal static Action<string[]> AlertOverride { get; set; }

    public Button SaveButton { get; }
    public Button CancelButton { get; }
    public Button ResetButton { get; }
    public bool Saved { get; private set; }

    private EditorSession(
        Form form,
        Button saveButton,
        Button cancelButton,
        Button resetButton,
        Func<bool> hasChanges,
        Action onSave,
        Action onReset,
        Action onDiscard,
        Action onBeforeClose,
        string saveTargetDescription)
    {
        this.form = form;
        SaveButton = saveButton;
        CancelButton = cancelButton;
        ResetButton = resetButton;
        this.hasChanges = hasChanges;
        this.onSave = onSave;
        this.onReset = onReset;
        this.onDiscard = onDiscard;
        this.onBeforeClose = onBeforeClose;
        this.saveTargetDescription = string.IsNullOrWhiteSpace(saveTargetDescription)
            ? "This will write your changes to the ROM files on disk."
            : saveTargetDescription;

        Registry.AddOrUpdate(form, this);
        AttachTooltips();
        form.FormClosing += OnFormClosing;
    }

    public static EditorSession GetFor(Form form) =>
        form != null && Registry.TryGetValue(form, out var session) ? session : null;

    public bool HasUnsavedChanges() => !form.IsDisposed && hasChanges();

    public static EditorSession AttachBar(
        Form form,
        Func<bool> hasChanges,
        Action onSave,
        Action onReset,
        Action onDiscard = null,
        Action onBeforeClose = null,
        string saveTargetDescription = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(hasChanges);
        ArgumentNullException.ThrowIfNull(onSave);
        ArgumentNullException.ThrowIfNull(onReset);

        form.SuspendLayout();

        var savedAnchors = new List<(Control Control, AnchorStyles Anchor)>();
        bool hasFillChild = false;
        foreach (Control c in form.Controls)
        {
            if (c.Dock == DockStyle.Fill)
                hasFillChild = true;
            if (c.Dock == DockStyle.None && (c.Anchor & AnchorStyles.Bottom) != 0)
            {
                savedAnchors.Add((c, c.Anchor));
                c.Anchor &= ~AnchorStyles.Bottom;
            }
        }

        if (form.MaximumSize.Height > 0)
            form.MaximumSize = new Size(form.MaximumSize.Width, form.MaximumSize.Height + BarHeight);
        form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + BarHeight);
        if (form.MinimumSize.Height > 0)
            form.MinimumSize = new Size(form.MinimumSize.Width, form.MinimumSize.Height + BarHeight);

        foreach (var (control, anchor) in savedAnchors)
            control.Anchor = anchor;

        var bar = new Panel
        {
            Name = "PNL_EditorSessionBar",
            Dock = DockStyle.Bottom,
            Height = BarHeight,
            Padding = new Padding(8, 6, 8, 6),
        };
        bar.Paint += (_, e) =>
        {
            using var pen = new Pen(SystemColors.ControlDark);
            e.Graphics.DrawLine(pen, 0, 0, bar.Width, 0);
        };

        var leftFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        var rightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };

        var resetButton = new Button
        {
            Name = "B_SessionReset",
            Text = "Reset",
            Size = new Size(80, 28),
            UseVisualStyleBackColor = true,
            Margin = new Padding(0, 0, 6, 0),
        };
        var cancelButton = new Button
        {
            Name = "B_SessionCancel",
            Text = "Cancel",
            Size = new Size(84, 28),
            UseVisualStyleBackColor = true,
            Margin = new Padding(6, 0, 0, 0),
        };
        var saveButton = new Button
        {
            Name = "B_SessionSave",
            Text = "Save",
            Size = new Size(84, 28),
            UseVisualStyleBackColor = true,
            Margin = new Padding(0),
        };

        leftFlow.Controls.Add(resetButton);
        rightFlow.Controls.Add(cancelButton);
        rightFlow.Controls.Add(saveButton);
        bar.Controls.Add(leftFlow);
        bar.Controls.Add(rightFlow);

        form.Controls.Add(bar);
        if (hasFillChild)
            bar.SendToBack();

        form.ResumeLayout(true);

        var session = new EditorSession(
            form,
            saveButton,
            cancelButton,
            resetButton,
            hasChanges,
            onSave,
            onReset,
            onDiscard,
            onBeforeClose,
            saveTargetDescription);

        resetButton.Click += (_, _) => session.RequestReset();
        saveButton.Click += (_, _) => session.RequestSave();
        cancelButton.Click += (_, _) => session.RequestCancel();

        return session;
    }

    public static EditorSession AttachExisting(
        Form form,
        Button saveButton,
        Button cancelButton,
        Button resetButton,
        Func<bool> hasChanges,
        Action onSave,
        Action onReset,
        Action onDiscard = null,
        Action onBeforeClose = null,
        string saveTargetDescription = null,
        bool wireSaveCancelClicks = false,
        bool wireResetClick = false,
        Point? customResetLocation = null,
        Size? customResetSize = null)
    {
        ArgumentNullException.ThrowIfNull(form);
        ArgumentNullException.ThrowIfNull(saveButton);
        ArgumentNullException.ThrowIfNull(cancelButton);
        ArgumentNullException.ThrowIfNull(hasChanges);
        ArgumentNullException.ThrowIfNull(onSave);
        ArgumentNullException.ThrowIfNull(onReset);

        bool createdReset = false;
        if (resetButton == null)
        {
            Size resetSize = customResetSize ?? new Size(Math.Max(68, cancelButton.Width), saveButton.Height);
            int defaultX = Math.Min(saveButton.Left, cancelButton.Left) - resetSize.Width - 6;
            Point resetLocation = customResetLocation ?? new Point(Math.Max(8, defaultX), saveButton.Top);

            resetButton = new Button
            {
                Name = "B_SessionReset",
                Text = "Reset",
                Size = resetSize,
                Location = resetLocation,
                Anchor = cancelButton.Anchor,
                UseVisualStyleBackColor = true,
            };

            Control host = saveButton.Parent ?? form;
            host.Controls.Add(resetButton);
            resetButton.BringToFront();
            createdReset = true;
        }

        var session = new EditorSession(
            form,
            saveButton,
            cancelButton,
            resetButton,
            hasChanges,
            onSave,
            onReset,
            onDiscard,
            onBeforeClose,
            saveTargetDescription);

        if (createdReset || wireResetClick)
            resetButton.Click += (_, _) => session.RequestReset();
        if (wireSaveCancelClicks)
        {
            saveButton.Click += (_, _) => session.RequestSave();
            cancelButton.Click += (_, _) => session.RequestCancel();
        }

        return session;
    }

    public bool RequestSave()
    {
        if (form.IsDisposed)
            return false;

        if (!hasChanges())
        {
            ShowAlert("No changes to save.");
            return false;
        }

        if (ShowPrompt(MessageBoxButtons.YesNo, "Save changes to the ROM?", saveTargetDescription) != DialogResult.Yes)
            return false;

        return ExecuteSaveAndClose();
    }

    public void RequestCancel()
    {
        if (form.IsDisposed)
            return;

        onDiscard?.Invoke();
        onBeforeClose?.Invoke();
        Saved = false;
        closingViaSession = true;
        form.DialogResult = DialogResult.Cancel;
        if (!form.IsDisposed && form.Visible)
            form.Close();
    }

    public void RequestReset()
    {
        if (form.IsDisposed)
            return;

        onReset();
    }

    public void MarkSavedAndClose()
    {
        if (form.IsDisposed)
            return;

        Saved = true;
        closingViaSession = true;
        onBeforeClose?.Invoke();
        form.DialogResult = DialogResult.OK;
        if (!form.IsDisposed && form.Visible)
            form.Close();
    }

    private bool ExecuteSaveAndClose()
    {
        try
        {
            onSave();
        }
        catch (Exception ex)
        {
            WinFormsUtil.Error("Failed to save changes.", ex.Message);
            return false;
        }

        Saved = true;
        closingViaSession = true;
        onBeforeClose?.Invoke();
        form.DialogResult = DialogResult.OK;
        if (!form.IsDisposed && form.Visible)
            form.Close();
        return true;
    }

    private void OnFormClosing(object sender, FormClosingEventArgs e)
    {
        if (closingViaSession || form.IsDisposed || e.CloseReason is CloseReason.ApplicationExitCall or CloseReason.WindowsShutDown)
            return;

        bool dirty;
        try
        {
            dirty = hasChanges();
        }
        catch
        {
            dirty = false;
        }

        if (!dirty)
        {
            onDiscard?.Invoke();
            onBeforeClose?.Invoke();
            Saved = false;
            closingViaSession = true;
            form.DialogResult = DialogResult.Cancel;
            return;
        }

        var choice = ShowPrompt(
            MessageBoxButtons.YesNoCancel,
            "You have unsaved changes.",
            $"Save changes to the ROM before closing?{Environment.NewLine}{Environment.NewLine}Yes: Save and close{Environment.NewLine}No: Discard changes and close{Environment.NewLine}Cancel: Return to editor");

        switch (choice)
        {
            case DialogResult.Cancel:
                e.Cancel = true;
                return;

            case DialogResult.No:
                onDiscard?.Invoke();
                onBeforeClose?.Invoke();
                Saved = false;
                closingViaSession = true;
                form.DialogResult = DialogResult.Cancel;
                return;

            case DialogResult.Yes:
                try
                {
                    onSave();
                }
                catch (Exception ex)
                {
                    WinFormsUtil.Error("Failed to save changes.", ex.Message);
                    e.Cancel = true;
                    return;
                }
                onBeforeClose?.Invoke();
                Saved = true;
                closingViaSession = true;
                form.DialogResult = DialogResult.OK;
                return;

            default:
                e.Cancel = true;
                return;
        }
    }

    private void AttachTooltips()
    {
        var tip = new ToolTip();
        form.Disposed += (_, _) => tip.Dispose();
        tip.SetToolTip(ResetButton, "Restores all entries to the original ROM data loaded when this editor opened (does not save to disk).");
        tip.SetToolTip(SaveButton, "Saves your changes to the ROM files on disk.");
        tip.SetToolTip(CancelButton, "Discards all unsaved changes and closes this editor.");
    }

    private static DialogResult ShowPrompt(MessageBoxButtons buttons, params string[] lines)
    {
        if (PromptOverride != null)
            return PromptOverride(buttons, lines);
        return WinFormsUtil.Prompt(buttons, lines);
    }

    private static void ShowAlert(params string[] lines)
    {
        if (AlertOverride != null)
        {
            AlertOverride(lines);
            return;
        }
        WinFormsUtil.Alert(lines);
    }

    public static byte[] CloneBytes(byte[] src) => src == null ? [] : (byte[])src.Clone();

    public static void RestoreBytes(byte[] target, byte[] snapshot)
    {
        if (target == null || snapshot == null || target.Length != snapshot.Length)
            return;
        Array.Copy(snapshot, target, snapshot.Length);
    }

    public static bool BytesEqual(byte[] a, byte[] b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a == null || b == null)
            return false;
        return a.AsSpan().SequenceEqual(b);
    }

    public static byte[][] CloneFiles(byte[][] src)
    {
        if (src == null)
            return [];
        var copy = new byte[src.Length][];
        for (int i = 0; i < src.Length; i++)
            copy[i] = src[i] == null ? [] : (byte[])src[i].Clone();
        return copy;
    }

    public static void RestoreFiles(byte[][] target, byte[][] snapshot)
    {
        if (target == null || snapshot == null)
            return;
        int len = Math.Min(target.Length, snapshot.Length);
        for (int i = 0; i < len; i++)
            target[i] = snapshot[i] == null ? [] : (byte[])snapshot[i].Clone();
    }

    public static bool FilesEqual(byte[][] a, byte[][] b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a == null || b == null || a.Length != b.Length)
            return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (!BytesEqual(a[i], b[i]))
                return false;
        }
        return true;
    }

    public static string[][] CloneStringTables(string[][] src)
    {
        if (src == null)
            return [];
        var copy = new string[src.Length][];
        for (int i = 0; i < src.Length; i++)
            copy[i] = src[i] == null ? [] : (string[])src[i].Clone();
        return copy;
    }

    public static void RestoreStringTables(string[][] target, string[][] snapshot)
    {
        if (target == null || snapshot == null)
            return;
        int len = Math.Min(target.Length, snapshot.Length);
        for (int i = 0; i < len; i++)
            target[i] = snapshot[i] == null ? [] : (string[])snapshot[i].Clone();
    }

    public static bool StringTablesEqual(string[][] a, string[][] b)
    {
        if (ReferenceEquals(a, b))
            return true;
        if (a == null || b == null || a.Length != b.Length)
            return false;
        for (int i = 0; i < a.Length; i++)
        {
            var sa = a[i];
            var sb = b[i];
            if (ReferenceEquals(sa, sb))
                continue;
            if (sa == null || sb == null || sa.Length != sb.Length)
                return false;
            for (int j = 0; j < sa.Length; j++)
            {
                if (!string.Equals(sa[j], sb[j], StringComparison.Ordinal))
                    return false;
            }
        }
        return true;
    }

    public static Dictionary<string, byte[]> SnapshotDirectory(string dirPath)
    {
        var result = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(dirPath) || !Directory.Exists(dirPath))
            return result;

        foreach (string file in Directory.GetFiles(dirPath, "*", SearchOption.TopDirectoryOnly))
            result[Path.GetFullPath(file)] = File.ReadAllBytes(file);
        return result;
    }

    public static void RestoreDirectory(Dictionary<string, byte[]> snapshot)
    {
        if (snapshot == null)
            return;
        foreach (var kvp in snapshot)
        {
            string dir = Path.GetDirectoryName(kvp.Key);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllBytes(kvp.Key, kvp.Value);
        }
    }

    public static bool DirectoryMatchesSnapshot(Dictionary<string, byte[]> snapshot)
    {
        if (snapshot == null)
            return true;
        foreach (var kvp in snapshot)
        {
            if (!File.Exists(kvp.Key))
                return false;
            if (!BytesEqual(File.ReadAllBytes(kvp.Key), kvp.Value))
                return false;
        }
        return true;
    }
}
