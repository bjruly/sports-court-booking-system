using SportsCourtBooking.Application.Common;
using SportsCourtBooking.Application.DTOs;

namespace SportsCourtBooking.Tests;

public class CalendarInviteTests
{
    [Fact]
    public void Create_ConvertsVietnamTimeToUtc_AndEscapesText()
    {
        var booking = new BookingDetailDto
        {
            Id = 32,
            CourtName = "Sân A; 5 Người",
            FacilityName = "Cụm Sân Thủ Đức",
            FacilityAddress = "1 Võ Văn Ngân, Thủ Đức",
            BookingDate = new DateOnly(2026, 12, 14),
            StartTime = new TimeOnly(6, 0),
            EndTime = new TimeOnly(8, 0)
        };

        var lines = CalendarInvite.Create(booking, new DateTime(2026, 12, 12, 1, 2, 3)).Split("\r\n");

        Assert.Contains("DTSTAMP:20261212T010203Z", lines);
        Assert.Contains("DTSTART:20261213T230000Z", lines);
        Assert.Contains("DTEND:20261214T010000Z", lines);
        Assert.Contains(@"SUMMARY:Chơi thể thao: Sân A\; 5 Người", lines);
        Assert.Contains(@"LOCATION:Cụm Sân Thủ Đức\, 1 Võ Văn Ngân\, Thủ Đức", lines);
    }
}
