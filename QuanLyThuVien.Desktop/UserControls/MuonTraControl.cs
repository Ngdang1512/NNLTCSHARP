using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QuanLyThuVien.Desktop.Models;

namespace QuanLyThuVien.Desktop.UserControls
{
    public partial class MuonTraControl : UserControl
    {
        // Bảng màu giao diện dùng chung
        private readonly Color PageBackground = UI.AppTheme.Background;
        private readonly Color SurfaceColor = UI.AppTheme.Surface;
        private readonly Color TextColor = UI.AppTheme.Text;
        private readonly Color AccentColor = UI.AppTheme.Primary;
        private readonly Color PrimaryColor = UI.AppTheme.Primary;

        // Controls Lập Phiếu Mượn Mới (Bảng PhieuMuon)
        private ComboBox cboDocGia;
        private DateTimePicker dtpNgayMuon;
        private DateTimePicker dtpHanTra;
        private CheckedListBox clbSachMuon;
        private TextBox txtTimPhieu;
        private ComboBox cboLocTrangThai;

        // 2 Bảng Master - Detail
        private DataGridView dgvPhieuMuon;
        private DataGridView dgvChiTiet;
        private Label lblSachChuaTra = null!;

        // Controls Xác Nhận Trả Sách (Bảng ChiTiet_PhieuMuon)
        private Label lblSachDangChon;
        private DateTimePicker dtpNgayTra;
        private NumericUpDown numTienPhat;
        private ComboBox cboTinhTrangTra;
        private Button btnXacNhanTra;
        private Label lblFineBreakdown;

        // Lưu dữ liệu giả lập của Chi Tiết Phiếu Mượn theo Mã Phiếu
        private class ChiTietItem
        {
            public string MaSach { get; set; }
            public string TenSach { get; set; }
            public int SoLuong { get; set; }
            public string NgayTra { get; set; }
            public decimal TienPhat { get; set; }
            public string TinhTrang { get; set; }
        }
        private Dictionary<string, List<ChiTietItem>> mockChiTietData = new Dictionary<string, List<ChiTietItem>>();

        // Thông tin phiếu gắn vào Tag của dòng (không phải đọc/ghép lại từ chuỗi hiển thị)
        private class PhieuItem
        {
            public string Ma { get; set; } = "";
            public DateTime HanTra { get; set; }
        }

        private const string ChuaTra = "Chưa trả";

        private readonly string _currentUser;      // thủ thư đang đăng nhập (ghi vào phiếu)
        private ChiTietItem? _selectedChiTiet;
        private bool _loadingChiTiet;
        private string? _loadedMaPhieu;
        private int _soPhieuTiepTheo = 1;
        private List<SachItem> _kho = new List<SachItem>();
        private List<DocGiaItem> _docGias = new List<DocGiaItem>();

        public MuonTraControl() : this(string.Empty) { }

        public MuonTraControl(string currentUser)
        {
            _currentUser = currentUser;
            InitializeComponent();
            SetupMuonTraUI();
            LoadMockData();
            UI.ScrollableView.Configure(this, new Size(1000, 620));
        }

