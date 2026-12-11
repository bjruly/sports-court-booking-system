using System.Globalization;
using SportsCourtBooking.Application.Common;
using SportsCourtBooking.Domain.Enums;

namespace SportsCourtBooking.Application.Rules;

/// <summary>
/// Quy tắc đặt sân dùng chung cho giao diện (hiển thị) và BookingService (lưu dữ liệu),
/// để giá/giờ hiển thị luôn khớp với giá/giờ lưu trong database.
/// </summary>
public static class BookingRules
{
    /// <summary>Giờ mở cửa (khung đầu tiên bắt đầu 06:00).</summary>
    public const int OpeningHour = 6;

    /// <summary>Giờ đóng cửa (khung cuối kết thúc 22:00, tức bắt đầu 21:00).</summary>
    public const int ClosingHour = 22;

    /// <summary>Một booking gồm tối đa 4 khung 1 giờ liền nhau.</summary>
    public const int MaxSlotsPerBooking = 4;

    /// <summary>Khách tự đặt trước tối đa bấy nhiêu ngày. Chủ sân đặt hộ tại quầy không bị giới hạn này.</summary>
    public const int MaxAdvanceDays = 30;

    /// <summary>Từ giờ này trở đi tính phụ thu giờ cao điểm.</summary>
    public const int PeakStartHour = 17;

    public const decimal PeakSurcharge = 50_000m;

    public const int MaxNoteLength = 500;

    /// <summary>Chỉ đơn đang chờ xác nhận (Pending) mới được xác nhận.</summary>
    public static bool CanConfirm(BookingStatus status) => status == BookingStatus.Pending;

    public static bool CanCheckIn(
        BookingStatus status,
        DateOnly bookingDate,
        DateTime? checkInAt,
        DateOnly today)
        => status == BookingStatus.Confirmed && bookingDate == today && !checkInAt.HasValue;

    /// <summary>Đơn Pending hoặc Confirmed mới được hủy; đơn đã hủy, hết hạn, hoàn thành thì không.</summary>
    public static bool CanCancel(BookingStatus status)
        => status == BookingStatus.Pending || status == BookingStatus.Confirmed;

    public static bool CanCancel(
        BookingStatus status,
        DateOnly bookingDate,
        TimeOnly startTime,
        DateTime nowVietnam,
        DateTime? checkInAt = null)
        => CanCancel(status)
            && !checkInAt.HasValue
            && bookingDate.ToDateTime(startTime) > nowVietnam;

    /// <summary>Giá 1 khung giờ = giá cơ bản của sân + phụ thu (nếu là giờ cao điểm).</summary>
    public static decimal GetSlotPrice(
        decimal basePricePerHour,
        int startHour,
        int peakStartHour = PeakStartHour,
        decimal peakSurcharge = PeakSurcharge)
        => basePricePerHour + (startHour >= peakStartHour ? peakSurcharge : 0m);

    /// <summary>Tổng tiền = cộng giá từng khung giờ trong khoảng [startTime, endTime).</summary>
    public static decimal CalculateTotalPrice(
        decimal basePricePerHour,
        TimeOnly startTime,
        TimeOnly endTime,
        int peakStartHour = PeakStartHour,
        decimal peakSurcharge = PeakSurcharge)
    {
        decimal total = 0m;
        for (var hour = startTime.Hour; hour < endTime.Hour; hour++)
        {
            total += GetSlotPrice(basePricePerHour, hour, peakStartHour, peakSurcharge);
        }

        return total;
    }

