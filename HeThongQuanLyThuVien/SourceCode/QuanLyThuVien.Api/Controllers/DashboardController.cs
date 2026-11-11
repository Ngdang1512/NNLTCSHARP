using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Api.Authorization;
using QuanLyThuVien.Api.Services;
using QuanLyThuVien.Application.DTOs;
using QuanLyThuVien.Application.Interfaces;
using QuanLyThuVien.Domain.Enums;
using QuanLyThuVien.Infrastructure.Persistence;

namespace QuanLyThuVien.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = AccountRoles.Staff)]
[EnforceDataPermissions]
public sealed class DashboardController(
    IThongKeService service,
    LibraryDbContext db,
    BackupStorageService backupStorage) : ControllerBase
{
    [HttpGet("tong-quan")]
    public async Task<ActionResult<DashboardTongQuanDto>> TongQuan(CancellationToken ct) =>
        Ok(await service.GetDashboardTongQuanAsync(ct));

    [HttpGet("hoat-dong")]
    public async Task<ActionResult<IReadOnlyList<DashboardHoatDongDto>>> HoatDong(CancellationToken ct) =>
        Ok(await service.GetDashboardHoatDongAsync(ct));

    [HttpGet("thong-bao")]
    public async Task<ActionResult<DashboardThongBaoDto>> ThongBao(CancellationToken ct)
    {
        var now = DateTime.Now;
        var isAdmin = User.IsInRole(AccountRoles.Admin);
        var pendingBorrow = await db.YeuCauMuon.AsNoTracking()
            .CountAsync(x => x.TrangThai == YeuCauMuonTrangThai.ChoDuyet, ct);
        var overdue = await db.PhieuMuon.AsNoTracking()
            .CountAsync(x => x.HanTra < now && x.ChiTiets.Any(c => c.SoLuongDaXuLy < c.SoLuongMuon), ct);
        var pendingLock = isAdmin
            ? await db.YeuCauKhoaTaiKhoan.AsNoTracking()
                .CountAsync(x => x.TrangThai == YeuCauKhoaTaiKhoanTrangThai.ChoDuyet, ct)
            : 0;

        var recentFailures = isAdmin
            ? (await backupStorage.ListAsync(ct))
                .Where(x => x.TrangThai == "Thất bại" && x.TaoLucUtc >= DateTime.UtcNow.AddDays(-7))
                .OrderByDescending(x => x.TaoLucUtc)
                .ToList()
            : [];
        var latestFailure = recentFailures.FirstOrDefault();

        return Ok(new DashboardThongBaoDto
        {
            SoYeuCauMuonChoDuyet = pendingBorrow,
            SoPhieuQuaHan = overdue,
            LaQuanTriVien = isAdmin,
            SoYeuCauKhoaChoDuyet = pendingLock,
            SoLoiSaoLuuBayNgay = recentFailures.Count,
            LoiSaoLuuGanNhatLucUtc = latestFailure?.TaoLucUtc,
            NoiDungLoiSaoLuuGanNhat = latestFailure?.ThongBao
        });
    }
}
