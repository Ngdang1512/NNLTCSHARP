using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace QuanLyThuVien.Desktop.UserControls
{
    public partial class BaoCaoControl : UserControl
    {
        private readonly Color PageBackground = UI.AppTheme.Background;
        private readonly Color SurfaceColor = UI.AppTheme.Surface;
        private readonly Color TextColor = UI.AppTheme.Text;
        private readonly Color AccentColor = UI.AppTheme.Text;
        private readonly Color PrimaryColor = UI.AppTheme.Primary;

        private ComboBox cboLoaiBaoCao;
        private DateTimePicker dtpTuNgay;
        private DateTimePicker dtpDenNgay;
        private DataGridView dgvBaoCao;
        private Label lblTongKet;

        public BaoCaoControl()
        {
            InitializeComponent();
            SetupBaoCaoUI();
            LoadReportData(0);
            UI.ScrollableView.Configure(this, new Size(1000, 500));
        }

        private void SetupBaoCaoUI()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = PageBackground;
            this.Padding = new Padding(20);

            // ==========================================
            // 1. THANH CÔNG CỤ LỌC & XUẤT BÁO CÁO (TOP PANEL)
            // ==========================================
            Panel pnlFilter = new Panel
            {
                Dock = DockStyle.Top,
                Height = 135,
                BackColor = SurfaceColor,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15)
            };

            Label lblTitle = new Label
            {
                Text = "Báo cáo thư viện",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = AccentColor,
                Location = new Point(15, 12),
                AutoSize = true
            };
            pnlFilter.Controls.Add(lblTitle);

            Label lblLoai = new Label
            {
                Text = "Loại báo cáo:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(15, 55),
                AutoSize = true
            };

            cboLoaiBaoCao = new ComboBox
            {
                Location = new Point(110, 52),
                Width = 260,
                Font = new Font("Segoe UI", 10),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboLoaiBaoCao.Items.AddRange(new object[] {
                "Sách đang mượn & quá hạn",
                "Sách được mượn nhiều",
                "Tiền phạt"
            });
            cboLoaiBaoCao.SelectedIndex = 0;
            cboLoaiBaoCao.SelectedIndexChanged += (s, e) => { if (KiemTraKhoangNgay()) LoadReportData(cboLoaiBaoCao.SelectedIndex); };

            Label lblTu = new Label
            {
                Text = "Từ ngày:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(390, 55),
                AutoSize = true
            };

            dtpTuNgay = new DateTimePicker
            {
                Location = new Point(455, 52),
                Width = 115,
                Font = new Font("Segoe UI", 9.5f),
                Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Value = new DateTime(2026, 10, 1)
            };

            Label lblDen = new Label
            {
                Text = "Đến ngày:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(585, 55),
                AutoSize = true
            };

            dtpDenNgay = new DateTimePicker
            {
                Location = new Point(660, 52),
                Width = 115,
                Font = new Font("Segoe UI", 9.5f),
                Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy",
                Value = DateTime.Now
            };

            Button btnLoc = new Button
            {
                Text = "Lọc dữ liệu",
                Location = new Point(110, 90), // Hàng thứ 2 để không bị tràn khỏi panel khi cửa sổ hẹp
                Size = new Size(130, 34),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = Color.FromArgb(180, 120, 20),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            UI.AppTheme.StyleButton(btnLoc);
            btnLoc.Click += (s, e) => { if (KiemTraKhoangNgay()) LoadReportData(cboLoaiBaoCao.SelectedIndex); };

            Button btnXuatExcel = new Button
            {
                Text = "Xuất CSV",
                Location = new Point(255, 90),
                Size = new Size(185, 34),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = PrimaryColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            UI.AppTheme.StyleButton(btnXuatExcel, true);
            btnXuatExcel.Click += BtnXuatExcel_Click;

            pnlFilter.Controls.AddRange(new Control[] {
                lblLoai, cboLoaiBaoCao, lblTu, dtpTuNgay, lblDen, dtpDenNgay, btnLoc, btnXuatExcel
            });
            var presets = new[] { "Hôm nay", "Tháng này", "Tháng trước" };
            for (int i = 0; i < presets.Length; i++)
            {
                int period = i;
                var preset = new Button
                {
                    Text = presets[i], Location = new Point(465 + i * 140, 90), Size = new Size(125, 34)
                };
                UI.AppTheme.StyleButton(preset);
                preset.Click += (s, e) =>
                {
                    DateTime today = DateTime.Today;
                    DateTime monthStart = new DateTime(today.Year, today.Month, 1);
                    dtpTuNgay.Value = period == 0 ? today : period == 1 ? monthStart : monthStart.AddMonths(-1);
                    dtpDenNgay.Value = period == 2 ? monthStart.AddDays(-1) : today;
                    LoadReportData(cboLoaiBaoCao.SelectedIndex);
                };
                pnlFilter.Controls.Add(preset);
            }

            // ==========================================
            // 2. THANH TỔNG KẾT SỐ LIỆU (BOTTOM BAR)
            // ==========================================
            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 65,
                BackColor = UI.AppTheme.Background,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(15, 10, 15, 0)
            };

            lblTongKet = new Label
            {
                Text = "Tổng kết: Đang hiển thị 0 dòng dữ liệu.",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = AccentColor,
                AutoSize = false,
                Dock = DockStyle.Fill
            };
            pnlFooter.Controls.Add(lblTongKet);

            // ==========================================
            // 3. BẢNG HIỂN THỊ BÁO CÁO (MIDDLE FILL)
            // ==========================================
            Panel pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SurfaceColor,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(12)
            };

            dgvBaoCao = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = SurfaceColor,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 32 },
                GridColor = UI.AppTheme.Border
            };

            dgvBaoCao.ColumnHeadersDefaultCellStyle.BackColor = UI.AppTheme.Background;
            dgvBaoCao.ColumnHeadersDefaultCellStyle.ForeColor = UI.AppTheme.Text;
            dgvBaoCao.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            dgvBaoCao.DefaultCellStyle.BackColor = SurfaceColor;
            dgvBaoCao.DefaultCellStyle.ForeColor = TextColor;
            dgvBaoCao.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 240, 238);
            dgvBaoCao.DefaultCellStyle.SelectionForeColor = TextColor;

            pnlGrid.Controls.Add(dgvBaoCao);

            this.Controls.Add(pnlGrid);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlFilter);
            UI.ControlHints.Attach(this,
                (dtpTuNgay, "Ngày bắt đầu của kỳ báo cáo. Có thể dùng các nút chọn nhanh ở phía dưới."),
                (dtpDenNgay, "Ngày kết thúc của kỳ báo cáo, bao gồm cả ngày được chọn."),
                (btnXuatExcel, "Xuất báo cáo đang hiển thị thành CSV, có thể mở bằng Excel."));
        }

        // Từ ngày không được lớn hơn Đến ngày
        private bool KiemTraKhoangNgay()
        {
            if (dtpTuNgay.Value.Date > dtpDenNgay.Value.Date)
            {
                MessageBox.Show("\"Từ ngày\" không được lớn hơn \"Đến ngày\"!", "Khoảng ngày không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dtpTuNgay.Focus();
                return false;
            }
            return true;
        }

        private bool TrongKhoang(DateTime d) => d.Date >= dtpTuNgay.Value.Date && d.Date <= dtpDenNgay.Value.Date;

        private void LoadReportData(int reportType)
        {
            dgvBaoCao.Columns.Clear();
            dgvBaoCao.Rows.Clear();

            // TODO(API): thay dữ liệu mẫu dưới đây bằng dữ liệu từ API, truyền Từ ngày/Đến ngày lên server để lọc.
            if (reportType == 0)
            {
                // Báo cáo 1: Sách đang mượn & Quá hạn (lọc theo Ngày mượn)
                dgvBaoCao.Columns.Add("MaPhieu", "Mã phiếu");
                dgvBaoCao.Columns.Add("DocGia", "Độc giả");
                dgvBaoCao.Columns.Add("SDT", "Điện thoại");
                dgvBaoCao.Columns.Add("TenSach", "Tên sách");
                dgvBaoCao.Columns.Add("NgayMuon", "Ngày mượn");
                dgvBaoCao.Columns.Add("HanTra", "Hạn trả");
                dgvBaoCao.Columns.Add("TinhTrang", "Tình trạng");

                var mau = new (string Ma, string DG, string Sdt, string Sach, DateTime Muon, DateTime Han)[]
                {
                    ("PM-001", "Nguyễn Văn A", "0901234567", "Clean Code - Mã Sạch", new DateTime(2026, 10, 1), new DateTime(2026, 10, 15)),
                    ("PM-002", "Trần Thị B", "0912345678", "Thiết kế CSDL SQL Server", new DateTime(2026, 10, 12), new DateTime(2026, 10, 26)),
                    ("PM-003", "Lê Hoàng C", "0987654321", "Nhà Giả Kim", new DateTime(2026, 10, 5), new DateTime(2026, 10, 19))
                };

                int tong = 0, quaHan = 0;
                foreach (var m in mau)
                {
                    if (!TrongKhoang(m.Muon)) continue;
                    int ngayTre = (DateTime.Today - m.Han.Date).Days; // tính từ hạn trả, không ghi cứng
                    string tinhTrang = ngayTre > 0 ? $"Quá hạn ({ngayTre} ngày)" : "Đang mượn";
                    dgvBaoCao.Rows.Add(m.Ma, m.DG, m.Sdt, m.Sach, m.Muon.ToString("dd/MM/yyyy"), m.Han.ToString("dd/MM/yyyy"), tinhTrang);
                    tong++;
                    if (ngayTre > 0) quaHan++;
                }

                lblTongKet.Text = $"Đang mượn: {tong} sách  ·  Quá hạn: {quaHan} sách";
            }
            else if (reportType == 1)
            {
                // Báo cáo 2: Top Sách mượn nhiều (dữ liệu mẫu, chưa lọc theo ngày)
                dgvBaoCao.Columns.Add("Hang", "Thứ hạng");
                dgvBaoCao.Columns.Add("MaSach", "Mã sách");
                dgvBaoCao.Columns.Add("TenSach", "Tên sách");
                dgvBaoCao.Columns.Add("TheLoai", "Thể loại");
                dgvBaoCao.Columns.Add("SoLuotMuon", "Lượt mượn");

                dgvBaoCao.Rows.Add("Top 1", "S02", "Giáo trình Lập trình C# .NET", "Công nghệ thông tin", "48 lượt");
                dgvBaoCao.Rows.Add("Top 2", "S01", "Clean Code - Mã Sạch", "Công nghệ thông tin", "35 lượt");
                dgvBaoCao.Rows.Add("Top 3", "S03", "Nhà Giả Kim", "Văn học kinh điển", "29 lượt");

                lblTongKet.Text = "Công nghệ thông tin được mượn nhiều nhất. Số liệu minh họa, chưa lọc theo ngày.";
            }
            else
            {
                // Báo cáo 3: Tiền phạt (lọc theo Ngày trả)
                dgvBaoCao.Columns.Add("MaPhieu", "Mã phiếu");
                dgvBaoCao.Columns.Add("DocGia", "Độc giả");
                dgvBaoCao.Columns.Add("TenSach", "Sách vi phạm");
                dgvBaoCao.Columns.Add("NgayTra", "Ngày trả");
                dgvBaoCao.Columns.Add("LyDo", "Lý do");
                dgvBaoCao.Columns.Add("SoTien", "Tiền phạt (đ)");

                var mau = new (string Ma, string DG, string Sach, DateTime Tra, string LyDo, decimal Tien)[]
                {
                    ("PM-000", "Phạm Minh D", "Đắc Nhân Tâm", new DateTime(2026, 10, 10), "Trễ hạn 4 ngày", 20000m),
                    ("PM-004", "Hoàng Thị E", "Cấu trúc dữ liệu & Giải thuật", new DateTime(2026, 10, 18), "Rách bìa nhẹ + Trễ 2 ngày", 30000m)
                };

                decimal tongTien = 0;
                foreach (var m in mau)
                {
                    if (!TrongKhoang(m.Tra)) continue;
                    dgvBaoCao.Rows.Add(m.Ma, m.DG, m.Sach, m.Tra.ToString("dd/MM/yyyy"), m.LyDo, m.Tien.ToString("N0"));
                    tongTien += m.Tien;
                }

                lblTongKet.Text = $"Tổng tiền phạt trong kỳ: {tongTien:N0} đ";
            }
        }

        // Chống CSV/Formula injection: ô bắt đầu bằng = + - @ (hoặc tab/CR) sẽ bị Excel chạy như công thức.
        // Dữ liệu như tên độc giả có thể do người dùng Web nhập, nên phải vô hiệu hóa bằng dấu nháy đơn.
        private static string CsvCell(string? value)
        {
            string v = value ?? "";
            if (v.Length > 0 && "=+-@\t\r".IndexOf(v[0]) >= 0)
                v = "'" + v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        // Chức năng mở rộng ăn điểm cộng: Xuất trực tiếp DataGridView ra file CSV (Đọc bằng Excel có tiếng Việt UTF-8)
        private void BtnXuatExcel_Click(object sender, EventArgs e)
        {
            if (dgvBaoCao.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu để xuất báo cáo!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV Excel File (*.csv)|*.csv";
                sfd.FileName = $"BaoCaoThuVien_{DateTime.Now:yyyyMMdd_HHmm}.csv";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder();

                        // Dòng "sep=," để Excel luôn tách cột bằng dấu phẩy, bất kể cài đặt vùng (vi-VN thường dùng dấu ;)
                        sb.AppendLine("sep=,");

                        // Ghi dòng tiêu đề cột
                        for (int i = 0; i < dgvBaoCao.Columns.Count; i++)
                        {
                            sb.Append(CsvCell(dgvBaoCao.Columns[i].HeaderText));
                            if (i < dgvBaoCao.Columns.Count - 1) sb.Append(",");
                        }
                        sb.AppendLine();

                        // Ghi từng dòng dữ liệu
                        foreach (DataGridViewRow row in dgvBaoCao.Rows)
                        {
                            for (int i = 0; i < dgvBaoCao.Columns.Count; i++)
                            {
                                sb.Append(CsvCell(row.Cells[i].Value?.ToString()));
                                if (i < dgvBaoCao.Columns.Count - 1) sb.Append(",");
                            }
                            sb.AppendLine();
                        }

                        // Lưu với UTF8-BOM để mở bằng Microsoft Excel không bị lỗi font tiếng Việt
                        File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));

                        if (MessageBox.Show($"Đã lưu báo cáo tại:\n{sfd.FileName}\n\nMở thư mục chứa báo cáo?",
                                "Xuất báo cáo thành công", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            try
                            {
                                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{sfd.FileName}\"") { UseShellExecute = true });
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show($"Báo cáo đã được lưu nhưng chưa thể mở thư mục.\n{sfd.FileName}\n\n{ex.Message}",
                                    "Mở thư mục", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi lưu file: {ex.Message}", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
