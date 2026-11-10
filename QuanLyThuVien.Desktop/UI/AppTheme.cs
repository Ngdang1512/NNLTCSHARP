namespace QuanLyThuVien.Desktop.UI;

internal static class AppTheme
{
    public static readonly Color Background = Color.FromArgb(244, 246, 248);
    public static readonly Color Surface = Color.White;
    public static readonly Color Text = Color.FromArgb(28, 44, 57);
    public static readonly Color Muted = Color.FromArgb(99, 115, 129);
    public static readonly Color Primary = Color.FromArgb(23, 107, 104);
    public static readonly Color Border = Color.FromArgb(224, 231, 237);
    public static readonly Color Danger = Color.FromArgb(163, 48, 60);

    public static void StylePanels(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            if (control is Panel panel) panel.BorderStyle = BorderStyle.None;
            if (control is Label label) label.UseMnemonic = false;
            StylePanels(control);
        }
    }

    public static void StyleButton(Button button, bool primary = false)
    {
        button.UseVisualStyleBackColor = false;
        button.BackColor = primary ? Primary : Surface;
        button.ForeColor = primary ? Color.White : Text;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(19, 91, 88) : Background;
        button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(15, 76, 74) : Border;
        button.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        button.AutoEllipsis = true;
    }
}
