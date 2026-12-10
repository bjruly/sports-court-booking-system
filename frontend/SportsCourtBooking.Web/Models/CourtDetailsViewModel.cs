using SportsCourtBooking.Application.DTOs;

namespace SportsCourtBooking.Web.Models;

public class CourtDetailsViewModel
{
    public CourtDto Court { get; set; } = new();

    public DateOnly PlayDate { get; set; }

    public IReadOnlyList<CourtDto> AvailableCourts { get; set; } = Array.Empty<CourtDto>();

    public int[] SelectedHours { get; set; } = [];
}