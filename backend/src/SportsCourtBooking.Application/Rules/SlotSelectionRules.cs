using SportsCourtBooking.Application.Common;

namespace SportsCourtBooking.Application.Rules;

/// <summary>
/// Giữ lại các giờ khách đã chọn khi lịch được tải lại (đổi ngày, đổi sân, quay lại từ trang xem lại).
/// Giờ không còn trống bị bỏ ra và được nêu rõ trong thông báo.
/// </summary>
public static class SlotSelectionRules
{
    public sealed record RestoredSelection(int[] Hours, string? Message);

    public static RestoredSelection Restore(
        IEnumerable<int>? requestedHours,
        IReadOnlyCollection<int> bookedHours,
        IReadOnlyCollection<int> pastHours,
        IReadOnlyCollection<int>? closedHours = null,
        IReadOnlyCollection<int>? ownHours = null)
    {
        if (!BookingRules.TryNormalizeHours(requestedHours, out var hours, out _))
        {
            return new RestoredSelection([], null);
        }

        var closed = hours.Where(hour => closedHours?.Contains(hour) == true).ToArray();
        var own = hours.Except(closed).Where(hour => ownHours?.Contains(hour) == true).ToArray();
        var booked = hours.Except(closed).Except(own).Where(bookedHours.Contains).ToArray();
        var past = hours.Except(closed).Except(own).Except(booked).Where(pastHours.Contains).ToArray();
        var kept = hours.Except(closed).Except(own).Except(booked).Except(past).ToArray();
        if (kept.Length == hours.Length)
        {
            return new RestoredSelection(hours, null);
        }

        // Bỏ một giờ ở giữa làm các giờ còn lại không liền nhau, nên chỉ giữ đoạn liền dài nhất.
        kept = LongestRun(kept);

        var reasons = new List<string>();
        if (closed.Length > 0)
        {
            reasons.Add($"{FormatRanges(closed)} ngoài giờ mở cửa");
        }

        if (past.Length > 0)
        {
            reasons.Add($"{FormatRanges(past)} đã qua");
        }

        if (own.Length > 0)
        {
            reasons.Add($"{FormatRanges(own)} đã nằm trong lịch của bạn");
        }

        if (booked.Length > 0)
        {
            reasons.Add($"{FormatRanges(booked)} đã có người đặt");
        }

        var nextStep = kept.Length > 0
            ? $"Bạn vẫn đang chọn {FormatRanges(kept)}."
            : "Vui lòng chọn giờ khác.";

        return new RestoredSelection(kept, $"Khung {string.Join(", khung ", reasons)}. {nextStep}");
    }

    private static int[] LongestRun(IEnumerable<int> hours)
        => SplitRuns(hours).OrderByDescending(run => run.Length).FirstOrDefault() ?? [];

    private static string FormatRanges(IEnumerable<int> hours)
        => string.Join(", ", SplitRuns(hours).Select(HourRange.Format));

    private static IEnumerable<int[]> SplitRuns(IEnumerable<int> hours)
        => hours
            .OrderBy(hour => hour)
            .Select((hour, index) => (hour, index))
            .GroupBy(item => item.hour - item.index, item => item.hour)
            .Select(group => group.ToArray());
}
