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
        bool hasOtherFreeHours = true)
    {
        if (!BookingRules.TryNormalizeHours(requestedHours, out var hours, out _))
        {
            return new RestoredSelection([], null);
        }

        var closed = hours.Where(hour => closedHours?.Contains(hour) == true).ToArray();
        var booked = hours.Except(closed).Where(bookedHours.Contains).ToArray();
        var past = hours.Except(closed).Except(booked).Where(pastHours.Contains).ToArray();
        if (closed.Length == 0 && booked.Length == 0 && past.Length == 0)
        {
            return new RestoredSelection(hours, null);
        }

        // Bỏ một giờ ở giữa làm các giờ còn lại không liền nhau, nên chỉ giữ đoạn liền dài nhất.
        var kept = LongestRun(hours.Except(closed).Except(booked).Except(past));

        var reasons = new List<string>();
        if (closed.Length > 0)
        {
            reasons.Add($"{FormatRanges(closed)} ngoài giờ mở cửa");
        }

        if (past.Length > 0)
        {
            reasons.Add($"{FormatRanges(past)} đã qua");
        }

        if (booked.Length > 0)
        {
            reasons.Add($"{FormatRanges(booked)} đã có người đặt");
        }

        var nextStep = kept.Length > 0
            ? $"Vẫn giữ {FormatRanges(kept)} cho bạn."
            : hasOtherFreeHours ? "Vui lòng chọn giờ khác." : null;

        return new RestoredSelection(kept, $"Khung {string.Join(", khung ", reasons)}. {nextStep}".TrimEnd());
    }

    private static int[] LongestRun(IEnumerable<int> hours)
        => SplitRuns(hours).OrderByDescending(run => run.Length).FirstOrDefault() ?? [];

    private static string FormatRanges(IEnumerable<int> hours)
        => string.Join(", ", SplitRuns(hours).Select(run => $"{run[0]:00}:00–{run[^1] + 1:00}:00"));

    private static IEnumerable<int[]> SplitRuns(IEnumerable<int> hours)
        => hours
            .OrderBy(hour => hour)
            .Select((hour, index) => (hour, index))
            .GroupBy(item => item.hour - item.index, item => item.hour)
            .Select(group => group.ToArray());
}
