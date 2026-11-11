using System.Data;
using System.Security.Claims;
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
    BackupStorageService backupStorage,
    DatabaseRestoreService restoreService,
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
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Admin";
        try
        {
            var bytes = await CreateBackupBytesAsync(cancellationToken);
            var record = await backupStorage.SaveAsync(bytes, userName, "Thủ công", cancellationToken);
            return File(bytes, "application/json", record.TenTep);
        }
        catch (Exception exception)
        {
            await backupStorage.RecordFailureAsync(userName, "Thủ công", exception.Message, cancellationToken);
            return Problem("Không thể tạo bản sao lưu dữ liệu.", statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    [HttpGet("sao-luu")]
    public async Task<ActionResult<IReadOnlyList<BackupHistoryDto>>> BackupHistory(CancellationToken cancellationToken) =>
        Ok(await backupStorage.ListAsync(cancellationToken));

    [HttpGet("sao-luu/{id:guid}/tep")]
    public async Task<IActionResult> DownloadBackup(Guid id, CancellationToken cancellationToken)
    {
        var stored = await backupStorage.ReadAsync(id, cancellationToken);
        return stored is null
            ? NotFound(new ProblemDetails { Title = "Không tìm thấy tệp sao lưu.", Status = StatusCodes.Status404NotFound })
            : File(stored.Value.Bytes, "application/json", stored.Value.Record.TenTep);
    }

    [HttpPost("sao-luu/{id:guid}/khoi-phuc")]
    public async Task<ActionResult<RestoreBackupResultDto>> RestoreBackup(Guid id, CancellationToken cancellationToken)
    {
        var userName = User.FindFirstValue(ClaimTypes.Name) ?? "Admin";
        var stored = await backupStorage.ReadAsync(id, cancellationToken);
        if (stored is null) return NotFound(new ProblemDetails { Title = "Không tìm thấy tệp sao lưu.", Status = StatusCodes.Status404NotFound });

        try
        {
            var beforeRestore = await CreateBackupBytesAsync(cancellationToken);
            await backupStorage.SaveAsync(beforeRestore, userName, "Trước khôi phục", cancellationToken);
            await restoreService.RestoreAsync(stored.Value.Bytes, cancellationToken);
            var now = DateTime.UtcNow;
            await backupStorage.MarkRestoredAsync(id, userName, "Khôi phục thành công.", cancellationToken);
            return Ok(new RestoreBackupResultDto
            {
                BackupId = id,
                KhoiPhucLucUtc = now,
                ThongBao = "Đã khôi phục dữ liệu nghiệp vụ. Tài khoản, mật khẩu và phiên đăng nhập được giữ nguyên."
            });
        }
        catch (Exception exception)
        {
            await backupStorage.RecordFailureAsync(userName, "Khôi phục", exception.Message, cancellationToken);
            return Problem("Khôi phục thất bại; giao dịch đã được hoàn tác. " + exception.Message,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private async Task<byte[]> CreateBackupBytesAsync(CancellationToken cancellationToken)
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
        return bytes;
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
