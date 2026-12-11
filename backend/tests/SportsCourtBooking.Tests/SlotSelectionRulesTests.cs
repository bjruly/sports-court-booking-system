using SportsCourtBooking.Application.Rules;

namespace SportsCourtBooking.Tests;

public class SlotSelectionRulesTests
{
    [Fact]
    public void Restore_KeepsAllHours_WhenStillAvailable()
    {
        var result = SlotSelectionRules.Restore([17, 16], bookedHours: [8], pastHours: []);

        Assert.Equal(new[] { 16, 17 }, result.Hours);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Restore_DropsBookedHour_AndNamesIt()
    {
        var result = SlotSelectionRules.Restore([16, 17, 18], bookedHours: [18], pastHours: []);

        Assert.Equal(new[] { 16, 17 }, result.Hours);
        Assert.Equal("Khung 18:00 – 19:00 đã có người đặt. Bạn vẫn đang chọn 16:00 – 18:00.", result.Message);
    }

    [Fact]
    public void Restore_NamesHoursOutsideOpeningTime()
    {
        var result = SlotSelectionRules.Restore([6, 7, 8], bookedHours: [], pastHours: [], closedHours: [6, 7]);

        Assert.Equal(new[] { 8 }, result.Hours);
        Assert.Equal("Khung 06:00 – 08:00 ngoài giờ mở cửa. Bạn vẫn đang chọn 08:00 – 09:00.", result.Message);
    }

    [Fact]
    public void Restore_KeepsLongestRun_WhenMiddleHourIsBooked()
    {
        var result = SlotSelectionRules.Restore([10, 11, 12, 13], bookedHours: [11], pastHours: []);

        Assert.Equal(new[] { 12, 13 }, result.Hours);
    }

    [Fact]
    public void Restore_ExplainsPastAndBookedSeparately_WhenNothingIsLeft()
    {
        var result = SlotSelectionRules.Restore([9, 10], bookedHours: [10], pastHours: [9, 10]);

        Assert.Empty(result.Hours);
        Assert.Equal(
            "Khung 09:00 – 10:00 đã qua, khung 10:00 – 11:00 đã có người đặt. Vui lòng chọn giờ khác.",
            result.Message);
    }

    [Fact]
    public void Restore_NamesHoursTheCustomerAlreadyBooked()
    {
        var result = SlotSelectionRules.Restore([18, 19, 20], bookedHours: [18, 19], pastHours: [], ownHours: [18]);

        Assert.Equal(new[] { 20 }, result.Hours);
        Assert.Equal(
            "Khung 18:00 – 19:00 đã nằm trong lịch của bạn, khung 19:00 – 20:00 đã có người đặt. Bạn vẫn đang chọn 20:00 – 21:00.",
            result.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(new int[0])]
    [InlineData(new[] { 6, 9 })]
    [InlineData(new[] { 3 })]
    [InlineData(new[] { 8, 9, 10, 11, 12 })]
    public void Restore_IgnoresMissingOrInvalidHours(int[]? requested)
    {
        var result = SlotSelectionRules.Restore(requested, bookedHours: [], pastHours: []);

        Assert.Empty(result.Hours);
        Assert.Null(result.Message);
    }
}
