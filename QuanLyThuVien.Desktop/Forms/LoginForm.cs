using System;
using System.Drawing;
using System.Windows.Forms;

namespace QuanLyThuVien.Desktop.Forms
{
    public partial class LoginForm : Form
    {
        private TextBox txtTaiKhoan = null!;
        private TextBox txtMatKhau = null!;
        private Button btnLogin = null!;
        private Label lblCapsLock = null!;

        public LoginForm()
        {
            InitializeComponent();
            SetupLibraryLoginUI();
        }

        private void SetupLibraryLoginUI()
        {
            Text = "Đăng nhập — Quản lý thư viện";
            ClientSize = new Size(480, 500);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = UI.AppTheme.Surface;
            var brand = new Panel { Dock = DockStyle.Top, Height = 112, BackColor = Color.FromArgb(23, 43, 58) };
            brand.Controls.Add(new Label
            {
                Text = "THƯ VIỆN", Location = new Point(40, 22), AutoSize = true,
                Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.White
            });
            brand.Controls.Add(new Label
            {
                Text = "HỆ THỐNG QUẢN LÝ", Location = new Point(43, 70), AutoSize = true,
                Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(194, 159, 107)
            });
            Controls.Add(brand);
            Controls.Add(new Label
            {
                Text = "Đăng nhập hệ thống", Location = new Point(40, 142), AutoSize = true,
                Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = UI.AppTheme.Text
            });
            Controls.Add(new Label
            {
                Text = "Dành cho quản trị viên và thủ thư.", Location = new Point(43, 185), AutoSize = true,
                Font = new Font("Segoe UI", 10), ForeColor = UI.AppTheme.Muted
            });
            Controls.Add(new Label
            {
                Text = "Tài khoản", Location = new Point(40, 224), AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = UI.AppTheme.Text
            });
            txtTaiKhoan = new TextBox
            {
                Location = new Point(40, 248), Width = 400, Font = new Font("Segoe UI", 12),
                BorderStyle = BorderStyle.FixedSingle, MaxLength = 100, TabIndex = 0,
                PlaceholderText = "Nhập tài khoản", AccessibleName = "Tài khoản"
            };
            Controls.Add(txtTaiKhoan);
            Controls.Add(new Label
            {
                Text = "Mật khẩu", Location = new Point(40, 294), AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = UI.AppTheme.Text
            });
            txtMatKhau = new TextBox
            {
                Location = new Point(40, 318), Width = 400, Font = new Font("Segoe UI", 12),
                BorderStyle = BorderStyle.FixedSingle, MaxLength = 255, TabIndex = 1,
                UseSystemPasswordChar = true, PlaceholderText = "Nhập mật khẩu", AccessibleName = "Mật khẩu"
            };
            Controls.Add(txtMatKhau);
            var chkHienMatKhau = new CheckBox
            {
                Name = "chkHienMatKhau", Text = "Hiện mật khẩu", Location = new Point(40, 354),
                AutoSize = true, Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Muted,
                TabIndex = 2
            };
            chkHienMatKhau.CheckedChanged += (s, e) => txtMatKhau.UseSystemPasswordChar = !chkHienMatKhau.Checked;
            Controls.Add(chkHienMatKhau);
            lblCapsLock = new Label
            {
                Name = "CapsLockWarning", Text = "Caps Lock đang bật", Location = new Point(230, 354),
                Size = new Size(210, 24), Font = new Font("Segoe UI", 9.5f), ForeColor = UI.AppTheme.Danger,
                TextAlign = ContentAlignment.MiddleRight, Visible = false
            };
            Controls.Add(lblCapsLock);
            KeyPreview = true;
            KeyDown += (s, e) => UpdateCapsLockWarning();
            KeyUp += (s, e) => UpdateCapsLockWarning();
            Activated += (s, e) => UpdateCapsLockWarning();
            UpdateCapsLockWarning();
            btnLogin = new Button
            {
                Text = "Đăng nhập", Location = new Point(40, 392), Size = new Size(400, 44), TabIndex = 3
            };
            UI.AppTheme.StyleButton(btnLogin, true);
            btnLogin.Click += BtnLogin_Click;
            Controls.Add(btnLogin);
            Controls.Add(new Label
            {
                Text = "Quản lý sách · Độc giả · Mượn trả", Location = new Point(40, 460), Size = new Size(400, 24),
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9), ForeColor = UI.AppTheme.Muted
            });
            AcceptButton = btnLogin;
            ActiveControl = txtTaiKhoan;
        }

        private void UpdateCapsLockWarning() => lblCapsLock.Visible = Control.IsKeyLocked(Keys.CapsLock);

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            string taiKhoan = txtTaiKhoan.Text.Trim();
            string matKhau = txtMatKhau.Text; // Không Trim mật khẩu: khoảng trắng đầu/cuối là ký tự hợp lệ

            if (string.IsNullOrEmpty(taiKhoan) || string.IsNullOrEmpty(matKhau))
            {
                MessageBox.Show("Vui lòng nhập tài khoản và mật khẩu.",
                                "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTaiKhoan.Focus();
                return;
            }

            // TODO(API): thay bằng gọi API đăng nhập; vai trò lấy từ claim của JWT.
            // Hiện chỉ là bản giả lập để dựng giao diện: mọi tài khoản đều vào được.
            string roleGiaLap = taiKhoan.Equals("admin", StringComparison.OrdinalIgnoreCase) ? Models.Roles.Admin : Models.Roles.ThuThu;

            MainForm mainForm = new MainForm(roleGiaLap, taiKhoan);
            mainForm.FormClosed += (s, args) => this.Close();
            mainForm.Show();

            this.Hide();
        }
    }
}
