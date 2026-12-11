namespace SportsCourtBooking.Web.Models;

public sealed class CourtDetailsViewModel
{
    public CourtCardViewModel Court { get; init; } = new();

    public string Address { get; init; } = string.Empty;

    public DateOnly PlayDate { get; init; }

    /// <summary>Các sân đang hoạt động của cơ sở kèm giờ còn trống trong ngày.</summary>
    public IReadOnlyList<CourtAvailabilityViewModel> Courts { get; init; } = [];

    public IReadOnlyList<DayOptionViewModel> Days { get; init; } = [];

    public int[] SelectedHours { get; init; } = [];
}
