using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using QuanLyThuVien.Desktop.UserControls;
using QuanLyThuVien.Desktop.UI;

namespace QuanLyThuVien.Desktop.Forms
{
    public partial class MainForm : Form
    {
        private string _role;
        private string _username;

        private Panel pnlSidebar = null!;
        private Panel pnlHeader = null!;
        private Panel pnlContent = null!;
        private Label lblHeaderTitle = null!;
        private SidebarButton? currentActiveButton;
        private readonly Dictionary<Type, UserControl> _views = new();

        private readonly Color SidebarBackground = Color.FromArgb(23, 43, 58);

        public MainForm(string role, string username)
        {
            InitializeComponent();
            _role = role;
            _username = username;

            SetupMainLayout();
            LoadUserControl(CreateDashboard, "Tổng quan");
        }

        private void SetupMainLayout()
        {
            this.Text = $"Quản lý thư viện — {_username} ({Models.Roles.ToDisplay(_role)})";
            this.Size = new Size(1280, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            // Nội dung có thanh cuộn riêng khi không đủ chỗ cho biểu mẫu.
            this.MinimumSize = new Size(1000, 620);

            // Navigation scrolls independently so every item remains reachable on small displays.
            pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 248,
                BackColor = SidebarBackground
            };

            var brand = new Panel { Dock = DockStyle.Top, Height = 98, Padding = new Padding(24, 22, 16, 12) };
            Label lblBrand = new Label
            {
                Text = "THƯ VIỆN",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            };
            brand.Controls.Add(new Label
            {
                Text = "HỆ THỐNG QUẢN LÝ", Dock = DockStyle.Bottom, Height = 24,
                Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(194, 159, 107)
            });
            brand.Controls.Add(lblBrand);

            var btnLogout = new SidebarButton("Đăng xuất", NavigationIcon.Logout);
            btnLogout.Click += (s, e) =>
            {
                if (MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Application.Restart();
            };

            var btnBaoCao = new SidebarButton("Báo cáo", NavigationIcon.Reports) { Name = "navReports" };
            var btnNhanVien = new SidebarButton("Nhân viên", NavigationIcon.Staff) { Name = "navStaff" };
            var btnPhieuMuon = new SidebarButton("Mượn trả", NavigationIcon.Loans) { Name = "navLoans" };
            var btnDocGia = new SidebarButton("Độc giả", NavigationIcon.Readers) { Name = "navReaders" };
            var btnTacGiaTheLoai = new SidebarButton("Tác giả & thể loại", NavigationIcon.Catalog) { Name = "navCatalog" };
            var btnSach = new SidebarButton("Sách", NavigationIcon.Books) { Name = "navBooks" };
            var btnDashboard = new SidebarButton("Tổng quan", NavigationIcon.Overview) { Name = "navOverview" };

            // Phân quyền: Ẩn Quản lý Thủ thư nếu không phải Admin
            // (Chỉ là lớp giao diện — API vẫn phải kiểm tra quyền từng endpoint)
            bool laAdmin = _role == Models.Roles.Admin;
            if (!laAdmin)
            {
                btnNhanVien.Visible = false;
            }

            // Gắn sự kiện click
            btnDashboard.Click += (s, e) => { SetActiveButton(btnDashboard); LoadUserControl(CreateDashboard, "Tổng quan"); };
            btnSach.Click += (s, e) => { SetActiveButton(btnSach); LoadUserControl(() => new SachControl(), "Quản lý sách"); };
            btnTacGiaTheLoai.Click += (s, e) => { SetActiveButton(btnTacGiaTheLoai); LoadUserControl(() => new TacGiaTheLoaiControl(), "Tác giả & thể loại"); };
            btnDocGia.Click += (s, e) => { SetActiveButton(btnDocGia); LoadUserControl(() => new DocGiaControl(), "Quản lý độc giả"); };
            btnPhieuMuon.Click += (s, e) => { SetActiveButton(btnPhieuMuon); LoadUserControl(() => new MuonTraControl(_username), "Mượn trả sách"); };
            btnNhanVien.Click += (s, e) =>
            {
                if (!laAdmin) return; // phòng thủ thêm, dù nút đã bị ẩn
                SetActiveButton(btnNhanVien);
                LoadUserControl(() => new NhanVienControl(_username), "Nhân viên & phân quyền");
            };
            btnBaoCao.Click += (s, e) => { SetActiveButton(btnBaoCao); LoadUserControl(() => new BaoCaoControl(), "Báo cáo & thống kê"); };

            var navigation = new Panel { Name = "SidebarNavigation", Dock = DockStyle.Fill, AutoScroll = true };
            var menu = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, RowCount = 0, Padding = new Padding(0, 4, 0, 4)
            };
            menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            foreach (var button in new[] { btnDashboard, btnSach, btnTacGiaTheLoai, btnDocGia, btnPhieuMuon, btnNhanVien, btnBaoCao })
            {
                button.TabIndex = menu.RowCount;
                menu.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                menu.Controls.Add(button, 0, menu.RowCount++);
            }
            navigation.Controls.Add(menu);

            var account = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 134, ColumnCount = 1, RowCount = 3,
                Padding = new Padding(12, 12, 12, 12), BackColor = Color.FromArgb(19, 36, 49)
            };
            account.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            account.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            account.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            account.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            account.Controls.Add(new Label
            {
                Text = _username, Dock = DockStyle.Fill, AutoEllipsis = true,
                ForeColor = Color.White, Font = new Font("Segoe UI", 11, FontStyle.Bold), Padding = new Padding(10, 0, 0, 0)
            }, 0, 0);
            account.Controls.Add(new Label
            {
                Text = laAdmin ? "Quản trị viên" : "Thủ thư", Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(160, 182, 196), Font = new Font("Segoe UI", 9), Padding = new Padding(10, 0, 0, 0)
            }, 0, 1);
            btnLogout.Margin = Padding.Empty;
            account.Controls.Add(btnLogout, 0, 2);
            pnlSidebar.Controls.Add(navigation);
            pnlSidebar.Controls.Add(brand);
            pnlSidebar.Controls.Add(account);

