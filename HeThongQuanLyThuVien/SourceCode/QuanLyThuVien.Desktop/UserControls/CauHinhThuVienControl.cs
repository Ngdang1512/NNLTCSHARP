using QuanLyThuVien.Application.DTOs;
using QuanLyThuVien.Desktop.Services;
using QuanLyThuVien.Desktop.Theme;

namespace QuanLyThuVien.Desktop.UserControls;

public sealed class CauHinhThuVienControl : UserControl
{
    private readonly MuonTraApiClient _api = new();
    private readonly NumericUpDown _maxBooks = Ui.Number(1, 100, 5);
    private readonly NumericUpDown _loanDays = Ui.Number(1, 365, 14);
    private readonly NumericUpDown _maxRenewals = Ui.Number(0, 10, 2);
    private readonly NumericUpDown _renewalDays = Ui.Number(1, 90, 7);
    private readonly NumericUpDown _overdueBlockDays = Ui.Number(1, 365, 30);
    private readonly NumericUpDown _cardMonths = Ui.Number(1, 120, 12);
    private readonly NumericUpDown _dailyFine = Ui.Number(1, 1_000_000, 1000);
    private readonly AppButton _save = Ui.Button("Lưu cấu hình", ButtonKind.Primary);
    private readonly Label _status = Ui.Hint("Đang tải cấu hình...");

    public CauHinhThuVienControl()
    {
        _dailyFine.ThousandsSeparator = true;
        var fields = new FormGrid(3);
        fields.Add("Số sách mượn tối đa", _maxBooks);
        fields.Add("Số ngày mượn tối đa", _loanDays);
        fields.Add("Thời hạn thẻ (tháng)", _cardMonths);
        fields.Add("Số lần gia hạn tối đa", _maxRenewals);
        fields.Add("Số ngày mỗi lần gia hạn", _renewalDays);
        fields.Add("Quá hạn bị ngừng mượn (ngày)", _overdueBlockDays);
        fields.Add("Mức phạt mỗi ngày (đồng)", _dailyFine);

        _save.Click += async (_, _) => await SaveAsync();
        var card = new CardPanel("Quy định mượn trả và thẻ độc giả");
        card.AddRow(fields);
        card.AddRow(Ui.Hint("Các giới hạn này được kiểm tra trực tiếp khi lập phiếu, duyệt yêu cầu mượn, gia hạn và tính tiền phạt."));
        card.AddRow(Ui.ButtonBar(_save));
        card.AddRow(_status);
        Ui.SetupPage(this, Ui.ScrollStack(0, card));
        Load += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            SetBusy(true);
            Bind(await _api.GetLibraryConfigurationAsync(CancellationToken.None));
            _status.Text = "Đã tải cấu hình hiện tại.";
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            MessageBox.Show(exception.Message, "Cấu hình thư viện", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task SaveAsync()
    {
        try
        {
            SetBusy(true);
            var saved = await _api.SetLibraryConfigurationAsync(new CapNhatCauHinhThuVienDto
            {
                MucPhatMoiNgay = _dailyFine.Value,
                SoSachMuonToiDa = (int)_maxBooks.Value,
                SoNgayMuon = (int)_loanDays.Value,
                SoLanGiaHanToiDa = (int)_maxRenewals.Value,
                SoNgayMoiLanGiaHan = (int)_renewalDays.Value,
                SoNgayQuaHanKhoaThe = (int)_overdueBlockDays.Value,
                ThoiHanTheThang = (int)_cardMonths.Value
            }, CancellationToken.None);
            Bind(saved);
            _status.Text = $"Đã lưu lúc {saved.CapNhatLuc:dd/MM/yyyy HH:mm}.";
            MessageBox.Show("Đã cập nhật quy định thư viện.", "Cấu hình thư viện", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
            MessageBox.Show(exception.Message, "Cấu hình thư viện", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void Bind(CauHinhThuVienDto value)
    {
        _dailyFine.Value = Clamp(_dailyFine, value.MucPhatMoiNgay);
        _maxBooks.Value = Clamp(_maxBooks, value.SoSachMuonToiDa);
        _loanDays.Value = Clamp(_loanDays, value.SoNgayMuon);
        _maxRenewals.Value = Clamp(_maxRenewals, value.SoLanGiaHanToiDa);
        _renewalDays.Value = Clamp(_renewalDays, value.SoNgayMoiLanGiaHan);
        _overdueBlockDays.Value = Clamp(_overdueBlockDays, value.SoNgayQuaHanKhoaThe);
        _cardMonths.Value = Clamp(_cardMonths, value.ThoiHanTheThang);
    }

    private static decimal Clamp(NumericUpDown input, decimal value) =>
        Math.Min(input.Maximum, Math.Max(input.Minimum, value));

    private void SetBusy(bool busy)
    {
        _save.Enabled = !busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
    }
}
