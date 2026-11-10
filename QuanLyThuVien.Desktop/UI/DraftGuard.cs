using System.Text.Json;

namespace QuanLyThuVien.Desktop.UI;

internal sealed class DraftGuard
{
    private readonly Control _editor;
    private readonly Func<string>? _extraState;
    private readonly Func<bool> _confirmDiscard;
    private string _saved = "";

    public DraftGuard(Control editor, Func<string>? extraState = null, Func<bool>? confirmDiscard = null)
    {
        _editor = editor;
        _extraState = extraState;
        _confirmDiscard = confirmDiscard ?? AskToDiscard;
        AcceptChanges();
    }

    public bool IsDirty => _saved != Snapshot();
    public void AcceptChanges() => _saved = Snapshot();

    public bool ConfirmDiscard() => !IsDirty || _confirmDiscard();

    private bool AskToDiscard() => MessageBox.Show(_editor,
        "Bạn có thay đổi chưa lưu. Bỏ nội dung đang nhập?", "Thay đổi chưa lưu",
        MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private string Snapshot() => JsonSerializer.Serialize(Values(_editor).Append(_extraState?.Invoke() ?? ""));

    private static IEnumerable<string> Values(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is DataGridView || !control.Enabled) continue;
            switch (control)
            {
                case TextBox text:
                    if (!text.ReadOnly) yield return text.Text;
                    break;
                case ComboBox combo:
                    yield return combo.SelectedIndex.ToString();
                    break;
                case NumericUpDown number:
                    if (!number.ReadOnly) yield return number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case DateTimePicker date:
                    yield return date.Value.Date.Ticks.ToString();
                    break;
                case CheckedListBox list:
                    yield return string.Join(",", list.CheckedIndices.Cast<int>());
                    break;
                default:
                    foreach (string value in Values(control)) yield return value;
                    break;
            }
        }
    }
}
