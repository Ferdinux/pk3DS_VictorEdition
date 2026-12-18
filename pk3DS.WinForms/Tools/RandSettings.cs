using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace pk3DS.WinForms;

public static class RandSettings
{
    public const string FileName = "randsettings.txt";
    private static readonly Dictionary<string, List<NameValue>> Settings = [];

    public static void Load(string[] lines)
    {
        Settings.Clear();
        int ctr = 0;
        while (ctr < lines.Length)
        {
            if (string.IsNullOrWhiteSpace(lines[ctr]))
            {
                ctr++;
                continue;
            }
            string formname = lines[ctr];
            int end = Array.FindIndex(lines, ctr, string.IsNullOrWhiteSpace);
            if (end < 0)
                end = lines.Length;
            var list = GetList(lines, ctr + 1, end - 1);
            Settings[formname] = list;
            ctr = end + 1;
        }
    }

    public static string[] Save()
    {
        var result = new List<string>();
        foreach (var list in Settings)
        {
            result.Add(list.Key);
            result.AddRange(list.Value.Select(val => val.Write()));
            result.Add(string.Empty);
        }
        return [.. result];
    }

    public static string GetRawSetting(string section, string key)
    {
        if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(key))
            return null;
        if (!Settings.TryGetValue(section, out var list))
            return null;
        return list.Find(z => z.Name == key)?.Value;
    }

    public static void SetRawSetting(string section, string key, string value)
    {
        if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(key))
            return;
        if (!Settings.TryGetValue(section, out var list))
        {
            list = [];
            Settings.Add(section, list);
        }
        var pair = list.Find(z => z.Name == key);
        if (pair == null)
        {
            pair = new NameValue(key) { Value = value };
            list.Add(pair);
        }
        else
        {
            pair.Value = value;
        }
    }

    public static bool HasSection(string section) =>
        !string.IsNullOrWhiteSpace(section) && Settings.ContainsKey(section);

    public static void GetFormSettings(Form form, Control.ControlCollection controls) =>
        GetFormSettings(form?.Name, controls);

    public static void GetFormSettings(string sectionName, Control.ControlCollection controls)
    {
        if (string.IsNullOrWhiteSpace(sectionName) || !Settings.TryGetValue(sectionName, out var list))
            return;

        foreach (Control ctrl in controls)
        {
            GetFormSettings(sectionName, ctrl.Controls);
            if (string.IsNullOrWhiteSpace(ctrl.Name))
                continue;
            var pair = list.Find(z => ctrl.Name == z.Name);
            if (pair == null)
                continue;

            TryGetValue(ctrl, pair.Value);
        }
    }

    public static void SetFormSettings(Form form, Control.ControlCollection controls)
    {
        if (!Settings.TryGetValue(form.Name, out var list))
        {
            list = [];
            Settings.Add(form.Name, list);
        }

        foreach (Control ctrl in controls)
        {
            SetFormSettings(form, ctrl.Controls);
            if (string.IsNullOrWhiteSpace(ctrl.Name))
                continue;
            var pair = list.Find(z => ctrl.Name == z.Name) ?? new NameValue(ctrl.Name);
            if (TrySetValue(ctrl, pair) && !list.Contains(pair))
                list.Add(pair);
        }
    }

    private static void TryGetValue(Control ctrl, string s)
    {
        switch (ctrl)
        {
            case NumericUpDown nud:
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var n))
                    nud.Value = Math.Clamp(n, nud.Minimum, nud.Maximum);
                break;
            case ComboBox cb:
                if (int.TryParse(s, out var c) && c >= -1 && c < cb.Items.Count)
                    cb.SelectedIndex = c;
                break;
            case CheckBox ck:
                if (bool.TryParse(s, out var b))
                    ck.Checked = b;
                break;
            case RadioButton rb:
                if (bool.TryParse(s, out var r))
                    rb.Checked = r;
                break;
            default:
                System.Diagnostics.Debug.WriteLine($"{ctrl.Name}: unknown control type.");
                break;
        }
    }

    private static bool TrySetValue(Control ctrl, NameValue v)
    {
        switch (ctrl)
        {
            case NumericUpDown nud:
                v.Value = nud.Value.ToString(CultureInfo.InvariantCulture);
                return true;
            case ComboBox cb:
                v.Value = cb.SelectedIndex.ToString();
                return true;
            case CheckBox ck:
                v.Value = ck.Checked.ToString();
                return true;
            case RadioButton rb:
                v.Value = rb.Checked.ToString();
                return true;
            default:
                System.Diagnostics.Debug.WriteLine($"{ctrl.Name}: unknown control type.");
                return false;
        }
    }

    private static List<NameValue> GetList(IList<string> lines, int start, int end)
    {
        var list = new List<NameValue>();
        for (int i = start; i <= end; i++)
        {
            var val = new NameValue(lines[i]);
            if (val.Name != null)
                list.Add(val);
        }
        return list;
    }

    private class NameValue
    {
        public readonly string Name;
        public string Value;

        private const char Separator = '\t';
        public string Write() => Name + Separator + Value;

        public NameValue(string s)
        {
            var split = s.Split(Separator);
            Name = split[0];
            if (split.Length < 2)
                return;
            Value = split[1];
        }
    }
}