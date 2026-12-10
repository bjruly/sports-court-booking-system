using SportsCourtBooking.Application.DTOs;
using SportsCourtBooking.Application.Rules;
using SportsCourtBooking.Domain.Enums;

namespace SportsCourtBooking.Web.Models;

/// <summary>Số liệu cho phần tổng quan ở đầu trang chủ khách hàng.</summary>
public sealed class HomeDashboardViewModel
{
    private const int SparkWeeks = 8;

    public bool IsSignedIn { get; private init; }
    public DateOnly Today { get; private init; }

    /// <summary>Ngày dùng để tính giờ trống: hôm nay, hoặc ngày mai nếu hôm nay đã hết khung giờ.</summary>
    public DateOnly AvailabilityDate { get; private init; }
    public int FreeSlots { get; private init; }
    public int TotalSlots { get; private init; }
    public int FreePercent => TotalSlots == 0 ? 0 : (int)Math.Round(FreeSlots * 100d / TotalSlots);

    public int CourtCount { get; private init; }
    public int FacilityCount { get; private init; }
    public decimal LowestPrice { get; private init; }
    public IReadOnlyList<decimal> PriceSpread { get; private init; } = [];

    public int UpcomingCount { get; private init; }
    public int PendingCount { get; private init; }
    public int PlayedHours { get; private init; }
    public decimal MonthValue { get; private init; }
    public IReadOnlyList<decimal> UpcomingPerDay { get; private init; } = [];
    public IReadOnlyList<decimal> HoursPerWeek { get; private init; } = [];
    public IReadOnlyList<decimal> ValuePerWeek { get; private init; } = [];

    public IReadOnlyList<DashboardDay> Week { get; private init; } = [];
    public IReadOnlyList<BookingDto> Agenda { get; private init; } = [];

    public static DateOnly PickAvailabilityDate(DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        return BookingRules.IsSlotInPast(today, BookingRules.ClosingHour - 1, now) ? today.AddDays(1) : today;
    }

    /// <param name="myBookings">null khi khách chưa đăng nhập.</param>
    public static HomeDashboardViewModel Build(
        DateTime now,
        IReadOnlyList<CourtDto> activeCourts,
        IReadOnlyList<BookingDto> availabilityDayBookings,
        IReadOnlyList<BookingDto>? myBookings)
    {
        var today = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        var availabilityDate = PickAvailabilityDate(now);
        var mine = myBookings ?? [];

        int[] OpenHours(CourtDto court)
        {
            var (opening, closing) = BookingRules.GetBookableHours(court.FacilityOpenTime, court.FacilityCloseTime);
            return Enumerable.Range(opening, closing - opening)
                .Where(hour => !BookingRules.IsSlotInPast(availabilityDate, hour, now))
                .ToArray();
        }

        var bookingsByCourt = availabilityDayBookings.ToLookup(b => b.CourtId);
        var busySlots = activeCourts.Sum(court => OpenHours(court).Count(hour =>
            bookingsByCourt[court.Id].Any(b =>
                new TimeOnly(hour, 0) < b.EndTime && new TimeOnly(hour + 1, 0) > b.StartTime)));
        var totalSlots = activeCourts.Sum(court => OpenHours(court).Length);

        bool HasEnded(BookingDto b) => b.BookingDate < today || (b.BookingDate == today && b.EndTime <= time);

        var upcoming = mine
            .Where(b => b.Status is BookingStatus.Pending or BookingStatus.Confirmed && !HasEnded(b))
            .OrderBy(b => b.BookingDate).ThenBy(b => b.StartTime)
            .ToArray();
        var confirmed = mine
            .Where(b => b.Status is BookingStatus.Confirmed or BookingStatus.Completed)
            .ToArray();
        var played = confirmed.Where(HasEnded).ToArray();

        // Mỗi cột của biểu đồ nhỏ là một tuần, cột cuối là 7 ngày gần nhất.
        IReadOnlyList<decimal> PerWeek(IEnumerable<BookingDto> source, Func<BookingDto, decimal> value) =>
            Enumerable.Range(0, SparkWeeks)
                .Select(index =>
                {
                    var end = today.AddDays(-7 * (SparkWeeks - 1 - index));
                    var start = end.AddDays(-6);
                    return source.Where(b => b.BookingDate >= start && b.BookingDate <= end).Sum(value);
                })
                .ToArray();

        static int Hours(BookingDto b) => (int)(b.EndTime - b.StartTime).TotalHours;

        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));

        return new HomeDashboardViewModel
        {
            IsSignedIn = myBookings is not null,
            Today = today,
            AvailabilityDate = availabilityDate,
            TotalSlots = totalSlots,
            FreeSlots = totalSlots - busySlots,
            CourtCount = activeCourts.Count,
            FacilityCount = activeCourts
                .Select(c => c.FacilityId.HasValue ? $"fac_{c.FacilityId}" : $"type_{c.CourtTypeId}_{c.District}")
                .Distinct()
                .Count(),
            LowestPrice = activeCourts.Count == 0 ? 0 : activeCourts.Min(c => c.PricePerHour),
            PriceSpread = activeCourts.Select(c => c.PricePerHour).Order().ToArray(),
            UpcomingCount = upcoming.Length,
            PendingCount = upcoming.Count(b => b.Status == BookingStatus.Pending),
            PlayedHours = played.Sum(Hours),
            MonthValue = confirmed
                .Where(b => b.BookingDate.Year == today.Year && b.BookingDate.Month == today.Month)
                .Sum(b => b.TotalPrice),
            UpcomingPerDay = Enumerable.Range(0, 7)
                .Select(offset => (decimal)upcoming.Count(b => b.BookingDate == today.AddDays(offset)))
                .ToArray(),
            HoursPerWeek = PerWeek(played, b => Hours(b)),
            ValuePerWeek = PerWeek(confirmed, b => b.TotalPrice),
            Week = Enumerable.Range(0, 7)
                .Select(offset => monday.AddDays(offset))
                .Select(day => new DashboardDay(
                    day,
                    mine.Count(b => b.BookingDate == day
                        && b.Status is not (BookingStatus.Cancelled or BookingStatus.Expired))))
                .ToArray(),
            Agenda = upcoming.Take(3).ToArray()
        };
    }
}

public sealed record DashboardDay(DateOnly Date, int BookingCount);
