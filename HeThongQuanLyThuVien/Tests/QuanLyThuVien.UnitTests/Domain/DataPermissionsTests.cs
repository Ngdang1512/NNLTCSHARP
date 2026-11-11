using QuanLyThuVien.Domain.Enums;

namespace QuanLyThuVien.UnitTests.Domain;

public sealed class DataPermissionsTests
{
    [Fact]
    public void Full_ChuaDuNamQuyen()
    {
        Assert.True(DataPermissions.Includes(DataPermissions.Full, DataPermissions.View));
        Assert.True(DataPermissions.Includes(DataPermissions.Full, DataPermissions.Create));
        Assert.True(DataPermissions.Includes(DataPermissions.Full, DataPermissions.Update));
        Assert.True(DataPermissions.Includes(DataPermissions.Full, DataPermissions.Delete));
        Assert.True(DataPermissions.Includes(DataPermissions.Full, DataPermissions.Export));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(31, true)]
    [InlineData(32, false)]
    [InlineData(-1, false)]
    public void IsValid_ChiChapNhanNamBitQuyen(int value, bool expected) =>
        Assert.Equal(expected, DataPermissions.IsValid(value));
}
