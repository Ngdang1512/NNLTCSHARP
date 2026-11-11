using QuanLyThuVien.Desktop.Services;
using QuanLyThuVien.Desktop.Theme;

namespace QuanLyThuVien.Desktop.UserControls;

public sealed class NhatKySaoLuuControl : UserControl
{
    private readonly SystemAdministrationApiClient _api = new();
    private readonly System.Windows.Forms.Timer _filterTimer = new() { Interval = 350 };
    private readonly TextBox _search;
    private readonly ComboBox _resultFilter;
    private readonly DataGridView _grid;
    private readonly AppButton _refresh;
    private readonly AppButton _backup;
    private readonly Label _summary;

    public NhatKySaoLuuControl()
    {
        _backup = Ui.Button("Tạo bản sao lưu JSON", ButtonKind.Primary);
        _backup.Click += async (_, _) => await BackupAsync();
        var backupCard = new CardPanel("Sao lưu dữ liệu");
        backupCard.AddRow(Ui.Hint(
            "Xuất dữ liệu nghiệp vụ hiện tại ra tệp JSON. Vì lý do an toàn, bản sao không chứa mật khẩu hoặc token đăng nhập."));
        backupCard.AddRow(Ui.ButtonBar(_backup));

        _search = Ui.TextBox("Tài khoản, vai trò, thao tác hoặc đường dẫn", 340);
        _search.TextChanged += (_, _) => ScheduleLoad();
        _resultFilter = Ui.ComboBox(new object[] { "Tất cả kết quả", "Thành công", "Thất bại" }, width: 180);
        _resultFilter.SelectedIndexChanged += (_, _) => ScheduleLoad();
        _refresh = Ui.Button("Làm mới");
        _refresh.Click += async (_, _) => await LoadAuditAsync();

        var toolbar = new ToolbarRow();
        toolbar.AddField("Tìm nhật ký", _search);
        toolbar.AddField("Kết quả", _resultFilter);
        toolbar.Controls.Add(_refresh);

        _summary = Ui.Hint("Đang tải nhật ký...");
        _grid = Ui.Grid();
        _grid.Columns.Add("Time", "Thời gian");
        _grid.Columns.Add("User", "Tài khoản");
        _grid.Columns.Add("Role", "Vai trò");
        _grid.Columns.Add("Action", "Thao tác");
        _grid.Columns.Add("Path", "Đường dẫn API");
        _grid.Columns.Add("Result", "Kết quả");
        _grid.Columns.Add("Ip", "Địa chỉ IP");
        _grid.Columns[0].Width = 150;
        _grid.Columns[1].Width = 130;
        _grid.Columns[2].Width = 90;
        _grid.Columns[3].Width = 75;
        _grid.Columns[4].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _grid.Columns[5].Width = 115;
        _grid.Columns[6].Width = 110;

        var logCard = new CardPanel("Nhật ký thao tác", autoHeight: false);
        logCard.AddRow(toolbar);
        logCard.AddRow(_summary);
        logCard.AddRow(_grid, fill: true);
        Ui.SetupPage(this, Ui.ScrollStack(320, backupCard, logCard));

        Load += async (_, _) => await LoadAuditAsync();
        _filterTimer.Tick += async (_, _) =>
        {
            _filterTimer.Stop();
            await LoadAuditAsync();
        };
    }

    private void ScheduleLoad()
    {
        _filterTimer.Stop();
        _filterTimer.Start();
    }

    private async Task LoadAuditAsync()
    {
        if (IsDisposed || !IsHandleCreated) return;
        bool? succeeded = _resultFilter.SelectedIndex switch
        {
            1 => true,
            2 => false,
            _ => null
        };
        try
        {
            SetBusy(true);
            var entries = await _api.SearchAuditAsync(_search.Text, succeeded, CancellationToken.None);
            _grid.Rows.Clear();
            foreach (var entry in entries)
            {
                _grid.Rows.Add(
                    entry.ThoiGianUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"),
                    entry.TenDangNhap,
                    entry.VaiTro,
                    entry.HanhDong,
                    entry.DuongDan,
                    entry.ThanhCong ? $"Thành công ({entry.MaTrangThai})" : $"Thất bại ({entry.MaTrangThai})",
                    entry.DiaChiIp ?? "—");
            }
            _summary.Text = entries.Count == 0
                ? "Chưa có thao tác phù hợp với bộ lọc."
                : $"Hiển thị {entries.Count:N0} thao tác gần nhất.";
        }
        catch (Exception exception)
        {
            if (!IsDisposed)
                MessageBox.Show(exception.Message, "Nhật ký hệ thống", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task BackupAsync()
    {
        using var dialog = new SaveFileDialog
        {
            Filter = "JSON backup (*.json)|*.json",
            FileName = $"QuanLyThuVien_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.json",
            AddExtension = true,
            DefaultExt = "json"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            SetBusy(true);
            var bytes = await _api.CreateBackupAsync(CancellationToken.None);
            await File.WriteAllBytesAsync(dialog.FileName, bytes);
            MessageBox.Show("Đã tạo bản sao lưu dữ liệu.", "Sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadAuditAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Không thể sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        _backup.Enabled = _refresh.Enabled = !busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }
}
