using SportsCourtBooking.Application.Common;

namespace SportsCourtBooking.Tests;

public class CourtNamesTests
{
    [Theory]
    [InlineData("Sân Bóng Đá 5 Người (Sân A)", "Bóng đá mini", "Sân A (5 Người)")]
    [InlineData("Sân Cầu Lông VIP 1", "Cầu lông", "Sân VIP 1")]
    [InlineData("Sân Cầu Lông 1 - Bình Thạnh", "Cầu lông", "Sân 1 - Bình Thạnh")]
    [InlineData("Sân Tennis VIP Có Mái Che", "Tennis", "Sân VIP Có Mái Che")]
    [InlineData("Sân Tennis (Sân B)", "Tennis", "Sân B")]
    [InlineData("Sân Pickleball", "Pickleball", "Sân Pickleball")]
    [InlineData("Sân trung tâm", "Tennis", "Sân trung tâm")]
    [InlineData("Sân Tennis 1 ()", "Tennis", "Sân Tennis 1 ()")]
    [InlineData("Sân 1", "", "Sân 1")]
    public void Shorten_DropsSportAndKeepsWhatTellsCourtsApart(string name, string sport, string expected)
    {
        Assert.Equal(expected, CourtNames.Shorten(name, sport));
    }
}
