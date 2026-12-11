using SportsCourtBooking.Application.DTOs;

namespace SportsCourtBooking.Application.Common;

/// <summary>Tạo tệp .ics để khách thêm giờ chơi vào lịch trên điện thoại hoặc máy tính.</summary>
public static class CalendarInvite
{
    public static string Create(BookingDetailDto booking, DateTime nowUtc)
    {
        var place = string.Join(", ", new[] { booking.FacilityName, booking.FacilityAddress ?? booking.Location }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var lines = new[]
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//San Nha//Dat san//VI",
            "BEGIN:VEVENT",
            $"UID:booking-{booking.Id}@sannha",
            $"DTSTAMP:{nowUtc:yyyyMMdd'T'HHmmss'Z'}",
            $"DTSTART:{ToUtc(booking.BookingDate, booking.StartTime)}",
            $"DTEND:{ToUtc(booking.BookingDate, booking.EndTime)}",
            $"SUMMARY:{Escape($"Chơi thể thao: {booking.CourtName}")}",
            $"LOCATION:{Escape(place)}",
            $"DESCRIPTION:{Escape($"Đơn #{booking.Id}. Nên đến trước 10–15 phút để nhận sân.")}",
            "BEGIN:VALARM",
            "ACTION:DISPLAY",
            $"DESCRIPTION:{Escape($"Sắp tới giờ chơi ở {booking.CourtName}")}",
            "TRIGGER:-PT1H",
            "END:VALARM",
            "END:VEVENT",
            "END:VCALENDAR"
        };
        return string.Join("\r\n", lines) + "\r\n";
    }

    private static string ToUtc(DateOnly date, TimeOnly time)
        => date.ToDateTime(time).AddHours(-7).ToString("yyyyMMdd'T'HHmmss'Z'");

    private static string Escape(string text)
        => text.Replace(@"\", @"\\").Replace(";", @"\;").Replace(",", @"\,").ReplaceLineEndings(@"\n");
}
