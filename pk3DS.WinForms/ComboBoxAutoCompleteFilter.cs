using System.Windows.Forms;

namespace pk3DS.WinForms;

/// <summary>
/// Closes an open <see cref="ComboBox"/> dropdown list before a text edit triggers Windows's
/// AutoComplete suggestion popup, preventing the two popups from overlapping on screen.
/// </summary>
public sealed class ComboBoxAutoCompleteFilter : IMessageFilter
{
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_CHAR = 0x0102;
    private const int WM_IME_STARTCOMPOSITION = 0x010D;
    private const int WM_CUT = 0x0300;
    private const int WM_PASTE = 0x0302;
    private const int VK_DELETE = 0x2E;

    public bool PreFilterMessage(ref Message m)
    {
        if (!IsTextEditTrigger(in m))
            return false;

        if (Control.FromChildHandle(m.HWnd) is not ComboBox cb)
            return false;

        if (cb.IsDisposed || !cb.IsHandleCreated || !cb.DroppedDown)
            return false;

        if (cb.DropDownStyle != ComboBoxStyle.DropDown)
            return false;

        if (cb.AutoCompleteMode is not (AutoCompleteMode.Suggest or AutoCompleteMode.SuggestAppend))
            return false;

        string textBefore = cb.Text;
        int selStart = cb.SelectionStart;
        int selLen = cb.SelectionLength;
        bool allSelected = selStart == 0 && selLen == textBefore.Length;

        cb.DroppedDown = false;

        if (!cb.IsDisposed)
        {
            if (allSelected)
                cb.SelectAll();
            else if (cb.Text == textBefore && (cb.SelectionStart != selStart || cb.SelectionLength != selLen))
                cb.Select(selStart, selLen);

            Cursor.Current = Cursors.Default;
        }

        return false;
    }

    private static bool IsTextEditTrigger(in Message m)
    {
        switch (m.Msg)
        {
            case WM_CHAR:
                int ch = unchecked((int)(long)m.WParam);
                // Printable chars, Backspace (0x08), Ctrl+V (0x16), Ctrl+X (0x18), Ctrl+Backspace (0x7F).
                // Ignores Enter (0x0D), Escape (0x1B), Tab (0x09), Ctrl+A (0x01), Ctrl+C (0x03).
                return ch >= 0x20 || ch == 0x08 || ch == 0x16 || ch == 0x18;

            case WM_KEYDOWN:
                int vk = unchecked((int)(long)m.WParam) & 0xFFFF;
                return vk == VK_DELETE && (Control.ModifierKeys & Keys.Alt) == 0;

            case WM_IME_STARTCOMPOSITION:
            case WM_PASTE:
            case WM_CUT:
                return true;

            default:
                return false;
        }
    }
}
