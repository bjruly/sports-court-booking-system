using SportsCourtBooking.Application.Common;
using SportsCourtBooking.Application.Rules;

namespace SportsCourtBooking.Web.Models;

public sealed class CourtCatalogViewModel
{
    public string? Sport { get; init; }

    public string? Area { get; init; }

    public DateOnly PlayDate { get; init; }

    public int? StartHour { get; init; }

    public int? EndHour { get; init; }

    /// <summary>Các khung giờ đang tìm, truyền tiếp sang trang lịch để khách không phải chọn lại.</summary>
    public int[] SelectedHours { get; init; } = [];

    public IReadOnlyList<CourtCardViewModel> Courts { get; init; } = [];

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    public string SortBy { get; init; } = "default";

    public HomeDashboardViewModel? Dashboard { get; init; }
}

public sealed class CourtCardViewModel
{
    public int Id { get; init; }

    public int? FacilityId { get; init; }

    public string FacilityName { get; init; } = string.Empty;

    public string CourtName { get; init; } = string.Empty;

    /// <summary>Tên sân rút gọn, dùng ở chỗ hẹp khi tên cơ sở và môn đã hiện sẵn.</summary>
    public string ShortName => CourtNames.Shorten(CourtName, Sport);

    public string? Phone { get; init; }

    public string Sport { get; init; } = string.Empty;

    public string District { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public int OpeningHour { get; init; } = BookingRules.OpeningHour;

    public int ClosingHour { get; init; } = BookingRules.ClosingHour;

    public string OpeningHours => HourRange.Format(OpeningHour, ClosingHour);

    public decimal StartingPrice { get; init; }

    public int PeakStartHour { get; init; } = BookingRules.PeakStartHour;

    public decimal PeakSurcharge { get; init; } = BookingRules.PeakSurcharge;

    public string Description { get; init; } = string.Empty;

    public string VisualClass { get; init; } = string.Empty;

    /// <summary>Các sân mà thẻ này đại diện (một thẻ trên trang chủ là một cơ sở).</summary>
    public int[] CourtIds { get; init; } = [];

    public int CourtCount { get; init; } = 1;

    public string CourtNamesSummary { get; init; } = string.Empty;

    /// <summary>Giá của một giờ, đã gồm phụ thu nếu là giờ cao điểm.</summary>
    public decimal PriceAt(int hour)
        => BookingRules.GetSlotPrice(StartingPrice, hour, PeakStartHour, PeakSurcharge);
}

public sealed class CourtScheduleViewModel
{
    public CourtCardViewModel Court { get; init; } = new();

    public DateOnly PlayDate { get; init; }

    public IReadOnlyList<CourtSlotViewModel> Slots { get; init; } = [];

    public string? ErrorMessage { get; init; }

    /// <summary>Các sân cùng cơ sở (gồm cả sân đang xem) kèm giờ còn trống trong ngày, để khách so sánh.</summary>
    public IReadOnlyList<CourtAvailabilityViewModel> Courts { get; init; } = [];

    public IReadOnlyList<DayOptionViewModel> Days { get; init; } = [];

    /// <summary>Các giờ khách đã chọn và còn đặt được trong ngày đang xem.</summary>
    public int[] SelectedHours { get; init; } = [];

    /// <summary>Các giờ khách muốn chơi, kể cả giờ không còn trống, để mang theo khi đổi ngày hoặc đổi sân.</summary>
    public int[] RequestedHours { get; init; } = [];
}

public sealed class CourtAvailabilityViewModel
{
    public CourtCardViewModel Court { get; init; } = new();

    public int[] FreeHours { get; init; } = [];

    /// <summary>Các giờ chưa tới nhưng đã có người đặt. Giờ đã qua hoặc ngoài giờ mở cửa không tính.</summary>
    public int[] BookedHours { get; init; } = [];

    /// <summary>Các giờ khách đang tìm, được viền đậm trên dải giờ.</summary>
    public int[] PickedHours { get; init; } = [];

    /// <summary>Ngày kế tiếp sân còn giờ trống; null khi đã tới giới hạn đặt trước.</summary>
    public DateOnly? NextFreeDate { get; init; }

    /// <summary>Ngày kế tiếp đó trống đủ mọi giờ khách đang tìm, nên được phép nêu khung giờ trên nút.</summary>
    public bool NextFreeDateFits { get; init; }

    public bool IsFull => FreeHours.Length == 0;

    /// <summary>Sân trống đủ mọi giờ khách đang tìm.</summary>
    public bool Fits => PickedHours.Length > 0 && PickedHours.All(FreeHours.Contains);

    /// <summary>Thứ tự gợi ý: trống đủ giờ đang tìm, trống một phần, còn giờ khác, hết giờ.</summary>
    public int Rank => IsFull ? 3 : Fits ? 0 : PickedHours.Any(FreeHours.Contains) ? 1 : 2;
}

public sealed record DayOptionViewModel(DateOnly Date, bool IsFull);

/// <summary>Thanh chọn ngày dùng chung cho trang cơ sở và trang chọn giờ.</summary>
public sealed record DayPickerViewModel(
    string Title,
    string? Hint,
    string Action,
    int CourtId,
    DateOnly PlayDate,
    int[] SelectedHours,
    IReadOnlyList<DayOptionViewModel> Days);

public sealed class CourtSlotViewModel
{
    public int StartHour { get; init; }

    public decimal Price { get; init; }

    public bool IsAvailable { get; init; }

    public bool IsPast { get; init; }

    public bool IsClosed { get; init; }

    /// <summary>Đơn của chính khách đang giữ giờ này, nếu có.</summary>
    public int? OwnBookingId { get; init; }

    public string StatusLabel { get; init; } = string.Empty;
}

public sealed class BookingReviewViewModel
{
    public CourtCardViewModel Court { get; init; } = new();

    public DateOnly PlayDate { get; init; }

    public IReadOnlyList<CourtSlotViewModel> Slots { get; init; } = [];

    public decimal Subtotal => Slots.Sum(slot => slot.Price);

    public decimal DiscountAmount { get; init; }

    public decimal TotalPrice => Subtotal - DiscountAmount;

    public string? VoucherCode { get; init; }

    public string? VoucherError { get; init; }

    public string ReturnUrl { get; init; } = string.Empty;
}

public sealed class AccountPrototypeViewModel
{
    /// <summary>Lịch khách đang đặt dở trước khi được mời đăng nhập, ví dụ "Sân VIP 1, 18:00 – 20:00, 13/12".</summary>
    public string? PendingBooking { get; init; }

    public string? ReturnUrl { get; init; }
}
