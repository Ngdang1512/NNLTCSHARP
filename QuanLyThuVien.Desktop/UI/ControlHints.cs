namespace QuanLyThuVien.Desktop.UI;

internal static class ControlHints
{
    public static void Attach(Control owner, params (Control Control, string Text)[] hints)
    {
        var tooltip = new ToolTip { ShowAlways = true, InitialDelay = 450, ReshowDelay = 150, AutoPopDelay = 6000 };
        owner.Disposed += (s, e) => tooltip.Dispose();
        foreach (var (control, text) in hints)
        {
            tooltip.SetToolTip(control, text);
            control.AccessibleDescription = text;
        }

        // Disabled controls send mouse movement to their parent instead of receiving it themselves.
        foreach (var parent in hints.Select(hint => hint.Control.Parent).OfType<Control>().Distinct())
        {
            Control? last = null;
            parent.MouseMove += (s, e) =>
            {
                var child = parent.GetChildAtPoint(e.Location, GetChildAtPointSkip.Invisible);
                if (ReferenceEquals(child, last)) return;
                tooltip.Hide(parent);
                last = child;
                if (child == null || child.Enabled) return;
                string? text = tooltip.GetToolTip(child);
                if (!string.IsNullOrEmpty(text)) tooltip.Show(text, parent, e.X + 12, e.Y + 18, 6000);
            };
            parent.MouseLeave += (s, e) => { tooltip.Hide(parent); last = null; };
        }
    }
}
