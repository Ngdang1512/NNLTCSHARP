using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Api.Services;
using QuanLyThuVien.Application.DTOs;
using QuanLyThuVien.Domain.Enums;
using QuanLyThuVien.Infrastructure.Persistence;

namespace QuanLyThuVien.Api.Controllers;

[ApiController]
[Route("api/quan-tri-he-thong")]
[Authorize(Roles = AccountRoles.Admin)]
public sealed class QuanTriHeThongController(
    AuditTrailService auditTrail,
    LibraryDbContext dbContext) : ControllerBase
{
    private static readonly string[] BackupTables =
    [
        "Sach", "TheLoai", "TacGia", "Sach_TacGia", "DocGia", "NhanVien",
        "NhanVien_TrangThaiLichSu", "PhieuMuon", "ChiTiet_PhieuMuon", "ChiTietTraSach",
        "ThuTienPhat", "CauHinhTienPhat", "YeuCauMuon", "YeuCauKhoaTaiKhoan"
    ];

    [HttpGet("nhat-ky")]
    public async Task<ActionResult<IReadOnlyList<AuditLogDto>>> SearchAudit(
        [FromQuery] string? search,
        [FromQuery] bool? thanhCong,
        [FromQuery] DateTime? tuNgayUtc,
        [FromQuery] DateTime? denNgayUtc,
        [FromQuery] int take = 300,
        CancellationToken cancellationToken = default) =>
        Ok(await auditTrail.SearchAsync(search, thanhCong, tuNgayUtc, denNgayUtc, take, cancellationToken));

    [HttpPost("sao-luu")]
    public async Task<IActionResult> Backup(CancellationToken cancellationToken)
    {
        var tables = new Dictionary<string, IReadOnlyList<Dictionary<string, object?>>>(StringComparer.Ordinal);
        foreach (var table in BackupTables)
            tables[table] = await ReadTableAsync(table, cancellationToken);
        tables["TaiKhoan"] = await ReadTableAsync(
            "TaiKhoan",
            cancellationToken,
            "[MaTaiKhoan], [TenDangNhap], [TenDangNhapChuanHoa], [TenHienThi], [VaiTro], " +
            "[TrangThai], [MaNhanVien], [MaDocGia], [QuyenDuLieu], [BatBuocDoiMatKhau], " +
            "[NgayTaoUtc], [CapNhatLucUtc], [KhoaDenUtc]");

        // Chỉ sao lưu dữ liệu nghiệp vụ. Bảng phiên và hash mật khẩu được cố ý loại bỏ.
        var document = new
        {
            PhienBan = 1,
            TaoLucUtc = DateTime.UtcNow,
            GhiChu = "Bản sao lưu dữ liệu nghiệp vụ; không chứa mật khẩu hoặc token đăng nhập.",
            Bang = tables
        };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(document, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        return File(bytes, "application/json", $"QuanLyThuVien_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.json");
    }

    private async Task<IReadOnlyList<Dictionary<string, object?>>> ReadTableAsync(
        string tableName, CancellationToken cancellationToken, string columns = "*")
    {
        var connection = dbContext.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {columns} FROM [dbo].[{tableName}]";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(reader.FieldCount, StringComparer.Ordinal);
            for (var index = 0; index < reader.FieldCount; index++)
                row[reader.GetName(index)] = await reader.IsDBNullAsync(index, cancellationToken)
                    ? null
                    : reader.GetValue(index);
            rows.Add(row);
        }
        return rows;
    }
}