    /// <summary>
    /// Chuẩn hóa danh sách giờ bắt đầu người dùng chọn (bỏ trùng, sắp xếp) và kiểm tra:
    /// không rỗng, tối đa 4 khung, nằm trong giờ mở cửa, các khung liền nhau.
    /// </summary>
    public static bool TryNormalizeHours(IEnumerable<int>? input, out int[] hours, out string? error)
    {
        hours = input?.Distinct().OrderBy(h => h).ToArray() ?? Array.Empty<int>();
        error = null;

        if (hours.Length == 0)
        {
            error = "Chưa chọn khung giờ đặt sân.";
            return false;
        }

        if (hours.Length > MaxSlotsPerBooking)
        {
            error = $"Mỗi lượt đặt tối đa {MaxSlotsPerBooking} giờ liền nhau.";
            return false;
        }

        if (hours[0] < OpeningHour || hours[^1] >= ClosingHour)
        {
            error = $"Sân chỉ nhận đặt từ {OpeningHour:00}:00 đến {ClosingHour:00}:00.";
            return false;
        }

        for (var i = 1; i < hours.Length; i++)
        {
            if (hours[i] != hours[i - 1] + 1)
            {
                error = "Vui lòng chọn các giờ liền nhau.";
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Kiểm tra khoảng thời gian đặt sân. Trả về null nếu hợp lệ, ngược lại trả về thông báo lỗi.
    /// <paramref name="nowVietnam"/> là giờ hiện tại theo giờ Việt Nam (xem <see cref="Common.VietnamClock"/>).
    /// </summary>
    public static string? ValidateTimeRange(DateOnly date, TimeOnly startTime, TimeOnly endTime, DateTime nowVietnam)
    {
        if (endTime <= startTime)
        {
            return "Giờ kết thúc phải lớn hơn giờ bắt đầu.";
        }

        if (startTime.Minute != 0 || startTime.Second != 0 || endTime.Minute != 0 || endTime.Second != 0)
        {
            return "Chỉ nhận đặt sân theo giờ tròn (ví dụ 17:00 – 19:00).";
        }

        if (startTime.Hour < OpeningHour || endTime.Hour > ClosingHour)
        {
            return $"Sân chỉ nhận đặt từ {OpeningHour:00}:00 đến {ClosingHour:00}:00.";
        }

        if (endTime.Hour - startTime.Hour > MaxSlotsPerBooking)
        {
            return $"Mỗi lượt đặt tối đa {MaxSlotsPerBooking} giờ liền nhau.";
        }

        var today = DateOnly.FromDateTime(nowVietnam);
        if (date < today)
        {
            return "Không thể đặt sân cho ngày đã qua.";
        }

        if (date == today && startTime <= TimeOnly.FromDateTime(nowVietnam))
        {
            return "Khung giờ này đã qua, vui lòng chọn khung giờ sau.";
        }

        return null;
    }

    /// <summary>Ngày xa nhất khách tự đặt được.</summary>
    public static DateOnly LastBookableDate(DateTime nowVietnam)
        => DateOnly.FromDateTime(nowVietnam).AddDays(MaxAdvanceDays);

    /// <summary>Ngày gần nhất còn nhận đặt: hôm nay, hoặc ngày mai khi giờ cuối của hôm nay đã bắt đầu.</summary>
    public static DateOnly FirstBookableDate(DateTime nowVietnam, int closingHour = ClosingHour)
    {
        var today = DateOnly.FromDateTime(nowVietnam);
        return IsSlotInPast(today, closingHour - 1, nowVietnam) ? today.AddDays(1) : today;
    }

    /// <summary>Kiểm tra giới hạn đặt trước của khách. Trả về null nếu hợp lệ.</summary>
    public static string? ValidateAdvanceLimit(DateOnly date, DateTime nowVietnam)
        => date > LastBookableDate(nowVietnam)
            ? $"Chỉ nhận đặt trước tối đa {MaxAdvanceDays} ngày, đến hết ngày {LastBookableDate(nowVietnam):dd/MM/yyyy}."
            : null;

    /// <summary>
    /// Các giờ tròn khách đặt được ở một cơ sở: phần giao giữa giờ hoạt động của cơ sở và khung giờ của hệ thống.
    /// Sân chưa gán cơ sở, hoặc cơ sở có giờ không đọc được, dùng khung giờ của hệ thống.
    /// </summary>
    public static (int OpeningHour, int ClosingHour) GetBookableHours(string? openTime, string? closeTime)
        => TryGetBookableHours(openTime, closeTime, out var hours) ? hours : (OpeningHour, ClosingHour);

    /// <summary>Kiểm tra giờ hoạt động chủ sân khai báo. Trả về null nếu hợp lệ.</summary>
    public static string? ValidateFacilityHours(string? openTime, string? closeTime)
        => TryGetBookableHours(openTime, closeTime, out _)
            ? null
            : $"Giờ đóng cửa phải sau giờ mở cửa và có ít nhất 1 giờ tròn trong khoảng {HourRange.Format(OpeningHour, ClosingHour)}.";

    private static bool TryGetBookableHours(
        string? openTime,
        string? closeTime,
        out (int OpeningHour, int ClosingHour) hours)
    {
        hours = default;
        if (!TimeOnly.TryParse(openTime, CultureInfo.InvariantCulture, out var open)
            || !TimeOnly.TryParse(closeTime, CultureInfo.InvariantCulture, out var close))
        {
            return false;
        }

        // Mở 06:30 thì khung tròn đầu tiên là 07:00; đóng 00:00 nghĩa là mở tới nửa đêm.
        var openingHour = open.Minute > 0 ? open.Hour + 1 : open.Hour;
        var closingHour = close == TimeOnly.MinValue ? 24 : close.Hour;
        hours = (Math.Max(openingHour, OpeningHour), Math.Min(closingHour, ClosingHour));
        return hours.OpeningHour < hours.ClosingHour;
    }

    /// <summary>Khung giờ bắt đầu lúc <paramref name="startHour"/> đã trôi qua chưa (theo giờ Việt Nam)?</summary>
    public static bool IsSlotInPast(DateOnly date, int startHour, DateTime nowVietnam)
    {
        var today = DateOnly.FromDateTime(nowVietnam);
        if (date < today)
        {
            return true;
        }

        return date == today && new TimeOnly(startHour, 0) <= TimeOnly.FromDateTime(nowVietnam);
    }
}
