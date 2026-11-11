using System.Text.Json;
using QuanLyThuVien.Application.DTOs;

namespace QuanLyThuVien.Api.Services;

public sealed class BackupStorageService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };
    private readonly string _directory;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public BackupStorageService(IWebHostEnvironment environment)
    {
        _directory = Path.Combine(environment.ContentRootPath, "App_Data", "Backups");
        Directory.CreateDirectory(_directory);
    }

    public async Task<BackupHistoryDto> SaveAsync(
        byte[] bytes, string userName, string type, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var id = Guid.NewGuid();
        var fileName = $"QuanLyThuVien_Backup_{now:yyyyMMdd_HHmmss}_{id:N}.json";
        var record = new BackupHistoryDto
        {
            Id = id,
            TenTep = fileName,
            TaoLucUtc = now,
            NguoiTao = userName,
            KichThuocByte = bytes.LongLength,
            TrangThai = "Thành công",
            Loai = type,
            ThongBao = "Đã tạo và kiểm tra tệp JSON."
        };

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await File.WriteAllBytesAsync(DataPath(id), bytes, cancellationToken);
            await WriteMetadataAsync(record, cancellationToken);
            return record;
        }
        finally { _gate.Release(); }
    }

    public async Task RecordFailureAsync(string userName, string type, string message, CancellationToken cancellationToken)
    {
        var record = new BackupHistoryDto
        {
            Id = Guid.NewGuid(),
            TenTep = string.Empty,
            TaoLucUtc = DateTime.UtcNow,
            NguoiTao = userName,
            TrangThai = "Thất bại",
            Loai = type,
            ThongBao = message.Length > 500 ? message[..500] : message
        };
        await _gate.WaitAsync(cancellationToken);
        try { await WriteMetadataAsync(record, cancellationToken); }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<BackupHistoryDto>> ListAsync(CancellationToken cancellationToken)
    {
        var results = new List<BackupHistoryDto>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.meta.json"))
        {
            try
            {
                await using var stream = File.OpenRead(path);
                var item = await JsonSerializer.DeserializeAsync<BackupHistoryDto>(stream, Json, cancellationToken);
                if (item is not null) results.Add(item);
            }
            catch (IOException) { }
            catch (JsonException) { }
        }
        return results.OrderByDescending(x => x.TaoLucUtc).Take(500).ToList();
    }

    public async Task<(BackupHistoryDto Record, byte[] Bytes)?> ReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var record = await ReadMetadataAsync(id, cancellationToken);
        var path = DataPath(id);
        if (record is null || record.TrangThai != "Thành công" || !File.Exists(path)) return null;
        return (record, await File.ReadAllBytesAsync(path, cancellationToken));
    }

    public async Task<BackupHistoryDto?> MarkRestoredAsync(
        Guid id, string userName, string message, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var current = await ReadMetadataAsync(id, cancellationToken);
            if (current is null) return null;
            var updated = new BackupHistoryDto
            {
                Id = current.Id,
                TenTep = current.TenTep,
                TaoLucUtc = current.TaoLucUtc,
                NguoiTao = current.NguoiTao,
                KichThuocByte = current.KichThuocByte,
                TrangThai = current.TrangThai,
                Loai = current.Loai,
                ThongBao = message,
                KhoiPhucLucUtc = DateTime.UtcNow,
                NguoiKhoiPhuc = userName
            };
            await WriteMetadataAsync(updated, cancellationToken);
            return updated;
        }
        finally { _gate.Release(); }
    }

    private async Task<BackupHistoryDto?> ReadMetadataAsync(Guid id, CancellationToken cancellationToken)
    {
        var path = MetadataPath(id);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<BackupHistoryDto>(stream, Json, cancellationToken);
    }

    private Task WriteMetadataAsync(BackupHistoryDto record, CancellationToken cancellationToken) =>
        File.WriteAllTextAsync(MetadataPath(record.Id), JsonSerializer.Serialize(record, Json), cancellationToken);

    private string DataPath(Guid id) => Path.Combine(_directory, id.ToString("N") + ".json");
    private string MetadataPath(Guid id) => Path.Combine(_directory, id.ToString("N") + ".meta.json");
}
