using QuanLyThuVien.Application.DTOs;
using QuanLyThuVien.Application.Interfaces;
using QuanLyThuVien.Domain.Entities;

namespace QuanLyThuVien.Application.Services;

public sealed class BorrowingRuleException(string message) : Exception(message);
public sealed class BorrowingConflictException(string message) : Exception(message);

public sealed class MuonTraService(IMuonTraRepository repository) : IMuonTraService
{
    public async Task<IReadOnlyList<MuonTraDto>> SearchAsync(
        string? search, string? trangThai, string? loaiNgay, DateTime? tuNgay, DateTime? denNgay,
        bool chiQuaHan, CancellationToken cancellationToken)
    {
        var loans = await repository.SearchAsync(search, trangThai, loaiNgay, tuNgay, denNgay, chiQuaHan, cancellationToken);
        var configuration = await repository.GetCauHinhThuVienAsync(cancellationToken);
        return loans.Select(loan => MapHeader(loan, configuration)).ToList();
    }

    public async Task<MuonTraChiTietDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdAsync(id, cancellationToken);
        if (loan is null) return null;
        return MapDetail(loan, await repository.GetCauHinhThuVienAsync(cancellationToken));
    }

    public async Task<IReadOnlyList<MuonTraDto>> GetForReaderAsync(int readerId, CancellationToken cancellationToken)
    {
        var loans = await repository.GetForReaderAsync(readerId, cancellationToken);
        var configuration = await repository.GetCauHinhThuVienAsync(cancellationToken);
        return loans.Select(loan => MapHeader(loan, configuration)).ToList();
    }

    public async Task<MuonTraChiTietDto?> GetByIdForReaderAsync(int readerId, int maPhieu, CancellationToken cancellationToken)
    {
        var loan = await repository.GetByIdForReaderAsync(readerId, maPhieu, cancellationToken);
        if (loan is null) return null;
        return MapDetail(loan, await repository.GetCauHinhThuVienAsync(cancellationToken));
    }

    public Task<IReadOnlyList<SachMuonOptionDto>> GetSachConHangAsync(CancellationToken cancellationToken) =>
        repository.GetSachConHangAsync(cancellationToken);

    public async Task<IReadOnlyList<QuaHanDto>> GetQuaHanAsync(string? search, CancellationToken cancellationToken)
    {
        var items = await repository.GetQuaHanAsync(search, cancellationToken);
        var today = DateTime.Today;
        return items.Select(item => new QuaHanDto
        {
            MaPhieu = item.MaPhieu,
            MaChiTiet = item.MaChiTiet,
            MaSach = item.MaSach,
            TenSach = item.Sach.TenSach,
            MaDocGia = item.PhieuMuon.MaDocGia,
            TenDocGia = item.PhieuMuon.DocGia.HoTen,
            NgayMuon = item.PhieuMuon.NgayMuon,
            HanTra = item.PhieuMuon.HanTra,
            SoLuongConMuon = item.SoLuongMuon - item.SoLuongDaXuLy,
            SoNgayTre = Math.Max(0, (today - item.PhieuMuon.HanTra.Date).Days)
        }).ToList();
    }

    public async Task<MuonTraChiTietDto> CreateAsync(TaoMuonTraDto request, CancellationToken cancellationToken)
    {
        var loan = await repository.CreateAsync(request, cancellationToken);
        return MapDetail(loan, await repository.GetCauHinhThuVienAsync(cancellationToken));
    }

    public async Task<MuonTraChiTietDto?> TraChiTietAsync(
        int maPhieu, int maChiTiet, TraChiTietDto request, CancellationToken cancellationToken)
    {
        var loan = await repository.TraChiTietAsync(maPhieu, maChiTiet, request, cancellationToken);
        if (loan is null) return null;
        return MapDetail(loan, await repository.GetCauHinhThuVienAsync(cancellationToken));
    }

    public async Task<MuonTraChiTietDto?> GiaHanAsync(int maPhieu, CancellationToken cancellationToken)
    {
        var loan = await repository.GiaHanAsync(maPhieu, cancellationToken);
        if (loan is null) return null;
        return MapDetail(loan, await repository.GetCauHinhThuVienAsync(cancellationToken));
    }

    public Task<TienPhatDto?> GetTienPhatAsync(int maPhieu, CancellationToken cancellationToken) =>
        repository.GetTienPhatAsync(maPhieu, cancellationToken);

    public Task<TienPhatDto?> GetTienPhatForReaderAsync(int readerId, int maPhieu, CancellationToken cancellationToken) =>
        repository.GetTienPhatForReaderAsync(readerId, maPhieu, cancellationToken);

    public Task<TienPhatDto?> UpdateTienPhatAsync(
        int maPhieu, CapNhatTienPhatDto request, CancellationToken cancellationToken) =>
        repository.UpdateTienPhatAsync(maPhieu, request, cancellationToken);

    public Task<KhoanThuTienPhatDto> ThuTienPhatAsync(
        int maPhieu, ThuTienPhatDto request, CancellationToken cancellationToken) =>
        repository.ThuTienPhatAsync(maPhieu, request, cancellationToken);

    public Task<CauHinhTienPhatDto> GetCauHinhTienPhatAsync(CancellationToken cancellationToken) =>
        repository.GetCauHinhTienPhatAsync(cancellationToken);

    public Task<CauHinhTienPhatDto> SetCauHinhTienPhatAsync(decimal mucPhatMoiNgay, CancellationToken cancellationToken) =>
        repository.SetCauHinhTienPhatAsync(mucPhatMoiNgay, cancellationToken);

    public Task<CauHinhThuVienDto> GetCauHinhThuVienAsync(CancellationToken cancellationToken) =>
        repository.GetCauHinhThuVienAsync(cancellationToken);

    public Task<CauHinhThuVienDto> SetCauHinhThuVienAsync(
        CapNhatCauHinhThuVienDto request, CancellationToken cancellationToken) =>
        repository.SetCauHinhThuVienAsync(request, cancellationToken);

    private static MuonTraDto MapHeader(PhieuMuon loan, CauHinhThuVienDto configuration)
    {
        var outstanding = loan.ChiTiets.Sum(item => item.SoLuongMuon - item.SoLuongDaXuLy);
        var conNo = GiaHanMuonPolicy.TinhConNo(loan.ChiTiets.SelectMany(item => item.LichSuTra));
        var lyDoKhongGiaHan = GiaHanMuonPolicy.KiemTra(
            outstanding, loan.HanTra, loan.SoLanGiaHan, conNo, DateTime.Today,
            configuration.SoLanGiaHanToiDa);

        return new MuonTraDto
        {
            MaPhieu = loan.MaPhieu,
            MaDocGia = loan.MaDocGia,
            TenDocGia = loan.DocGia.HoTen,
            NguoiLap = loan.NguoiLap,
            NgayMuon = loan.NgayMuon,
            HanTra = loan.HanTra,
            SoLuongConMuon = outstanding,
            TrangThai = GetStatus(loan, outstanding),
            SoLanGiaHan = loan.SoLanGiaHan,
            SoLanGiaHanToiDa = configuration.SoLanGiaHanToiDa,
            SoNgayGiaHanMoiLan = configuration.SoNgayMoiLanGiaHan,
            CoTheGiaHan = lyDoKhongGiaHan is null,
            LyDoKhongGiaHan = lyDoKhongGiaHan
        };
    }

    private static MuonTraChiTietDto MapDetail(PhieuMuon loan, CauHinhThuVienDto configuration)
    {
        var header = MapHeader(loan, configuration);
        return new MuonTraChiTietDto
        {
            MaPhieu = header.MaPhieu,
            MaDocGia = header.MaDocGia,
            TenDocGia = header.TenDocGia,
            NguoiLap = header.NguoiLap,
            NgayMuon = header.NgayMuon,
            HanTra = header.HanTra,
            SoLuongConMuon = header.SoLuongConMuon,
            TrangThai = header.TrangThai,
            SoLanGiaHan = header.SoLanGiaHan,
            SoLanGiaHanToiDa = header.SoLanGiaHanToiDa,
            SoNgayGiaHanMoiLan = header.SoNgayGiaHanMoiLan,
            CoTheGiaHan = header.CoTheGiaHan,
            LyDoKhongGiaHan = header.LyDoKhongGiaHan,
            ChiTiet = loan.ChiTiets.OrderBy(item => item.MaChiTiet).Select(item => new ChiTietMuonTraDto
            {
                MaChiTiet = item.MaChiTiet,
                MaSach = item.MaSach,
                TenSach = item.Sach.TenSach,
                SoLuongMuon = item.SoLuongMuon,
                SoLuongDaXuLy = item.SoLuongDaXuLy,
                LichSuTra = item.LichSuTra.OrderBy(history => history.NgayTra).ThenBy(history => history.MaLanTra)
                    .Select(MapReturn).ToList()
            }).ToList()
        };
    }

    private static LanTraSachDto MapReturn(ChiTietTraSach history) => new()
    {
        MaLanTra = history.MaLanTra,
        SoLuongXuLy = history.SoLuongXuLy,
        NgayTra = history.NgayTra,
        TinhTrangSach = history.TinhTrangSach,
        SoNgayTre = history.SoNgayTre,
        MucPhatMoiNgayApDung = history.MucPhatMoiNgayApDung,
        SoTienPhatPhaiThu = history.SoTienPhatPhaiThu,
        DaThu = history.CacKhoanThu.Sum(payment => payment.SoTien),
        LichSuThu = history.CacKhoanThu.OrderBy(payment => payment.NgayThu).Select(payment => new KhoanThuTienPhatDto
        {
            MaKhoanThu = payment.MaKhoanThu, MaLanTra = payment.MaLanTra, SoTien = payment.SoTien,
            NgayThu = payment.NgayThu, NguoiThu = payment.NguoiThu
        }).ToList()
    };

    private static string GetStatus(PhieuMuon loan, int outstanding) =>
        outstanding == 0 ? "Đã hoàn tất" : loan.HanTra.Date < DateTime.Today ? "Quá hạn" : "Đang mượn";
}
