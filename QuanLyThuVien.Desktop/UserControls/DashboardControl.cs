using System.Globalization;

namespace QuanLyThuVien.Desktop.UserControls;

public partial class DashboardControl : UserControl
{
    public event EventHandler? BooksRequested;
    public event EventHandler? LoansRequested;

    public DashboardControl()
    {
        InitializeComponent();
        SetupLibraryDashboardUI();
        UI.ScrollableView.Configure(this, new Size(1000, 520));
    }

    private void SetupLibraryDashboardUI()
    {
        Dock = DockStyle.Fill;
        BackColor = UI.AppTheme.Background;
        Padding = new Padding(20);

        var heading = new Panel { Dock = DockStyle.Top, Height = 90 };
        heading.Controls.Add(new Label
        {
            Text = "Hoạt động thư viện", Location = new Point(0, 0), AutoSize = true,
            Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = UI.AppTheme.Text
        });
        heading.Controls.Add(new Label
        {
            Text = DateTime.Today.ToString("dddd, dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN")) + "  ·  Dữ liệu minh họa",
            Location = new Point(2, 44), AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted
        });
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 315, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        var books = new Button { Text = "Quản lý sách", Size = new Size(145, 38), Margin = new Padding(0, 0, 10, 0) };
        var loans = new Button { Text = "Mượn trả sách", Size = new Size(150, 38), Margin = Padding.Empty };
        UI.AppTheme.StyleButton(books);
        UI.AppTheme.StyleButton(loans, true);
        books.Click += (s, e) => BooksRequested?.Invoke(this, EventArgs.Empty);
        loans.Click += (s, e) => LoansRequested?.Invoke(this, EventArgs.Empty);
        actions.Controls.AddRange(new Control[] { books, loans });
        heading.Controls.Add(actions);

        // TODO(API): replace these illustrative totals with a dashboard snapshot from the server.
        var cards = new TableLayoutPanel { Dock = DockStyle.Top, Height = 156, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        cards.Controls.Add(CreateLibraryCard("Sách có sẵn", "1.166", "Sẵn sàng cho mượn", UI.AppTheme.Primary), 0, 0);
        cards.Controls.Add(CreateLibraryCard("Sách đang mượn", "84", "Đang được độc giả sử dụng", Color.FromArgb(56, 103, 146)), 1, 0);
        cards.Controls.Add(CreateLibraryCard("Phiếu quá hạn", "12", "Ưu tiên kiểm tra và nhắc trả", UI.AppTheme.Danger), 2, 0);
        var readers = CreateLibraryCard("Độc giả hoạt động", "340", "Thẻ đang được sử dụng", Color.FromArgb(177, 138, 86));
        readers.Margin = new Padding(0, 0, 0, 16);
        cards.Controls.Add(readers, 3, 0);

        var ledger = new Panel { Dock = DockStyle.Fill, BackColor = UI.AppTheme.Surface, Padding = new Padding(16) };
        var ledgerHeading = new Panel { Dock = DockStyle.Top, Height = 70 };
        ledgerHeading.Controls.Add(new Label
        {
            Text = "Phiếu mượn cần chú ý", Dock = DockStyle.Top, Height = 32,
            Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = UI.AppTheme.Text
        });
        ledgerHeading.Controls.Add(new Label
        {
            Text = "Ưu tiên phiếu quá hạn, sau đó đến các phiếu sắp đến hạn trong 3 ngày.",
            Dock = DockStyle.Bottom, Height = 30, Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted
        });
        var recent = new DataGridView
        {
            Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
            ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false
        };
        recent.Columns.Add("MaPhieu", "Mã phiếu");
        recent.Columns.Add("DocGia", "Độc giả");
        recent.Columns["DocGia"].FillWeight = 130;
        recent.Columns.Add("TenSach", "Sách đang mượn");
        recent.Columns["TenSach"].FillWeight = 200;
        recent.Columns.Add("HanTra", "Hạn trả");
        recent.Columns.Add("TrangThai", "Trạng thái");
        recent.Columns["TrangThai"].FillWeight = 140;
        var sampleLoans = new (string Code, string Reader, string Book, DateTime Due)[]
        {
            ("PM-001", "Nguyễn Văn A", "Lập trình C# Toàn tập", new DateTime(2026, 10, 15)),
            ("PM-002", "Trần Thị B", "Cơ sở dữ liệu SQL Server", new DateTime(2026, 10, 24)),
            ("PM-003", "Lê Hoàng C", "Thiết kế Kiến trúc Phần mềm", new DateTime(2026, 10, 19))
        };
        foreach (var loan in sampleLoans.Where(p => p.Due <= DateTime.Today.AddDays(3)).OrderBy(p => p.Due))
        {
            int lateDays = (DateTime.Today - loan.Due).Days;
            string status = lateDays > 0 ? $"Quá hạn {lateDays} ngày" : "Sắp đến hạn";
            recent.Rows.Add(loan.Code, loan.Reader, loan.Book, loan.Due.ToString("dd/MM/yyyy"), status);
        }
        ledger.Controls.Add(recent);
        ledger.Controls.Add(ledgerHeading);
        Controls.Add(ledger);
        Controls.Add(cards);
        Controls.Add(heading);
    }

    private static Panel CreateLibraryCard(string title, string value, string subtitle, Color accent)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill, BackColor = UI.AppTheme.Surface, Margin = new Padding(0, 0, 12, 16),
            Padding = new Padding(18, 16, 12, 12)
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.Controls.Add(new Label
        {
            Text = subtitle, Dock = DockStyle.Fill, AutoEllipsis = true, Margin = Padding.Empty,
            Font = new Font("Segoe UI", 9), ForeColor = UI.AppTheme.Muted
        }, 0, 2);
        layout.Controls.Add(new Label
        {
            Text = value, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 28, FontStyle.Bold),
            ForeColor = accent, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = title, Dock = DockStyle.Fill, AutoEllipsis = true, Margin = Padding.Empty,
            Font = new Font("Segoe UI", 10), ForeColor = UI.AppTheme.Muted
        }, 0, 0);
        card.Controls.Add(layout);
        return card;
    }
}
