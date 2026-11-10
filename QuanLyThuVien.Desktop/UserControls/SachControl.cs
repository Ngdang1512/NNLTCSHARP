using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace QuanLyThuVien.Desktop.UserControls
{
    public partial class SachControl : UserControl
    {
        // Bảng màu giao diện dùng chung
        private readonly Color PageBackground = UI.AppTheme.Background;
        private readonly Color SurfaceColor = UI.AppTheme.Surface;
        private readonly Color TextColor = UI.AppTheme.Text;
        private readonly Color AccentColor = UI.AppTheme.Primary;
        private readonly Color BorderColor = UI.AppTheme.Border;

        // Các Control nhập liệu (Bám sát bảng Sach & Sach_TacGia)
        private TextBox txtMaSach;
        private TextBox txtTenSach;
        private TextBox txtISBN;
        private ComboBox cboTheLoai;
        private CheckedListBox clbTacGia;
        private NumericUpDown numNamXB;
        private TextBox txtNhaXB;
        private NumericUpDown numSoLuong;
        private NumericUpDown numSoLuongCon;
        private TextBox txtMoTa;
        private PictureBox picBiaSach;
        private Button btnXoaBia = null!;
        private string currentImagePath = "";

        // Dữ liệu chưa có cột trong lưới (mô tả, ảnh bìa) gắn vào Tag của dòng để không bị mất khi chọn/sửa
        private class SachExtra
        {
            public string MoTa { get; set; } = "";
            public string AnhPath { get; set; } = "";
        }
        private const long AnhToiDaBytes = 2 * 1024 * 1024;

        // Các Control Tìm kiếm & Danh sách
        private TextBox txtTimKiem;
        private ComboBox cboLocTheLoai;
        private CheckBox chkHienThiDaXoa;
        private CheckBox chkChiConSach = null!;
        private DataGridView dgvSach;
        private Label lblKetQuaSach = null!;

        private UI.DraftGuard? _draftGuard;

        public SachControl()
        {
            InitializeComponent();
            SetupSachUI();
            LoadMockData();
            FilterGrid();
            UI.ScrollableView.Configure(this, new Size(1000, 600));
            _draftGuard!.AcceptChanges();
        }

        private void SetupSachUI()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = PageBackground;
            this.Padding = new Padding(20);

            // ==========================================
            // 1. KHU VỰC NHẬP LIỆU CHI TIẾT SÁCH (TOP PANEL)
            // ==========================================
            Panel pnlForm = new Panel
            {
                Dock = DockStyle.Top,
                Height = 290,
                BackColor = SurfaceColor,
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false,
                MinimumSize = new Size(820, 290)
            };

            Label lblFormTitle = new Label
            {
                Text = "Thông tin sách",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = AccentColor,
                Location = new Point(15, 10),
                AutoSize = true
            };
            pnlForm.Controls.Add(lblFormTitle);

            // --- CỘT 1: Mã sách, Tên sách, ISBN, Thể loại ---
            AddLabel(pnlForm, "Mã sách:", 15, 42);
            txtMaSach = AddTextBox(pnlForm, 105, 39, 90);
            txtMaSach.ReadOnly = true;
            txtMaSach.BackColor = UI.AppTheme.Background;
            txtMaSach.PlaceholderText = "Tự động";

            AddLabel(pnlForm, "ISBN (*):", 205, 42);
            txtISBN = AddTextBox(pnlForm, 270, 39, 130);
            txtISBN.MaxLength = 20;   // Sach.ISBN varchar(20)

            AddLabel(pnlForm, "Tên sách (*):", 15, 80);
            txtTenSach = AddTextBox(pnlForm, 105, 77, 295);
            txtTenSach.MaxLength = 200;   // Sach.TenSach nvarchar(200)

            AddLabel(pnlForm, "Thể loại (*):", 15, 118);
            cboTheLoai = new ComboBox
            {
                Location = new Point(105, 115),
                Width = 295,
                Font = new Font("Segoe UI", 10),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.White
            };
            pnlForm.Controls.Add(cboTheLoai);

            AddLabel(pnlForm, "Nhà XB:", 15, 156);
            txtNhaXB = AddTextBox(pnlForm, 105, 153, 165);
            txtNhaXB.MaxLength = 150;   // Sach.NhaXuatBan nvarchar(150)

            AddLabel(pnlForm, "Năm XB:", 280, 156);
            numNamXB = new NumericUpDown
            {
                Location = new Point(340, 153),
                Width = 60,
                Font = new Font("Segoe UI", 10),
                Minimum = 1900,
                Maximum = DateTime.Now.Year + 1,
                Value = 2026
            };
            pnlForm.Controls.Add(numNamXB);

            AddLabel(pnlForm, "Tổng SL (*):", 15, 194);
            numSoLuong = new NumericUpDown
            {
                Location = new Point(105, 191),
                Width = 85,
                Font = new Font("Segoe UI", 10),
                Minimum = 0,
                Maximum = 10000,
                Value = 10
            };
            // Khi đổi tổng số lượng lúc thêm mới, tự cập nhật số lượng còn
            numSoLuong.ValueChanged += (s, e) =>
            {
                if (string.IsNullOrEmpty(txtMaSach.Text))
                    numSoLuongCon.Value = numSoLuong.Value;
            };
            pnlForm.Controls.Add(numSoLuong);

            AddLabel(pnlForm, "SL Còn:", 210, 194);
            numSoLuongCon = new NumericUpDown
            {
                Location = new Point(275, 191),
                Width = 125,
                Font = new Font("Segoe UI", 10),
                Minimum = 0,
                Maximum = 10000,
                Value = 10,
                Enabled = false // Khóa cứng theo quy tắc nghiệp vụ, chỉ thay đổi qua Mượn/Trả
            };
            pnlForm.Controls.Add(numSoLuongCon);

            // --- CỘT 2: Chọn nhiều Tác giả (Bảng Sach_TacGia) & Mô tả ---
            AddLabel(pnlForm, "Tác giả (Chọn 1 hoặc nhiều):", 425, 42);
            clbTacGia = new CheckedListBox
            {
                Location = new Point(425, 65),
                Size = new Size(230, 95),
                Font = new Font("Segoe UI", 9.5f),
                BackColor = UI.AppTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle,
                CheckOnClick = true
            };
            pnlForm.Controls.Add(clbTacGia);

            AddLabel(pnlForm, "Mô tả chi tiết:", 425, 168);
            txtMoTa = new TextBox
            {
                Location = new Point(425, 191),
                Size = new Size(230, 42),
                Font = new Font("Segoe UI", 9.5f),
                Multiline = true,
                MaxLength = 4000,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UI.AppTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlForm.Controls.Add(txtMoTa);

            // --- CỘT 3: Ảnh bìa sách (HinhAnh) ---
            AddLabel(pnlForm, "Ảnh bìa:", 680, 42);
            picBiaSach = new PictureBox
            {
                Location = new Point(680, 65),
                Size = new Size(115, 130),
                BackColor = UI.AppTheme.Background,
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            pnlForm.Controls.Add(picBiaSach);

            Button btnChonAnh = new Button
            {
                Text = "Chọn...",
                Location = new Point(680, 200),
                Size = new Size(64, 32),
                Font = new Font("Segoe UI", 9),
                BackColor = UI.AppTheme.Background,
                ForeColor = TextColor,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnChonAnh.FlatAppearance.BorderColor = BorderColor;
            btnChonAnh.Click += BtnChonAnh_Click;
            pnlForm.Controls.Add(btnChonAnh);
            btnXoaBia = new Button
            {
                Text = "Xóa bìa", Location = new Point(750, 200), Size = new Size(64, 32), Enabled = false
            };
            UI.AppTheme.StyleButton(btnXoaBia);
            btnXoaBia.Font = new Font("Segoe UI", 9);
            btnXoaBia.Click += (s, e) => { currentImagePath = ""; SetCoverImage(null); };
            pnlForm.Controls.Add(btnXoaBia);

            // --- THANH NÚT HÀNH ĐỘNG (CRUD BUTTONS) ---
            FlowLayoutPanel flpButtons = new FlowLayoutPanel
            {
                Location = new Point(15, 240),
                Size = new Size(780, 40),
                WrapContents = false
            };

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 74 };
            var heading = new Label
            {
                Text = "Danh sách sách", Location = new Point(0, 0), AutoSize = true,
                Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = TextColor
            };
            var description = new Label
            {
                Text = "Tra cứu, cập nhật thông tin và theo dõi số lượng sách.",
                Location = new Point(1, 37), AutoSize = true,
                Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted
            };
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, Width = 535, WrapContents = false, Padding = new Padding(0, 6, 0, 0)
            };
            Button btnThem = CreateActionButton("+ Thêm sách", UI.AppTheme.Primary);
            Button btnSua = CreateActionButton("Chỉnh sửa", Color.White);
            Button btnXoa = CreateActionButton("Ẩn sách", Color.White);
            Button btnCopyIsbn = CreateActionButton("Sao chép ISBN", Color.White);
            UI.AppTheme.StyleButton(btnThem, true);
            UI.AppTheme.StyleButton(btnSua);
            UI.AppTheme.StyleButton(btnXoa);
            UI.AppTheme.StyleButton(btnCopyIsbn);
            var copyFeedback = new System.Windows.Forms.Timer(components!) { Interval = 1500 };
            copyFeedback.Tick += (s, e) => { copyFeedback.Stop(); btnCopyIsbn.Text = "Sao chép ISBN"; };
            btnCopyIsbn.Click += (s, e) =>
            {
                string isbn = dgvSach.CurrentRow?.Cells["ISBN"].Value?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(isbn)) return;
                try
                {
                    Clipboard.SetText(isbn);
                    btnCopyIsbn.Text = "Đã sao chép";
                    copyFeedback.Stop();
                    copyFeedback.Start();
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    MessageBox.Show("Chưa thể sao chép ISBN. Vui lòng thử lại.", "Sao chép ISBN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            btnXoa.ForeColor = UI.AppTheme.Danger;
            foreach (var action in new[] { btnThem, btnSua, btnXoa, btnCopyIsbn })
            {
                action.Size = new Size(125, 38);
                action.Margin = new Padding(0, 0, 8, 0);
                actions.Controls.Add(action);
            }
            var btnSave = CreateActionButton("Lưu thay đổi", UI.AppTheme.Primary);
            var btnCancel = CreateActionButton("Hủy", Color.White);
            btnCancel.Name = "CancelBookEdit";
            UI.AppTheme.StyleButton(btnSave, true);
            UI.AppTheme.StyleButton(btnCancel);
            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(txtMaSach.Text)) BtnThem_Click(s!, e);
                else BtnSua_Click(s!, e);
            };
            btnCancel.Click += (s, e) =>
            {
                if (!_draftGuard!.ConfirmDiscard()) return;
                pnlForm.Visible = false;
                ClearForm();
            };
            btnThem.Click += (s, e) =>
            {
                if (!_draftGuard!.ConfirmDiscard()) return;
                ClearForm();
                lblFormTitle.Text = "Thêm sách mới";
                pnlForm.Visible = true;
                txtTenSach.Focus();
            };
            btnSua.Click += (s, e) =>
            {
                lblFormTitle.Text = "Chỉnh sửa thông tin sách";
                pnlForm.Visible = true;
                txtTenSach.Focus();
            };
            btnXoa.Click += BtnXoa_Click;
            flpButtons.Controls.Add(btnSave);
            flpButtons.Controls.Add(btnCancel);
            pnlForm.Controls.Add(flpButtons);
            toolbar.Controls.Add(actions);
            toolbar.Controls.Add(heading);
            toolbar.Controls.Add(description);

            // ==========================================
            // 2. THANH TÌM KIẾM & BỘ LỌC (MIDDLE PANEL)
            // ==========================================
            Panel pnlFilter = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = PageBackground,
                Padding = new Padding(0, 10, 0, 5)
            };

            txtTimKiem = new TextBox
            { Name = "SearchInput",
                AccessibleName = "Tìm sách",
                Location = new Point(0, 12), Width = 350, Font = new Font("Segoe UI", 10),
                PlaceholderText = "Tìm theo tên sách, ISBN, tác giả...", BorderStyle = BorderStyle.FixedSingle
            };
            txtTimKiem.TextChanged += (s, e) => FilterGrid();
            cboLocTheLoai = new ComboBox
            {
                Location = new Point(366, 12), Width = 245, Font = new Font("Segoe UI", 10),
                DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Lọc thể loại"
            };
            cboLocTheLoai.SelectedIndexChanged += (s, e) => FilterGrid();
            chkHienThiDaXoa = new CheckBox
            {
                Text = "Hiện sách đã ẩn", Location = new Point(634, 14), AutoSize = true,
                Font = new Font("Segoe UI", 10), ForeColor = UI.AppTheme.Muted
            };
            chkHienThiDaXoa.CheckedChanged += (s, e) => FilterGrid();
            var btnXoaBoLoc = new Button
            {
                Text = "Xóa bộ lọc", Location = new Point(810, 8), Size = new Size(130, 34)
            };
            UI.AppTheme.StyleButton(btnXoaBoLoc);
            btnXoaBoLoc.Click += (s, e) =>
            {
                txtTimKiem.Clear();
                cboLocTheLoai.SelectedIndex = 0;
                chkHienThiDaXoa.Checked = false;
                chkChiConSach.Checked = false;
                txtTimKiem.Focus();
            };
            pnlFilter.Controls.AddRange(new Control[] { txtTimKiem, cboLocTheLoai, chkHienThiDaXoa, btnXoaBoLoc });
            chkChiConSach = new CheckBox
            {
                Text = "Chỉ hiện sách còn để mượn", Location = new Point(0, 49), AutoSize = true,
                Font = new Font("Segoe UI", 10), ForeColor = TextColor
            };
            chkChiConSach.CheckedChanged += (s, e) => FilterGrid();
            pnlFilter.Controls.Add(chkChiConSach);

            // ==========================================
            // 3. BẢNG DANH SÁCH ẤN PHẨM (DATAGRIDVIEW)
            // ==========================================
            Panel pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SurfaceColor,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10)
            };

            dgvSach = new DataGridView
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
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 32 },
                GridColor = UI.AppTheme.Border
            };

            dgvSach.ColumnHeadersDefaultCellStyle.BackColor = UI.AppTheme.Background;
            dgvSach.ColumnHeadersDefaultCellStyle.ForeColor = UI.AppTheme.Text;
            dgvSach.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            dgvSach.DefaultCellStyle.BackColor = SurfaceColor;
            dgvSach.DefaultCellStyle.ForeColor = TextColor;
            dgvSach.DefaultCellStyle.SelectionBackColor = Color.FromArgb(226, 240, 238);
            dgvSach.DefaultCellStyle.SelectionForeColor = TextColor;

            dgvSach.Columns.Add("MaSach", "Mã sách");
            dgvSach.Columns["MaSach"].FillWeight = 45;
            dgvSach.Columns.Add("ISBN", "Mã ISBN");
            dgvSach.Columns["ISBN"].FillWeight = 75;
            dgvSach.Columns.Add("TenSach", "Tên sách");
            dgvSach.Columns["TenSach"].FillWeight = 150;
            dgvSach.Columns.Add("TheLoai", "Thể loại");
            dgvSach.Columns.Add("TacGia", "Tác giả");
            dgvSach.Columns.Add("NamXB", "Năm XB");
            dgvSach.Columns["NamXB"].FillWeight = 50;
            dgvSach.Columns.Add("NhaXB", "Nhà Xuất Bản");
            dgvSach.Columns.Add("SoLuong", "Tổng SL");
            dgvSach.Columns["SoLuong"].FillWeight = 50;
            dgvSach.Columns.Add("SoLuongCon", "SL Còn");
            dgvSach.Columns["SoLuongCon"].FillWeight = 50;
            dgvSach.Columns.Add("TrangThai", "Trạng thái");
            dgvSach.Columns["TrangThai"].FillWeight = 70;
            // Keep the list focused; publication details remain available in the editor.
            foreach (string column in new[] { "ISBN", "NamXB", "NhaXB" })
                dgvSach.Columns[column].Visible = false;
            dgvSach.Columns["TenSach"].FillWeight = 220;
            dgvSach.Columns["TenSach"].HeaderText = "Tên sách";
            dgvSach.Columns["SoLuong"].HeaderText = "Tổng số";
            dgvSach.Columns["SoLuongCon"].HeaderText = "Còn lại";
            dgvSach.Columns["SoLuongCon"]!.HeaderCell.ToolTipText = "Số lượng còn lại. Màu đỏ: đã hết sách để mượn.";
            dgvSach.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 || dgvSach.Columns[e.ColumnIndex].Name != "SoLuongCon") return;
                bool empty = int.TryParse(e.Value?.ToString(), out int remaining) && remaining == 0;
                e.CellStyle.ForeColor = empty ? UI.AppTheme.Danger : TextColor;
                e.CellStyle.SelectionForeColor = e.CellStyle.ForeColor;
            };
            dgvSach.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && btnSua.Enabled)
                    btnSua.PerformClick();
            };

            UI.GridSelection.Bind(dgvSach, row =>
            {
                LoadSelectedSach(row);
                lblFormTitle.Text = "Chỉnh sửa thông tin sách";
                btnSave.Text = "Lưu thay đổi";
            }, () =>
            {
                txtMaSach.Clear();
                lblFormTitle.Text = "Thêm sách mới";
                btnSave.Text = "Thêm sách";
            }, btnSua, btnXoa, btnCopyIsbn);

            lblKetQuaSach = new Label
            {
                Name = "lblKetQuaSach", Dock = DockStyle.Bottom, Height = 32,
                Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted,
                TextAlign = ContentAlignment.MiddleLeft
            };
            dgvSach.RowsAdded += (s, e) => UpdateBookCount();
            dgvSach.RowsRemoved += (s, e) => UpdateBookCount();
            dgvSach.Paint += (s, e) =>
            {
                if (dgvSach.Rows.Cast<DataGridViewRow>().Any(row => row.Visible)) return;
                var bounds = new Rectangle(12, dgvSach.ColumnHeadersHeight + 12,
                    Math.Max(1, dgvSach.ClientSize.Width - 24),
                    Math.Max(1, dgvSach.ClientSize.Height - dgvSach.ColumnHeadersHeight - 24));
                TextRenderer.DrawText(e.Graphics,
                    "Không tìm thấy sách phù hợp.\nThử từ khóa khác hoặc bấm “Xóa bộ lọc”.",
                    dgvSach.Font, bounds, UI.AppTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            pnlGrid.Controls.Add(dgvSach);
            pnlGrid.Controls.Add(lblKetQuaSach);

            // Add theo thứ tự ngược cho Dock
            this.Controls.Add(pnlGrid);
            this.Controls.Add(pnlFilter);
            this.Controls.Add(pnlForm);
            this.Controls.Add(toolbar);
            _draftGuard = new UI.DraftGuard(pnlForm, () => currentImagePath);
            UI.ControlHints.Attach(this,
                (txtMaSach, "Mã sách được tạo tự động khi thêm mới."),
                (numSoLuongCon, "Số lượng còn lại được cập nhật qua mượn và trả sách."),
                (btnSua, "Chọn một sách trong danh sách để chỉnh sửa, hoặc nhấn đúp vào dòng sách."),
                (btnCopyIsbn, "Chọn một sách trong danh sách để sao chép ISBN."),
                (btnChonAnh, "Chọn ảnh JPG, PNG hoặc BMP, tối đa 2 MB."),
                (btnXoaBia, "Bỏ ảnh bìa trong biểu mẫu. Thay đổi được áp dụng sau khi lưu."));
        }

        // ==========================================
        // CÁC HÀM HỖ TRỢ TẠO UI & VALIDATION NGHIỆP VỤ
        // ==========================================
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && Controls.Find("CancelBookEdit", true).FirstOrDefault() is Button cancel && cancel.Visible)
            {
                cancel.PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void AddLabel(Control parent, string text, int x, int y)
        {
            Label lbl = new Label
            {
                Text = text,
                Location = new Point(x, y),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = TextColor,
                AutoSize = true
            };
            parent.Controls.Add(lbl);
        }

        private TextBox AddTextBox(Control parent, int x, int y, int width)
        {
            TextBox txt = new TextBox
            {
                Location = new Point(x, y),
                Width = width,
                Font = new Font("Segoe UI", 10),
                BackColor = UI.AppTheme.Surface,
                BorderStyle = BorderStyle.FixedSingle
            };
            parent.Controls.Add(txt);
            return txt;
        }

        private Button CreateActionButton(string text, Color bgColor)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(180, 35),
                Margin = new Padding(0, 0, 12, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                BackColor = bgColor,
                ForeColor = Color.FromArgb(255, 248, 231),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void LoadMockData()
        {
            // Dữ liệu mẫu Thể loại
            string[] theLoais = { "Công nghệ thông tin", "Văn học kinh điển", "Kinh tế - Quản trị", "Kỹ năng sống" };
            cboTheLoai.Items.AddRange(theLoais);
            cboTheLoai.SelectedIndex = 0;

            cboLocTheLoai.Items.Add("Tất cả thể loại");
            cboLocTheLoai.Items.AddRange(theLoais);
            cboLocTheLoai.SelectedIndex = 0;

            // Dữ liệu mẫu Tác giả
            clbTacGia.Items.AddRange(new object[] {
                "Robert C. Martin",
                "Nguyễn Nhật Ánh",
                "Dale Carnegie",
                "Đỗ Như Tài",
                "Paulo Coelho"
            });

            // Dữ liệu mẫu Bảng Sách
            dgvSach.Rows.Add("1", "978-0132350884", "Clean Code - Mã Sạch", "Công nghệ thông tin", "Robert C. Martin", "2022", "NXB Trẻ", "20", "15", "Hoạt động");
            dgvSach.Rows.Add("2", "978-6041145678", "Giáo trình Lập trình C# .NET", "Công nghệ thông tin", "Đỗ Như Tài", "2026", "NXB Đại học", "50", "42", "Hoạt động");
            dgvSach.Rows.Add("3", "978-6042098765", "Nhà Giả Kim", "Văn học kinh điển", "Paulo Coelho", "2020", "NXB Hội Nhà Văn", "15", "0", "Hoạt động");
            dgvSach.Rows.Add("4", "978-6041001122", "Đắc Nhân Tâm (Bản cũ)", "Kỹ năng sống", "Dale Carnegie", "2015", "NXB Tổng Hợp", "5", "5", "Đã ẩn");
        }

        private bool ValidateInput(out string selectedAuthors, string currentId = "")
        {
            selectedAuthors = "";
            List<string> authors = new List<string>();
            foreach (var item in clbTacGia.CheckedItems)
                authors.Add(item.ToString());

            selectedAuthors = string.Join(", ", authors);

            if (string.IsNullOrWhiteSpace(txtTenSach.Text))
            {
                MessageBox.Show("Tên ấn phẩm không được để trống!", "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTenSach.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtISBN.Text))
            {
                MessageBox.Show("Vui lòng nhập mã ISBN (Dùng để tra cứu chuẩn quốc tế)!", "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtISBN.Focus();
                return false;
            }

            // ISBN: 10 hoặc 13 ký tự (cho phép dấu gạch ngang/khoảng trắng), 10 ký tự có thể kết thúc bằng X
            string isbnSach = txtISBN.Text.Trim().Replace("-", "").Replace(" ", "");
            if (!Regex.IsMatch(isbnSach, @"^(\d{13}|\d{9}[\dXx])$"))
            {
                MessageBox.Show("ISBN không hợp lệ! ISBN phải gồm 10 hoặc 13 chữ số (có thể có dấu gạch ngang).", "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtISBN.Focus();
                return false;
            }

            // ISBN không được trùng (kể cả với sách đã ẩn)
            foreach (DataGridViewRow r in dgvSach.Rows)
            {
                string rowId = r.Cells["MaSach"].Value?.ToString() ?? "";
                string rowIsbn = (r.Cells["ISBN"].Value?.ToString() ?? "").Replace("-", "").Replace(" ", "");
                if (rowId != currentId && string.Equals(rowIsbn, isbnSach, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("ISBN này đã tồn tại cho một ấn phẩm khác!", "Trùng dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtISBN.Focus();
                    return false;
                }
            }

            if (cboTheLoai.SelectedItem == null)
            {
                MessageBox.Show("Vui lòng chọn thể loại!", "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (authors.Count == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 Tác giả cho ấn phẩm này!", "Kiểm tra dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void BtnThem_Click(object sender, EventArgs e)
        {
            if (!ValidateInput(out string tacGiaStr)) return;

            int newId = dgvSach.Rows.Count + 1;
            int newIdx = dgvSach.Rows.Add(
                newId.ToString(),
                txtISBN.Text.Trim(),
                txtTenSach.Text.Trim(),
                cboTheLoai.SelectedItem?.ToString(),
                tacGiaStr,
                numNamXB.Value.ToString(),
                txtNhaXB.Text.Trim(),
                numSoLuong.Value.ToString(),
                numSoLuong.Value.ToString(),
                "Hoạt động"
            );
            dgvSach.Rows[newIdx].Tag = new SachExtra { MoTa = txtMoTa.Text.Trim(), AnhPath = currentImagePath };

            MessageBox.Show("Thêm sách thành công.", "Thư viện", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ClearForm();
            FilterGrid();
        }

        private void BtnSua_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtMaSach.Text) || dgvSach.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn sách cần chỉnh sửa.", "Nhắc nhở", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!ValidateInput(out string tacGiaStr, txtMaSach.Text)) return;

            DataGridViewRow row = dgvSach.CurrentRow;
            int slDangMuon = int.Parse(row.Cells["SoLuong"].Value.ToString()) - int.Parse(row.Cells["SoLuongCon"].Value.ToString());

            if (numSoLuong.Value < slDangMuon)
            {
                MessageBox.Show($"Hiện đang có {slDangMuon} cuốn được độc giả mượn. Tổng số lượng không thể nhỏ hơn {slDangMuon}!",
                                "Vi phạm quy tắc tồn kho", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            row.Cells["ISBN"].Value = txtISBN.Text.Trim();
            row.Cells["TenSach"].Value = txtTenSach.Text.Trim();
            row.Cells["TheLoai"].Value = cboTheLoai.SelectedItem?.ToString();
            row.Cells["TacGia"].Value = tacGiaStr;
            row.Cells["NamXB"].Value = numNamXB.Value.ToString();
            row.Cells["NhaXB"].Value = txtNhaXB.Text.Trim();
            row.Cells["SoLuong"].Value = numSoLuong.Value.ToString();
            row.Cells["SoLuongCon"].Value = (numSoLuong.Value - slDangMuon).ToString();
            row.Tag = new SachExtra { MoTa = txtMoTa.Text.Trim(), AnhPath = currentImagePath };
            numSoLuongCon.Value = numSoLuong.Value - slDangMuon;

            _draftGuard?.AcceptChanges();
            MessageBox.Show("Cập nhật thông tin ấn phẩm thành công!", "Thư viện", MessageBoxButtons.OK, MessageBoxIcon.Information);
            FilterGrid();
            if (row.Visible) dgvSach.CurrentCell = row.Cells["MaSach"];
            else { txtTenSach.Parent!.Visible = false; ClearForm(); }
        }

        private void BtnXoa_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtMaSach.Text) || dgvSach.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn sách cần ẩn.", "Nhắc nhở", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int slMuon = int.Parse(dgvSach.CurrentRow.Cells["SoLuong"].Value?.ToString() ?? "0")
                       - int.Parse(dgvSach.CurrentRow.Cells["SoLuongCon"].Value?.ToString() ?? "0");
            string canhBao = slMuon > 0 ? $"\n\nLƯU Ý: đang có {slMuon} cuốn được độc giả mượn chưa trả." : "";

            DialogResult confirm = MessageBox.Show(
                $"Bạn có chắc muốn chuyển sách [{txtTenSach.Text}] sang trạng thái ẩn?\nDữ liệu phiếu mượn cũ vẫn sẽ được bảo toàn.{canhBao}",
                "Xác nhận ẩn sách", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                dgvSach.CurrentRow.Cells["TrangThai"].Value = "Đã ẩn";
                FilterGrid();
                ClearForm();
            }
        }

        private void LoadSelectedSach(DataGridViewRow row)
        {
            txtMaSach.Text = row.Cells["MaSach"].Value?.ToString();
            txtISBN.Text = row.Cells["ISBN"].Value?.ToString();
            txtTenSach.Text = row.Cells["TenSach"].Value?.ToString();
            cboTheLoai.SelectedItem = row.Cells["TheLoai"].Value?.ToString();
            // Giá trị từ dữ liệu có thể nằm ngoài khoảng cho phép của NumericUpDown -> kẹp lại để không ném lỗi
            SetNumeric(numNamXB, decimal.TryParse(row.Cells["NamXB"].Value?.ToString(), out decimal nam) ? nam : 2026);
            txtNhaXB.Text = row.Cells["NhaXB"].Value?.ToString();
            SetNumeric(numSoLuong, decimal.TryParse(row.Cells["SoLuong"].Value?.ToString(), out decimal sl) ? sl : 0);
            SetNumeric(numSoLuongCon, decimal.TryParse(row.Cells["SoLuongCon"].Value?.ToString(), out decimal slCon) ? slCon : 0);

            // Nạp lại mô tả + ảnh bìa của ĐÚNG sách đang chọn (trước đây giữ lại dữ liệu của sách trước)
            var extra = row.Tag as SachExtra;
            txtMoTa.Text = extra?.MoTa ?? "";
            currentImagePath = extra?.AnhPath ?? "";
            SetCoverImage(currentImagePath);

            // Tích chọn lại các tác giả: so khớp CHÍNH XÁC từng tên (không dùng Contains trên chuỗi dài)
            string tacGiaCell = row.Cells["TacGia"].Value?.ToString() ?? "";
            var dsTacGia = tacGiaCell.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < clbTacGia.Items.Count; i++)
            {
                string itemText = clbTacGia.Items[i]?.ToString() ?? "";
                clbTacGia.SetItemChecked(i, dsTacGia.Contains(itemText));
            }
            _draftGuard?.AcceptChanges();
        }

        private void FilterGrid()
        {
            string keyword = txtTimKiem.Text.Trim().ToLower();
            string selectedCategory = cboLocTheLoai.SelectedIndex > 0 ? cboLocTheLoai.SelectedItem.ToString() : "";
            bool showDeleted = chkHienThiDaXoa.Checked;

            // Không thể ẩn dòng đang là dòng hiện hành (ném InvalidOperationException) -> bỏ chọn trước
            dgvSach.CurrentCell = null;

            foreach (DataGridViewRow row in dgvSach.Rows)
            {
                string tenSach = row.Cells["TenSach"].Value?.ToString().ToLower() ?? "";
                string isbn = row.Cells["ISBN"].Value?.ToString().ToLower() ?? "";
                string tacGia = row.Cells["TacGia"].Value?.ToString().ToLower() ?? "";
                string theLoai = row.Cells["TheLoai"].Value?.ToString() ?? "";
                string trangThai = row.Cells["TrangThai"].Value?.ToString() ?? "";

                bool matchKeyword = string.IsNullOrEmpty(keyword) || tenSach.Contains(keyword) || isbn.Contains(keyword) || tacGia.Contains(keyword);
                bool matchCategory = string.IsNullOrEmpty(selectedCategory) || theLoai == selectedCategory;
                bool matchDeleted = showDeleted || trangThai != "Đã ẩn";
                bool matchAvailable = !chkChiConSach.Checked || (trangThai == "Hoạt động"
                    && int.TryParse(row.Cells["SoLuongCon"].Value?.ToString(), out int remaining) && remaining > 0);

                row.Visible = matchKeyword && matchCategory && matchDeleted && matchAvailable;
            }
            UpdateBookCount();
        }

        private void UpdateBookCount()
        {
            int visible = dgvSach.Rows.Cast<DataGridViewRow>().Count(row => row.Visible);
            lblKetQuaSach.Text = $"Hiển thị {visible} / {dgvSach.Rows.Count} đầu sách";
            dgvSach.Invalidate();
        }

        private void BtnChonAnh_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    if (new FileInfo(ofd.FileName).Length > AnhToiDaBytes)
                    {
                        MessageBox.Show("Ảnh bìa tối đa 2 MB. Vui lòng chọn ảnh nhỏ hơn!", "Ảnh quá lớn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    // TODO(API): upload ảnh lên server, nhận về URL tương đối để lưu vào Sach.HinhAnh.
                    // Đường dẫn trên máy Admin (C:\...) không dùng được cho Web.
                    currentImagePath = ofd.FileName;
                    SetCoverImage(currentImagePath);
                }
            }
        }

        // Nạp ảnh qua stream rồi sao chép: không khóa file gốc và giải phóng ảnh cũ
        private void SetCoverImage(string? path)
        {
            btnXoaBia.Enabled = !string.IsNullOrEmpty(path);
            var old = picBiaSach.Image;
            picBiaSach.Image = null;
            old?.Dispose();

            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var img = Image.FromStream(fs);
                picBiaSach.Image = new Bitmap(img);
            }
            catch (Exception)
            {
                MessageBox.Show("Không đọc được file ảnh bìa. Vui lòng chọn file ảnh hợp lệ (jpg, png, bmp).", "Lỗi ảnh", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void SetNumeric(NumericUpDown num, decimal value)
        {
            num.Value = Math.Min(num.Maximum, Math.Max(num.Minimum, value));
        }

        private void ClearForm()
        {
            UI.GridSelection.Clear(dgvSach);
            txtMaSach.Clear();
            txtISBN.Clear();
            txtTenSach.Clear();
            txtNhaXB.Clear();
            txtMoTa.Clear();
            numNamXB.Value = 2026;
            numSoLuong.Value = 10;
            numSoLuongCon.Value = 10;
            currentImagePath = "";
            SetCoverImage(null);
            for (int i = 0; i < clbTacGia.Items.Count; i++)
                clbTacGia.SetItemChecked(i, false);
            txtTenSach.Focus();
            _draftGuard?.AcceptChanges();
        }
    }
}
