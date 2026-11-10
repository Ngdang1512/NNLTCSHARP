using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace QuanLyThuVien.Desktop.UI;

internal enum NavigationIcon
{
    Overview, Books, Catalog, Readers, Loans, Staff, Reports, Logout
}

// Keep native button keyboard/focus behavior; draw icons without an image or font dependency.
internal sealed class SidebarButton : Button
{
    private static readonly Color Surface = Color.FromArgb(23, 43, 58);
    private static readonly Color SelectedSurface = Color.FromArgb(32, 67, 78);
    private readonly NavigationIcon _icon;
    private bool _active;

    public SidebarButton(string text, NavigationIcon icon)
    {
        _icon = icon;
        Text = text;
        UseMnemonic = false;
        AccessibleName = text;
        Height = 46;
        MinimumSize = new Size(0, 46);
        Dock = DockStyle.Fill;
        Margin = new Padding(12, 3, 12, 3);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Color.FromArgb(37, 60, 75);
        FlatAppearance.MouseDownBackColor = Color.FromArgb(43, 76, 87);
        UseVisualStyleBackColor = false;
        BackColor = Surface;
        ForeColor = Color.FromArgb(202, 213, 221);
        Font = new Font("Segoe UI", 10.5f);
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(44, 0, 8, 0);
        AutoEllipsis = true;
        Cursor = Cursors.Hand;
    }

    [DefaultValue(false)]
    public bool Active
    {
        get => _active;
        set
        {
            _active = value;
            BackColor = value ? SelectedSurface : Surface;
            ForeColor = value ? Color.White : Color.FromArgb(202, 213, 221);
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        float scale = DeviceDpi / 96f;
        var state = e.Graphics.Save();
        try
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (_active)
            {
                using var accent = new SolidBrush(Color.FromArgb(194, 159, 107));
                e.Graphics.FillRectangle(accent, 0, 10 * scale, 3 * scale, Height - 20 * scale);
            }

            e.Graphics.TranslateTransform(14 * scale, (Height - 20 * scale) / 2);
            e.Graphics.ScaleTransform(scale, scale);
            using var pen = new Pen(ForeColor, 1.5f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            DrawIcon(e.Graphics, pen);
        }
        finally { e.Graphics.Restore(state); }
    }

    private void DrawIcon(Graphics g, Pen pen)
    {
        switch (_icon)
        {
            case NavigationIcon.Overview:
                g.DrawRectangles(pen, [new(2, 2, 6, 6), new(12, 2, 6, 6), new(2, 12, 6, 6), new(12, 12, 6, 6)]);
                break;
            case NavigationIcon.Books:
                g.DrawRectangle(pen, 2, 3, 5, 15);
                g.DrawLine(pen, 2, 7, 7, 7);
                g.DrawRectangle(pen, 9, 3, 4, 15);
                g.DrawPolygon(pen, [new(14, 4), new(17, 3), new(20, 17), new(17, 18)]);
                break;
            case NavigationIcon.Catalog:
                g.DrawPolygon(pen, [new(2, 2), new(10, 2), new(18, 10), new(10, 18), new(2, 10)]);
                g.DrawEllipse(pen, 5, 5, 2, 2);
                break;
            case NavigationIcon.Readers:
                g.DrawRectangle(pen, 1, 3, 18, 14);
                g.DrawEllipse(pen, 4, 6, 4, 4);
                g.DrawArc(pen, 3, 11, 6, 5, 180, 180);
                g.DrawLine(pen, 12, 7, 16, 7);
                g.DrawLine(pen, 12, 11, 16, 11);
                break;
            case NavigationIcon.Loans:
                g.DrawLines(pen, [new(2, 6), new(18, 6), new(14, 2)]);
                g.DrawLines(pen, [new(18, 14), new(2, 14), new(6, 18)]);
                break;
            case NavigationIcon.Staff:
                g.DrawEllipse(pen, 6, 2, 8, 8);
                g.DrawArc(pen, 2, 12, 16, 14, 180, 180);
                break;
            case NavigationIcon.Reports:
                g.DrawLines(pen, [new(2, 2), new(2, 18), new(19, 18)]);
                g.DrawLine(pen, 6, 14, 6, 10);
                g.DrawLine(pen, 11, 14, 11, 6);
                g.DrawLine(pen, 16, 14, 16, 3);
                break;
            case NavigationIcon.Logout:
                g.DrawLines(pen, [new(8, 2), new(2, 2), new(2, 18), new(8, 18)]);
                g.DrawLine(pen, 8, 10, 19, 10);
                g.DrawLines(pen, [new(15, 6), new(19, 10), new(15, 14)]);
                break;
        }
    }
}
