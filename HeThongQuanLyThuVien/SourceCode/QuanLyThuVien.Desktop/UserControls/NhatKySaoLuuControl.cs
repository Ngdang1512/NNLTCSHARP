using QuanLyThuVien.Desktop.Services;
using QuanLyThuVien.Desktop.Theme;
using QuanLyThuVien.Application.DTOs;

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
    private readonly AppButton _download;
    private readonly AppButton _restore;
    private readonly DataGridView _backupGrid;
    private readonly Label _backupSummary;
    private readonly Label _summary;

    public NhatKySaoLuuControl()
    {
        _backup = Ui.Button("Tạo bản sao lưu JSON", ButtonKind.Primary);
        _backup.Click += async (_, _) => await BackupAsync();
        _download = Ui.Button("Tải bản đã chọn");
        _download.Click += async (_, _) => await DownloadSelectedAsync();
        _restore = Ui.Button("Khôi phục bản đã chọn", ButtonKind.Danger);
        _restore.Click += async (_, _) => await RestoreSelectedAsync();
        _backupSummary = Ui.Hint("Đang tải lịch sử sao lưu...");
        _backupGrid = Ui.Grid();
        _backupGrid.MinimumSize = new Size(0, 170);
        _backupGrid.Columns.Add("Time", "Thời gian");
        _backupGrid.Columns.Add("Type", "Loại");
        _backupGrid.Columns.Add("User", "Người tạo");
        _backupGrid.Columns.Add("Size", "Dung lượng");
        _backupGrid.Columns.Add("Status", "Kết quả");
        _backupGrid.Columns.Add("Restored", "Khôi phục gần nhất");
        _backupGrid.Columns[0].Width = 145;
        _backupGrid.Columns[1].Width = 115;
        _backupGrid.Columns[2].Width = 120;
        _backupGrid.Columns[3].Width = 90;
        _backupGrid.Columns[4].Width = 105;
        _backupGrid.Columns[5].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _backupGrid.SelectionChanged += (_, _) => UpdateBackupButtons();
        var backupCard = new CardPanel("Sao lưu dữ liệu");
        backupCard.AddRow(Ui.Hint(
            "Bản sao được giữ trên máy chủ và có thể tải về hoặc khôi phục. Mật khẩu và token đăng nhập không được đưa vào tệp."));
        backupCard.AddRow(Ui.ButtonBar(_backup, _download, _restore));
        backupCard.AddRow(_backupSummary);
        backupCard.AddRow(_backupGrid);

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

        Load += async (_, _) =>
        {
            await LoadBackupsAsync();
            await LoadAuditAsync();
        };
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
            await LoadBackupsAsync();
            await LoadAuditAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Không thể sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private BackupHistoryDto? CurrentBackup => _backupGrid.CurrentRow?.Tag as BackupHistoryDto;

    private async Task LoadBackupsAsync()
    {
        try
        {
            SetBusy(true);
            var history = await _api.GetBackupHistoryAsync(CancellationToken.None);
            _backupGrid.Rows.Clear();
            foreach (var item in history)
            {
                var rowIndex = _backupGrid.Rows.Add(
                    item.TaoLucUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                    item.Loai,
                    item.NguoiTao,
                    item.KichThuocByte <= 0 ? "—" : $"{item.KichThuocByte / 1024d:N1} KB",
                    item.TrangThai,
                    item.KhoiPhucLucUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm") ?? "—");
                _backupGrid.Rows[rowIndex].Tag = item;
            }
            _backupSummary.Text = history.Count == 0
                ? "Chưa có lịch sử sao lưu."
                : $"Có {history.Count:N0} kết quả sao lưu/khôi phục gần nhất.";
        }
        catch (Exception exception)
        {
            _backupSummary.Text = exception.Message;
        }
        finally
        {
            SetBusy(false);
            UpdateBackupButtons();
        }
    }

    private async Task DownloadSelectedAsync()
    {
        var selected = CurrentBackup;
        if (selected is null || selected.TrangThai != "Thành công") return;
        using var dialog = new SaveFileDialog
        {
            Filter = "JSON backup (*.json)|*.json",
            FileName = selected.TenTep,
            AddExtension = true,
            DefaultExt = "json"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            SetBusy(true);
            await File.WriteAllBytesAsync(dialog.FileName,
                await _api.DownloadBackupAsync(selected.Id, CancellationToken.None));
            MessageBox.Show("Đã tải bản sao lưu về máy.", "Sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Không thể tải bản sao", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task RestoreSelectedAsync()
    {
        var selected = CurrentBackup;
        if (selected is null || selected.TrangThai != "Thành công") return;
        var confirm = MessageBox.Show(
            $"Khôi phục dữ liệu từ bản tạo lúc {selected.TaoLucUtc.ToLocalTime():dd/MM/yyyy HH:mm}?\n\n" +
            "Hệ thống sẽ tự tạo thêm một bản sao trước khi khôi phục. Tài khoản, mật khẩu và phiên đăng nhập được giữ nguyên.",
            "Xác nhận khôi phục", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (confirm != DialogResult.Yes) return;
        try
        {
            SetBusy(true);
            var result = await _api.RestoreBackupAsync(selected.Id, CancellationToken.None);
            MessageBox.Show(result.ThongBao, "Khôi phục thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await LoadBackupsAsync();
            await LoadAuditAsync();
        }
        catch (Exception exception)
        {
            MessageBox.Show(exception.Message, "Khôi phục thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void UpdateBackupButtons()
    {
        var available = CurrentBackup?.TrangThai == "Thành công";
        _download.Enabled = available;
        _restore.Enabled = available;
    }

    private void SetBusy(bool busy)
    {
        _backup.Enabled = _refresh.Enabled = !busy;
        if (busy) _download.Enabled = _restore.Enabled = false;
        else UpdateBackupButtons();
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }
}
