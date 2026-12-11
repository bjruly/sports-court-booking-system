using Microsoft.EntityFrameworkCore;
using SportsCourtBooking.Application.DTOs;
using SportsCourtBooking.Application.Interfaces;
using SportsCourtBooking.Domain.Enums;
using SportsCourtBooking.Infrastructure.Data;

namespace SportsCourtBooking.Infrastructure.Services;

public class CourtService : ICourtService
{
    private readonly AppDbContext _context;

    public CourtService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<CourtDto>> GetAllCourtsAsync(int? courtTypeId = null, bool onlyActive = false)
    {
        var query = _context.Courts.AsQueryable();

        if (courtTypeId.HasValue)
        {
            query = query.Where(c => c.CourtTypeId == courtTypeId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(c =>
                c.Status == CourtStatus.Active
                && (c.FacilityId == null || (c.Facility!.IsApproved && c.Facility.IsActive)));
        }

        return await query.OrderBy(c => c.Id).Select(c => new CourtDto
        {
            Id = c.Id,
            Name = c.Name,
            FacilityId = c.FacilityId,
            FacilityName = c.Facility != null ? c.Facility.Name : null,
            FacilityAddress = c.Facility != null ? c.Facility.Address : null,
            FacilityPhone = c.Facility != null ? c.Facility.PhoneNumber : null,
            FacilityOpenTime = c.Facility != null ? c.Facility.OpenTime : null,
            FacilityCloseTime = c.Facility != null ? c.Facility.CloseTime : null,
            CourtTypeId = c.CourtTypeId,
            CourtTypeName = c.CourtType != null ? c.CourtType.Name : string.Empty,
            Location = c.Location,
            District = c.District,
            Description = c.Description,
            ImageUrl = c.ImageUrl,
            PricePerHour = c.PricePerHour,
            PeakStartHour = c.PeakStartHour,
            PeakSurcharge = c.PeakSurcharge,
            Status = c.Status
        }).ToListAsync();
    }

    public async Task<CourtDto?> GetCourtByIdAsync(int id)
    {
        var c = await _context.Courts
            .Include(x => x.CourtType)
            .Include(x => x.Facility)
            .FirstOrDefaultAsync(x =>
                x.Id == id
                && (x.FacilityId == null || (x.Facility!.IsApproved && x.Facility.IsActive)));
        if (c == null) return null;

        return new CourtDto
        {
            Id = c.Id,
            Name = c.Name,
            FacilityId = c.FacilityId,
            FacilityName = c.Facility?.Name,
            FacilityAddress = c.Facility?.Address,
            FacilityPhone = c.Facility?.PhoneNumber,
            FacilityOpenTime = c.Facility?.OpenTime,
            FacilityCloseTime = c.Facility?.CloseTime,
            CourtTypeId = c.CourtTypeId,
            CourtTypeName = c.CourtType?.Name ?? string.Empty,
            Location = c.Location,
            District = c.District,
            Description = c.Description,
            ImageUrl = c.ImageUrl,
            PricePerHour = c.PricePerHour,
            PeakStartHour = c.PeakStartHour,
            PeakSurcharge = c.PeakSurcharge,
            Status = c.Status
        };
    }
}