        private void SetupMuonTraUI()
        {
            Dock = DockStyle.Fill;
            BackColor = PageBackground;
            Padding = new Padding(20);

            var createLoan = new Panel { Dock = DockStyle.Top, Height = 212, BackColor = SurfaceColor, Padding = new Padding(16) };
            var steps = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            steps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 29));
            steps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
            steps.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            var readerStep = new Panel { Dock = DockStyle.Fill };
            var booksStep = new Panel { Dock = DockStyle.Fill };
            var confirmStep = new Panel { Dock = DockStyle.Fill };
            AddLabel(readerStep, "1. Chọn độc giả", 0, 0);
            AddLabel(booksStep, "2. Chọn sách", 0, 0);
            AddLabel(confirmStep, "3. Kiểm tra & lập phiếu", 0, 0);
            cboDocGia = new ComboBox
            {
                Location = new Point(0, 40), Width = 245, DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10), AccessibleName = "Độc giả mượn sách"
            };
            readerStep.Controls.Add(cboDocGia);
            readerStep.Controls.Add(new Label
            {
                Text = "Chọn độc giả có thẻ đang hoạt động.", Location = new Point(0, 80),
                Size = new Size(245, 48), Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted
            });
            clbSachMuon = new CheckedListBox
            {
                Location = new Point(0, 40), Size = new Size(345, 130), Font = new Font("Segoe UI", 10),
                BackColor = SurfaceColor, BorderStyle = BorderStyle.FixedSingle, CheckOnClick = true,
                HorizontalScrollbar = true, AccessibleName = "Chọn sách cần mượn"
            };
            booksStep.Controls.Add(clbSachMuon);
            AddLabel(confirmStep, "Ngày mượn", 0, 34);
            AddLabel(confirmStep, "Hạn trả", 136, 34);
            dtpNgayMuon = new DateTimePicker
            {
                Location = new Point(0, 58), Width = 125, Font = new Font("Segoe UI", 10),
                Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = DateTime.Today, Enabled = false
            };
            dtpHanTra = new DateTimePicker
            {
                Location = new Point(136, 58), Width = 125, Font = new Font("Segoe UI", 10),
                Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Value = DateTime.Today.AddDays(BusinessRules.SoNgayMuonMacDinh)
            };
            var selectionSummary = new Label
            {
                Location = new Point(0, 96), Size = new Size(265, 24), Font = new Font("Segoe UI", 9.5f),
                ForeColor = UI.AppTheme.Muted, Text = $"Đã chọn 0 / {BusinessRules.SoSachToiDaMoiPhieu} sách"
            };
            clbSachMuon.ItemCheck += (s, e) =>
            {
                int count = clbSachMuon.CheckedItems.Count
                    + (e.NewValue == CheckState.Checked ? 1 : 0) - (e.CurrentValue == CheckState.Checked ? 1 : 0);
                selectionSummary.Text = $"Đã chọn {count} / {BusinessRules.SoSachToiDaMoiPhieu} sách";
                selectionSummary.ForeColor = count > BusinessRules.SoSachToiDaMoiPhieu ? UI.AppTheme.Danger : UI.AppTheme.Muted;
            };
            var btnLapPhieu = new Button { Text = "Lập phiếu mượn", Location = new Point(0, 130), Size = new Size(261, 38) };
            UI.AppTheme.StyleButton(btnLapPhieu, true);
            btnLapPhieu.Click += BtnLapPhieu_Click;
            confirmStep.Controls.AddRange(new Control[] { dtpNgayMuon, dtpHanTra, selectionSummary, btnLapPhieu });
            steps.Controls.Add(readerStep, 0, 0);
            steps.Controls.Add(booksStep, 1, 0);
            steps.Controls.Add(confirmStep, 2, 0);
            createLoan.Controls.Add(steps);

            var master = new Panel { Dock = DockStyle.Top, Height = 214, Padding = new Padding(0, 12, 0, 12) };
            var masterBox = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor, Padding = new Padding(12) };
            var filters = new Panel { Dock = DockStyle.Top, Height = 44 };
            AddLabel(filters, "Phiếu mượn", 0, 8);
            txtTimPhieu = new TextBox
            { Name = "SearchInput",
                AccessibleName = "Tìm phiếu mượn",
                Location = new Point(190, 4), Width = 300, Font = new Font("Segoe UI", 10),
                PlaceholderText = "Tìm mã phiếu hoặc tên độc giả..."
            };
            txtTimPhieu.TextChanged += (s, e) => FilterMasterGrid();
            cboLocTrangThai = new ComboBox
            {
                Location = new Point(510, 4), Width = 180, Font = new Font("Segoe UI", 10),
                DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Lọc trạng thái phiếu"
            };
            cboLocTrangThai.Items.AddRange(new object[] { "Tất cả trạng thái", "Đang mượn", "Quá hạn", "Đã hoàn tất" });
            cboLocTrangThai.SelectedIndex = 0;
            cboLocTrangThai.SelectedIndexChanged += (s, e) => FilterMasterGrid();
            filters.Controls.AddRange(new Control[] { txtTimPhieu, cboLocTrangThai });
            var btnXoaBoLoc = new Button
            {
                Text = "Xóa bộ lọc", Location = new Point(710, 0), Size = new Size(130, 34)
            };
            UI.AppTheme.StyleButton(btnXoaBoLoc);
            btnXoaBoLoc.Click += (s, e) =>
            {
                txtTimPhieu.Clear();
                cboLocTrangThai.SelectedIndex = 0;
                txtTimPhieu.Focus();
            };
            filters.Controls.Add(btnXoaBoLoc);
            dgvPhieuMuon = CreateStyledGrid();
            dgvPhieuMuon.Columns.Add("MaPhieu", "Mã phiếu");
            dgvPhieuMuon.Columns.Add("DocGia", "Độc giả");
            dgvPhieuMuon.Columns["DocGia"].FillWeight = 150;
            dgvPhieuMuon.Columns.Add("NhanVien", "Người lập");
            dgvPhieuMuon.Columns.Add("NgayMuon", "Ngày mượn");
            dgvPhieuMuon.Columns.Add("HanTra", "Hạn trả");
            dgvPhieuMuon.Columns.Add("TrangThai", "Trạng thái");
            dgvPhieuMuon.CurrentCellChanged += DgvPhieuMuon_CurrentCellChanged;
            masterBox.Controls.Add(dgvPhieuMuon);
            masterBox.Controls.Add(filters);
            master.Controls.Add(masterBox);

            var detail = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceColor, Padding = new Padding(12) };
            var returnAction = new Panel { Dock = DockStyle.Right, Width = 320, BackColor = UI.AppTheme.Background };
            AddLabel(returnAction, "Xác nhận trả sách", 12, 10);
            lblSachDangChon = new Label
            {
                Text = "Chọn sách trong phiếu bên trái.", Location = new Point(12, 36), Size = new Size(296, 38),
                Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextColor, AutoEllipsis = true
            };
            AddLabel(returnAction, "Ngày trả", 12, 86);
            dtpNgayTra = new DateTimePicker
            {
                Location = new Point(114, 82), Width = 190, Font = new Font("Segoe UI", 10),
                Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Value = DateTime.Today, Enabled = false
            };
            AddLabel(returnAction, "Tình trạng", 12, 120);
            cboTinhTrangTra = new ComboBox
            {
                Location = new Point(114, 116), Width = 190, Font = new Font("Segoe UI", 9.5f), DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboTinhTrangTra.Items.AddRange(new object[]
            {
                "Nguyên vẹn (Tốt)", $"Rách / Bẩn nhẹ (+{BusinessRules.PhiSachRach:N0}đ)",
                $"Hư hỏng nặng / Mất (+{BusinessRules.PhiSachHuHong:N0}đ)"
            });
            cboTinhTrangTra.SelectedIndex = 0;
            cboTinhTrangTra.DropDownWidth = 340;
            cboTinhTrangTra.SelectedIndexChanged += (s, e) => TinhTienPhatTuDong();
            AddLabel(returnAction, "Tiền phạt (đ)", 12, 154);
            numTienPhat = new NumericUpDown
            {
                Location = new Point(114, 150), Width = 190, Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Maximum = BusinessRules.TienPhatToiDa, ThousandsSeparator = true, Enabled = false
            };
            lblFineBreakdown = new Label
            {
                Text = "Chọn sách để xem tiền phạt.", Location = new Point(12, 187), Size = new Size(296, 36),
                Font = new Font("Segoe UI", 9), ForeColor = UI.AppTheme.Muted
            };
            btnXacNhanTra = new Button
            {
                Text = "Xác nhận trả sách", Location = new Point(12, 230), Size = new Size(292, 38), Enabled = false
            };
            UI.AppTheme.StyleButton(btnXacNhanTra, true);
            btnXacNhanTra.Click += BtnXacNhanTra_Click;
            returnAction.Controls.AddRange(new Control[] { lblSachDangChon, dtpNgayTra, cboTinhTrangTra, numTienPhat, lblFineBreakdown, btnXacNhanTra });
            var detailLeft = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 12, 0) };
            detailLeft.Controls.Add(new Label
            {
                Text = "Sách trong phiếu đang chọn", Dock = DockStyle.Top, Height = 36,
                Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextColor
            });
            dgvChiTiet = CreateStyledGrid();
            dgvChiTiet.Columns.Add("MaSach", "Mã sách");
            dgvChiTiet.Columns.Add("TenSach", "Tên sách");
            dgvChiTiet.Columns["TenSach"].FillWeight = 200;
            dgvChiTiet.Columns.Add("SoLuong", "Số lượng");
            dgvChiTiet.Columns.Add("NgayTra", "Ngày trả");
            dgvChiTiet.Columns.Add("TienPhat", "Tiền phạt");
            dgvChiTiet.Columns.Add("TinhTrang", "Tình trạng");
            dgvChiTiet.CurrentCellChanged += DgvChiTiet_CurrentCellChanged;
            detailLeft.Controls.Add(dgvChiTiet);
            dgvChiTiet.BringToFront();
            lblSachChuaTra = new Label
            {
                Name = "LoanPendingCount", Dock = DockStyle.Bottom, Height = 32,
                Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            detailLeft.Controls.Add(lblSachChuaTra);
            detail.Controls.Add(detailLeft);
            detail.Controls.Add(returnAction);
            var loanTabs = new TabControl
            {
                Name = "LoanTabs", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10),
                Padding = new Point(18, 10)
            };
            var trackingPage = new TabPage("Theo dõi & trả sách") { BackColor = PageBackground };
            trackingPage.Controls.Add(detail);
            trackingPage.Controls.Add(master);
            var createPage = new TabPage("Lập phiếu mượn") { BackColor = PageBackground };
            createPage.Controls.Add(new Label
            {
                Text = $"Mỗi phiếu tối đa {BusinessRules.SoSachToiDaMoiPhieu} sách. Thời hạn mượn tối đa {BusinessRules.SoNgayMuonToiDa} ngày.\nChỉ sách còn trong kho mới xuất hiện trong danh sách chọn.",
                Dock = DockStyle.Fill, Padding = new Padding(16, 20, 16, 0),
                Font = new Font("Segoe UI", 10), ForeColor = UI.AppTheme.Muted
            });
            createPage.Controls.Add(createLoan);
            loanTabs.TabPages.Add(trackingPage);
            loanTabs.TabPages.Add(createPage);
            Controls.Add(loanTabs);
            UI.ControlHints.Attach(this,
                (dtpNgayMuon, "Ngày mượn được ghi nhận là ngày lập phiếu."),
                (dtpNgayTra, "Ngày trả được ghi nhận tự động khi xác nhận trả sách."),
                (numTienPhat, "Tiền phạt được tính từ số ngày quá hạn và tình trạng sách khi trả."),
                (btnXacNhanTra, "Chọn một cuốn sách chưa trả trong phiếu để xác nhận nhận lại sách."));
        }

        // =========================================================
        // HÀM HỖ TRỢ & XỬ LÝ NGHIỆP VỤ FRONTEND
        // =========================================================
        private DataGridView CreateStyledGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = SurfaceColor,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                ColumnHeadersHeight = 34,
                RowTemplate = { Height = 30 },
                GridColor = UI.AppTheme.Border
            };

            dgv.ColumnHeadersDefaultCellStyle.BackColor = UI.AppTheme.Background;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = UI.AppTheme.Text;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            dgv.DefaultCellStyle.BackColor = SurfaceColor;
            dgv.DefaultCellStyle.ForeColor = TextColor;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 240, 238);
            dgv.DefaultCellStyle.SelectionForeColor = TextColor;
            return dgv;
        }

        private void AddLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = TextColor,
                AutoSize = true
            });
        }

        private void LoadMockData()
        {
            // Độc giả (mô phỏng dữ liệu từ API). Chỉ độc giả đang hoạt động mới xuất hiện để lập phiếu.
            _docGias = new List<DocGiaItem>
            {
                new DocGiaItem { MaDocGia = "DG001", HoTen = "Nguyễn Văn A", HoatDong = true },
                new DocGiaItem { MaDocGia = "DG002", HoTen = "Trần Thị B", HoatDong = true },
                new DocGiaItem { MaDocGia = "DG003", HoTen = "Lê Hoàng C", HoatDong = false }
            };
            cboDocGia.Items.Clear();
            foreach (var dg in _docGias)
            {
                if (dg.HoatDong) cboDocGia.Items.Add(dg);
            }
            if (cboDocGia.Items.Count > 0) cboDocGia.SelectedIndex = 0;

            // Kho sách (mô phỏng). Số lượng còn được trừ/cộng khi mượn/trả.
            _kho = new List<SachItem>
            {
                new SachItem { MaSach = "S01", TenSach = "Clean Code - Mã Sạch", SoLuongCon = 15 },
                new SachItem { MaSach = "S02", TenSach = "Giáo trình Lập trình C# .NET", SoLuongCon = 42 },
                new SachItem { MaSach = "S04", TenSach = "Thiết kế Cơ sở dữ liệu SQL Server", SoLuongCon = 8 },
                new SachItem { MaSach = "S05", TenSach = "Kiến trúc Phần mềm Hiện đại", SoLuongCon = 5 }
            };
            RefreshSachList();

            // Chi tiết phiếu trước, rồi mới thêm dòng phiếu (CurrentCellChanged sẽ đọc chi tiết)
            mockChiTietData["PM-001"] = new List<ChiTietItem>
            {
                new ChiTietItem { MaSach = "S01", TenSach = "Clean Code - Mã Sạch", SoLuong = 1, NgayTra = ChuaTra, TienPhat = 0, TinhTrang = "Đang mượn" },
                new ChiTietItem { MaSach = "S02", TenSach = "Giáo trình Lập trình C# .NET", SoLuong = 1, NgayTra = "14/10/2026", TienPhat = 0, TinhTrang = "Nguyên vẹn (Tốt)" }
            };
            mockChiTietData["PM-002"] = new List<ChiTietItem>
            {
                new ChiTietItem { MaSach = "S04", TenSach = "Thiết kế Cơ sở dữ liệu SQL Server", SoLuong = 1, NgayTra = ChuaTra, TienPhat = 0, TinhTrang = "Đang mượn" }
            };

            ThemDongPhieu("PM-001", "Nguyễn Văn A", "thuthu01", new DateTime(2026, 10, 1), new DateTime(2026, 10, 15));
            ThemDongPhieu("PM-002", "Trần Thị B", "admin", new DateTime(2026, 10, 12), new DateTime(2026, 10, 26));
            _soPhieuTiepTheo = 3;

            CapNhatTrangThaiTatCa();

            if (dgvPhieuMuon.Rows.Count > 0)
            {
                dgvPhieuMuon.CurrentCell = dgvPhieuMuon.Rows[0].Cells[0];
                LoadChiTietByMaPhieu("PM-001");
            }
        }

        private DataGridViewRow ThemDongPhieu(string ma, string docGia, string nhanVien, DateTime ngayMuon, DateTime hanTra)
        {
            int idx = dgvPhieuMuon.Rows.Add(ma, docGia, nhanVien,
                ngayMuon.ToString("dd/MM/yyyy"), hanTra.ToString("dd/MM/yyyy"), "Đang mượn");
            var row = dgvPhieuMuon.Rows[idx];
            row.Tag = new PhieuItem { Ma = ma, HanTra = hanTra }; // dữ liệu thật nằm ở Tag, không phải parse từ chữ hiển thị
            return row;
        }

        private void RefreshSachList()
        {
            clbSachMuon.Items.Clear();
            foreach (var s in _kho)
            {
                if (s.SoLuongCon > 0) clbSachMuon.Items.Add(s);
            }
        }

        // Trạng thái phiếu được TÍNH từ chi tiết + hạn trả, không lưu cứng nên không bị lỗi thời
        private string TinhTrangPhieu(string ma, DateTime hanTra)
        {
            if (mockChiTietData.TryGetValue(ma, out var ds) && ds.Count > 0 && ds.TrueForAll(ct => ct.NgayTra != ChuaTra))
                return "Đã hoàn tất";
            return hanTra.Date < DateTime.Today ? "Quá hạn" : "Đang mượn";
        }

        private void CapNhatTrangThai(DataGridViewRow row)
        {
            if (row.Tag is PhieuItem p)
                row.Cells["TrangThai"].Value = TinhTrangPhieu(p.Ma, p.HanTra);
        }

        private void CapNhatTrangThaiTatCa()
        {
            foreach (DataGridViewRow row in dgvPhieuMuon.Rows)
                CapNhatTrangThai(row);
        }

        private void DgvPhieuMuon_CurrentCellChanged(object? sender, EventArgs e)
        {
            string maPhieu = dgvPhieuMuon.CurrentRow?.Cells["MaPhieu"].Value?.ToString() ?? "";
            if (maPhieu != _loadedMaPhieu)
                LoadChiTietByMaPhieu(maPhieu);
        }

        private void LoadChiTietByMaPhieu(string maPhieu)
        {
            _loadingChiTiet = true;
            try
            {
                _loadedMaPhieu = maPhieu;
                dgvChiTiet.Rows.Clear();
                ResetReturnSelection();
                lblSachChuaTra.Text = "Chọn một phiếu mượn để xem số sách chưa trả.";
                if (mockChiTietData.TryGetValue(maPhieu, out var items))
                {
                    int pending = items.Where(item => item.NgayTra == ChuaTra).Sum(item => item.SoLuong);
                    lblSachChuaTra.Text = $"Chưa trả: {pending} / {items.Sum(item => item.SoLuong)} cuốn sách";
                    foreach (var item in items)
                        dgvChiTiet.Rows.Add(item.MaSach, item.TenSach, item.SoLuong, item.NgayTra, item.TienPhat.ToString("N0"), item.TinhTrang);
                }
                UI.GridSelection.Clear(dgvChiTiet);
            }
            finally { _loadingChiTiet = false; }
        }

        private void ResetReturnSelection()
        {
            _selectedChiTiet = null;
            btnXacNhanTra.Enabled = false;
            cboTinhTrangTra.Enabled = false;
            cboTinhTrangTra.SelectedIndex = 0;
            lblSachDangChon.Text = "Chọn sách trong phiếu bên trái.";
            lblFineBreakdown.Text = "Chọn sách để xem tiền phạt.";
            dtpNgayTra.Value = DateTime.Today;
            numTienPhat.Value = 0;
        }

        // Lấy chi tiết theo Mã sách (không dùng chỉ số dòng, vì lưới có thể bị sắp xếp lại khi bấm tiêu đề cột)
        private ChiTietItem? LayChiTietDangChon(int rowIndex)
        {
            if (dgvPhieuMuon.CurrentRow == null || rowIndex < 0 || rowIndex >= dgvChiTiet.Rows.Count) return null;
            string maPhieu = dgvPhieuMuon.CurrentRow.Cells["MaPhieu"].Value?.ToString() ?? "";
            string maSach = dgvChiTiet.Rows[rowIndex].Cells["MaSach"].Value?.ToString() ?? "";
            if (!mockChiTietData.TryGetValue(maPhieu, out var ds)) return null;
            return ds.Find(c => c.MaSach == maSach);
        }

        private void DgvChiTiet_CurrentCellChanged(object? sender, EventArgs e)
        {
            if (_loadingChiTiet) return;
            var item = LayChiTietDangChon(dgvChiTiet.CurrentRow?.Index ?? -1);
            if (item == null)
            {
                ResetReturnSelection();
                return;
            }
            if (ReferenceEquals(item, _selectedChiTiet)) return;

            _selectedChiTiet = item;
            lblSachDangChon.Text = item.TenSach;

            bool chuaTra = item.NgayTra == ChuaTra;
            btnXacNhanTra.Enabled = chuaTra;
            cboTinhTrangTra.Enabled = chuaTra;

            if (chuaTra)
            {
                cboTinhTrangTra.SelectedIndex = 0;
                TinhTienPhatTuDong();
            }
            else
            {
                cboTinhTrangTra.SelectedItem = item.TinhTrang;
                numTienPhat.Value = Math.Min(BusinessRules.TienPhatToiDa, item.TienPhat);
                lblFineBreakdown.Text = "Sách đã trả. Tiền phạt đã được ghi nhận.";
            }
        }

        // Quy tắc: phạt = số ngày quá hạn x mức phạt/ngày + phí hư hỏng. Các mức lấy từ BusinessRules (sau này từ API cấu hình).
        private void TinhTienPhatTuDong()
        {
            if (_selectedChiTiet == null || _selectedChiTiet.NgayTra != ChuaTra
                || dgvPhieuMuon.CurrentRow?.Tag is not PhieuItem p) return;
            dtpNgayTra.Value = DateTime.Today;

            decimal phatQuaHan = 0;
            int soNgayTre = (DateTime.Today - p.HanTra.Date).Days;
            if (soNgayTre > 0)
                phatQuaHan = soNgayTre * BusinessRules.MucPhatMoiNgay;

            decimal phatHuHong = 0;
            if (cboTinhTrangTra.SelectedIndex == 1) phatHuHong = BusinessRules.PhiSachRach;
            else if (cboTinhTrangTra.SelectedIndex == 2) phatHuHong = BusinessRules.PhiSachHuHong;

            // Chặn trần để không bao giờ vượt Maximum của NumericUpDown (tránh ArgumentOutOfRangeException)
            numTienPhat.Value = Math.Min(BusinessRules.TienPhatToiDa, phatQuaHan + phatHuHong);
            lblFineBreakdown.Text = $"Trễ {Math.Max(0, soNgayTre)} ngày: {phatQuaHan:N0}đ · Hư hỏng: {phatHuHong:N0}đ";
        }

        private void BtnLapPhieu_Click(object? sender, EventArgs e)
        {
            // 1. Độc giả phải được chọn và đang hoạt động
            if (cboDocGia.SelectedItem is not DocGiaItem docGia)
            {
                MessageBox.Show("Vui lòng chọn độc giả!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!docGia.HoatDong)
            {
                MessageBox.Show("Độc giả này đang bị khóa thẻ! Chỉ độc giả trạng thái Hoạt động mới được mượn sách.",
                                "Từ chối lập phiếu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 2. Kiểm tra ngày
            DateTime ngayMuon = dtpNgayMuon.Value.Date;
            DateTime hanTra = dtpHanTra.Value.Date;
            if (hanTra < ngayMuon)
            {
                MessageBox.Show("Ngày hẹn trả không được nhỏ hơn ngày mượn sách!",
                                "Lỗi ngày tháng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if ((hanTra - ngayMuon).Days > BusinessRules.SoNgayMuonToiDa)
            {
                MessageBox.Show($"Thời hạn mượn tối đa là {BusinessRules.SoNgayMuonToiDa} ngày!",
                                "Vượt thời hạn mượn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 3. Kiểm tra số sách
            if (clbSachMuon.CheckedItems.Count == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 ấn phẩm để mượn!",
                                "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (clbSachMuon.CheckedItems.Count > BusinessRules.SoSachToiDaMoiPhieu)
            {
                MessageBox.Show($"Mỗi phiếu chỉ được mượn tối đa {BusinessRules.SoSachToiDaMoiPhieu} ấn phẩm!",
                                "Vượt số sách tối đa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var chon = clbSachMuon.CheckedItems.Cast<SachItem>().ToList();
            foreach (var s in chon)
            {
                if (s.SoLuongCon <= 0)
                {
                    MessageBox.Show($"Ấn phẩm [{s.TenSach}] đã hết trong kho!", "Hết sách", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    RefreshSachList();
                    return;
                }
            }

            // 4. Ghi phiếu + trừ tồn kho (khi có API: cùng một transaction ở server)
            string maPhieu = $"PM-{_soPhieuTiepTheo:000}";
            _soPhieuTiepTheo++;

            var chiTietList = new List<ChiTietItem>();
            foreach (var s in chon)
            {
                chiTietList.Add(new ChiTietItem
                {
                    MaSach = s.MaSach,
                    TenSach = s.TenSach,
                    SoLuong = 1,
                    NgayTra = ChuaTra,
                    TienPhat = 0,
                    TinhTrang = "Đang mượn"
                });
                s.SoLuongCon -= 1;
            }
            mockChiTietData[maPhieu] = chiTietList;

            string nguoiLap = string.IsNullOrEmpty(_currentUser) ? "(không rõ)" : _currentUser;
            var row = ThemDongPhieu(maPhieu, docGia.HoTen, nguoiLap, ngayMuon, hanTra);
            CapNhatTrangThai(row);

            RefreshSachList(); // làm mới danh sách (đồng thời bỏ tích chọn)

            MessageBox.Show($"Đã lập phiếu mượn [{maPhieu}] và trừ tồn kho {chon.Count} ấn phẩm.",
                            "Ghi sổ thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnXacNhanTra_Click(object? sender, EventArgs e)
        {
            if (_selectedChiTiet == null || dgvPhieuMuon.CurrentRow == null || dgvChiTiet.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn một cuốn sách trong bảng Chi tiết bên trái để xác nhận trả!",
                                "Nhắc nhở", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string maPhieu = dgvPhieuMuon.CurrentRow.Cells["MaPhieu"].Value?.ToString() ?? "";
            var item = LayChiTietDangChon(dgvChiTiet.CurrentRow.Index);
            if (item == null || !ReferenceEquals(item, _selectedChiTiet)) return;

            if (item.NgayTra != ChuaTra)
            {
                MessageBox.Show("Ấn phẩm này đã được trả trước đó rồi!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            TinhTienPhatTuDong();
            if (MessageBox.Show($"Xác nhận nhận trả ấn phẩm [{item.TenSach}] với tiền phạt {numTienPhat.Value:N0}đ?",
                    "Xác nhận trả sách", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            bool matHuNang = cboTinhTrangTra.SelectedIndex == 2;

            // Cập nhật chi tiết trả sách (ngày trả = hôm nay)
            item.NgayTra = DateTime.Today.ToString("dd/MM/yyyy");
            item.TienPhat = numTienPhat.Value;
            item.TinhTrang = cboTinhTrangTra.SelectedItem?.ToString() ?? "";

            // Cộng lại kho, trừ trường hợp hư hỏng nặng / mất (không nhập lại kho)
            if (!matHuNang)
            {
                var s = _kho.Find(x => x.MaSach == item.MaSach);
                if (s != null) s.SoLuongCon += item.SoLuong;
                RefreshSachList();
            }

            LoadChiTietByMaPhieu(maPhieu);
            CapNhatTrangThai(dgvPhieuMuon.CurrentRow);

            string ghiChuKho = matHuNang ? "Sách hư hỏng nặng/mất nên không nhập lại kho." : "Đã cộng lại số lượng tồn kho.";
            if (dgvPhieuMuon.CurrentRow.Cells["TrangThai"].Value?.ToString() == "Đã hoàn tất")
            {
                MessageBox.Show($"Đã nhận trả sách! Toàn bộ sách trong phiếu [{maPhieu}] đã được trả đủ -> Phiếu chuyển sang [Đã hoàn tất].\n{ghiChuKho}",
                                "Hoàn tất phiếu mượn", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show($"Đã ghi nhận trả cuốn sách này. {ghiChuKho}",
                                "Trả sách thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void FilterMasterGrid()
        {
            string kw = txtTimPhieu.Text.Trim().ToLower();
            string status = cboLocTrangThai.SelectedIndex > 0 ? cboLocTrangThai.SelectedItem?.ToString() ?? "" : "";

            CapNhatTrangThaiTatCa();

            // Không thể ẩn dòng đang là dòng hiện hành (ném InvalidOperationException) -> bỏ chọn trước
            dgvPhieuMuon.CurrentCell = null;

            foreach (DataGridViewRow row in dgvPhieuMuon.Rows)
            {
                string ma = row.Cells["MaPhieu"].Value?.ToString()?.ToLower() ?? "";
                string dg = row.Cells["DocGia"].Value?.ToString()?.ToLower() ?? "";
                string tt = row.Cells["TrangThai"].Value?.ToString() ?? "";

                bool matchKw = string.IsNullOrEmpty(kw) || ma.Contains(kw) || dg.Contains(kw);
                bool matchSt = string.IsNullOrEmpty(status) || tt == status;

                row.Visible = matchKw && matchSt;
            }

            // Chọn lại dòng hiển thị đầu tiên để bảng chi tiết khớp với bảng phiếu
            var first = dgvPhieuMuon.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Visible);
            if (first != null)
                dgvPhieuMuon.CurrentCell = first.Cells[0];
            else
                LoadChiTietByMaPhieu("");
        }
    }
}
