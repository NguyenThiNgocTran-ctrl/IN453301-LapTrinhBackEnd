using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>3.1: unit tests for the pure rules in RegistrationRules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    [Fact]
    public void HasSeat_KhoaConCho_TraTrue()
    {
        // Arrange
        const int capacity = 30;
        const int active = 10;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasSeat_KhoaDaDay_TraFalse()
    {
        Assert.False(RegistrationRules.HasSeat(capacity: 2, activeCount: 2));
    }

    [Fact]
    public void HasSeat_VuotQuaSiSo_TraFalse()
    {
        Assert.False(RegistrationRules.HasSeat(capacity: 2, activeCount: 3));
    }

    [Theory]
    [InlineData("confirmed", true)]
    [InlineData("cancelled", true)]
    [InlineData("pending", false)]
    [InlineData("unknown", false)]
    [InlineData(null, false)]
    public void IsValidTargetStatus_KiemTraTrangThaiDich(string? status, bool expected)
    {
        var result = RegistrationRules.IsValidTargetStatus(status);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("pending", "confirmed", true)]
    [InlineData("pending", "cancelled", true)]
    [InlineData("confirmed", "cancelled", true)]
    [InlineData("confirmed", "pending", false)]
    [InlineData("cancelled", "confirmed", false)]
    [InlineData("cancelled", "pending", false)]
    [InlineData("pending", "pending", false)]
    public void CanChangeStatus_KiemTraChuyenTrangThai(string from, string to, bool expected)
    {
        var result = RegistrationRules.CanChangeStatus(from, to);
        Assert.Equal(expected, result);
    }
}