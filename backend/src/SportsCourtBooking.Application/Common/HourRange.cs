namespace SportsCourtBooking.Application.Common;

/// <summary>Một cách ghi khoảng giờ duy nhất cho mọi trang và mọi thông báo: "18:00 – 20:00".</summary>
public static class HourRange
{
    public static string Format(int startHour, int endHour) => $"{startHour:00}:00 – {endHour:00}:00";

    /// <summary>Khoảng giờ của các khung 1 giờ liền nhau, đã sắp xếp.</summary>
    public static string Format(IReadOnlyList<int> hours) => Format(hours[0], hours[^1] + 1);
}