            SetActiveButton(btnDashboard);

            // 2. HEADER (Thanh tiêu đề màu giấy ngả vàng)
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = Color.White,
                Padding = new Padding(25, 0, 25, 0)
            };

            // Đường kẻ viền mảnh dưới Header
            Panel pnlHeaderBorder = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = Color.FromArgb(228, 233, 238)
            };

            lblHeaderTitle = new Label
            {
                UseMnemonic = false,
                Text = "Tổng quan",
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = SidebarBackground,
                Dock = DockStyle.Fill,
                AutoSize = false,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };

            pnlHeader.Controls.Add(lblHeaderTitle);
            pnlHeader.Controls.Add(pnlHeaderBorder);

            // 3. CONTENT (Trang giấy làm việc chính)
            pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 248)
            };

            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlSidebar);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F))
            {
                var view = _views.Values.FirstOrDefault(v => v.Visible);
                var search = view?.Controls.Find("SearchInput", true).OfType<TextBox>().FirstOrDefault();
                if (search != null)
                {
                    for (Control? parent = search.Parent; parent != null; parent = parent.Parent)
                        if (parent is TabPage page && page.Parent is TabControl tabs) tabs.SelectedTab = page;
                    search.Focus();
                    search.SelectAll();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private DashboardControl CreateDashboard()
        {
            var dashboard = new DashboardControl();
            dashboard.BooksRequested += (s, e) => NavigateTo("navBooks");
            dashboard.LoansRequested += (s, e) => NavigateTo("navLoans");
            return dashboard;
        }

        private void NavigateTo(string name)
        {
            if (pnlSidebar.Controls.Find(name, true).FirstOrDefault() is Button button)
                button.PerformClick();
        }

        private void SetActiveButton(SidebarButton activeBtn)
        {
            if (currentActiveButton != null)
            {
                currentActiveButton.Active = false;
            }

            currentActiveButton = activeBtn;
            currentActiveButton.Active = true;
        }

        private void LoadUserControl<T>(Func<T> createView, string title) where T : UserControl
        {
            if (!_views.TryGetValue(typeof(T), out var view))
            {
                view = createView();
                view.Dock = DockStyle.Fill;
                view.Visible = false;
                _views.Add(typeof(T), view);
                pnlContent.Controls.Add(view);
            }

            // Giữ cả dữ liệu giả lập, bộ lọc và nội dung nhập dở trong phiên làm việc.
            foreach (var cached in _views.Values)
                if (cached != view) cached.Visible = false;
            lblHeaderTitle.Text = title;
            view.Visible = true;
            view.BringToFront();
            // Các màn hình vẫn là con của pnlContent và được Dispose khi đóng MainForm.
        }
    }
}
