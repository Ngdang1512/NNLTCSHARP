using System.Drawing.Drawing2D;

namespace QuanLyThuVien.Desktop.UI;

internal static class GridAppearance
{
    public static void Apply(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is DataGridView grid) Style(grid);
            else Apply(child);
        }
    }

    private static void Style(DataGridView grid)
    {
        grid.BackgroundColor = AppTheme.Surface;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.GridColor = AppTheme.Border;
        grid.EnableHeadersVisualStyles = false;
        grid.Font = new Font("Segoe UI", 10);
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 44;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(239, 243, 246), ForeColor = AppTheme.Muted,
            SelectionBackColor = Color.FromArgb(239, 243, 246), SelectionForeColor = AppTheme.Text,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Padding = new Padding(10, 0, 10, 0), WrapMode = DataGridViewTriState.False
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = AppTheme.Surface, ForeColor = AppTheme.Text,
            SelectionBackColor = Color.FromArgb(226, 240, 238), SelectionForeColor = AppTheme.Text,
            Padding = new Padding(10, 0, 10, 0), WrapMode = DataGridViewTriState.False
        };
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 252, 253);
        grid.RowTemplate.Height = 44;
        foreach (DataGridViewRow row in grid.Rows) row.Height = 44;
        foreach (DataGridViewColumn column in grid.Columns) StyleColumn(column);
        grid.ColumnAdded += (s, e) => StyleColumn(e.Column);
        grid.CellPainting += PaintStatus;
    }

    private static void StyleColumn(DataGridViewColumn column)
    {
        bool number = column.Name is "SoLuong" or "SoLuongCon" or "TienPhat" or "SoTien" or "SoLuotMuon";
        column.DefaultCellStyle.Alignment = number ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft;
        column.MinimumWidth = column.Name switch
        {
            "TenSach" => 190,
            "HoTen" or "TenTG" or "TenTL" => 140,
            "Email" => 180,
            "SoDienThoai" or "SDT" => 120,
            "TrangThai" or "TinhTrang" => 140,
            "NgayMuon" or "NgayTra" or "HanTra" => 110,
            "SoLuong" or "SoLuongCon" => 85,
            _ => 65
        };
    }

    private static void PaintStatus(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (sender is not DataGridView grid || e.RowIndex < 0 || e.ColumnIndex < 0
            || grid.Columns[e.ColumnIndex].Name is not ("TrangThai" or "TinhTrang")) return;
        string value = e.FormattedValue?.ToString() ?? "";
        if (value.Length == 0) return;

        Color background = Color.FromArgb(232, 241, 247);
        Color foreground = Color.FromArgb(40, 88, 119);
        if (value.Contains("Quá hạn", StringComparison.OrdinalIgnoreCase) || value.Contains("Khóa", StringComparison.OrdinalIgnoreCase))
        {
            background = Color.FromArgb(252, 233, 234);
            foreground = AppTheme.Danger;
        }
        else if (value.Contains("Đã ẩn", StringComparison.OrdinalIgnoreCase))
        {
            background = Color.FromArgb(237, 240, 243);
            foreground = AppTheme.Muted;
        }
        else if (value.Contains("Hoạt động", StringComparison.OrdinalIgnoreCase) || value.Contains("Đã", StringComparison.OrdinalIgnoreCase))
        {
            background = Color.FromArgb(228, 243, 235);
            foreground = Color.FromArgb(32, 113, 77);
        }
        else if (value.Contains("Chưa trả", StringComparison.OrdinalIgnoreCase))
        {
            background = Color.FromArgb(253, 242, 218);
            foreground = Color.FromArgb(139, 95, 24);
        }

        e.Paint(e.CellBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
        var bounds = new Rectangle(e.CellBounds.X + 8, e.CellBounds.Y + 9,
            Math.Max(1, Math.Min(e.CellBounds.Width - 16, TextRenderer.MeasureText(value, grid.Font).Width + 16)), e.CellBounds.Height - 18);
        var state = e.Graphics!.Save();
        try
        {
            e.Graphics.SetClip(e.CellBounds);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            const int corner = 8;
            path.AddArc(bounds.Left, bounds.Top, corner, corner, 180, 90);
            path.AddArc(bounds.Right - corner, bounds.Top, corner, corner, 270, 90);
            path.AddArc(bounds.Right - corner, bounds.Bottom - corner, corner, corner, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - corner, corner, corner, 90, 90);
            path.CloseFigure();
            using var brush = new SolidBrush(background);
            e.Graphics.FillPath(brush, path);
            TextRenderer.DrawText(e.Graphics, value, grid.Font, bounds, foreground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
        finally { e.Graphics.Restore(state); }
        e.Handled = true;
    }
}
