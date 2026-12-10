using Microsoft.EntityFrameworkCore;
using SportsCourtBooking.Application.DTOs;
using SportsCourtBooking.Domain.Entities;
using SportsCourtBooking.Domain.Enums;
using SportsCourtBooking.Infrastructure.Data;
using SportsCourtBooking.Infrastructure.Services;

namespace SportsCourtBooking.Tests;

public class FacilityServiceTests
{
    [Fact]
    public async Task ToggleLockFacilityAsync_KeepsEachCourtStatus()
    {
        await using var context = await CreateContextAsync(
            isApproved: true, CourtStatus.Active, CourtStatus.Maintenance, CourtStatus.Inactive);
        var service = new FacilityService(context);

        Assert.False((await service.ToggleLockFacilityAsync(1, "Kiểm tra")).IsActive);
        Assert.Empty(await new CourtService(context).GetAllCourtsAsync(onlyActive: true));
        Assert.True((await service.ToggleLockFacilityAsync(1, null)).IsActive);

        Assert.Equal(
            new[] { CourtStatus.Active, CourtStatus.Maintenance, CourtStatus.Inactive }, await StatusesAsync(context));
        Assert.Null((await context.Facilities.SingleAsync()).SuspensionReason);
    }

    [Fact]
    public async Task ApproveFacilityAsync_OpensNewCourtsButNotMaintenance()
    {
        await using var context = await CreateContextAsync(
            isApproved: false, CourtStatus.Inactive, CourtStatus.Maintenance);

        Assert.True((await new FacilityService(context).ApproveFacilityAsync(1)).Success);

        Assert.Equal(new[] { CourtStatus.Active, CourtStatus.Maintenance }, await StatusesAsync(context));
    }

    [Fact]
    public async Task ReApproval_KeepsCourtsTheOwnerClosed()
    {
        await using var context = await CreateContextAsync(
            isApproved: true, CourtStatus.Active, CourtStatus.Maintenance, CourtStatus.Inactive);

        var update = await new OwnerFacilityService(context).UpdateOwnerFacilityAsync(1, 3, new OwnerFacilityRequest
        {
            Name = "Tên mới",
            Address = "1 Đường A"
        });

        Assert.True(update.Success, update.Message);
        Assert.Empty(await new CourtService(context).GetAllCourtsAsync(onlyActive: true));
        Assert.True((await new FacilityService(context).ApproveFacilityAsync(1)).Success);
        Assert.Equal(
            new[] { CourtStatus.Active, CourtStatus.Maintenance, CourtStatus.Inactive }, await StatusesAsync(context));
    }

    [Fact]
    public async Task ApproveFacilityAsync_DoesNotUnlockOrInventCourts()
    {
        await using var context = await CreateContextAsync(isApproved: false);
        (await context.Facilities.SingleAsync()).IsActive = false;
        await context.SaveChangesAsync();

        Assert.True((await new FacilityService(context).ApproveFacilityAsync(1)).Success);

        Assert.False((await context.Facilities.SingleAsync()).IsActive);
        Assert.Empty(await context.Courts.ToListAsync());
    }

    [Fact]
    public async Task UpdateOwnerFacilityAsync_RejectsClosingBeforeOpening()
    {
        await using var context = await CreateContextAsync(isApproved: true, CourtStatus.Active);

        var result = await new OwnerFacilityService(context).UpdateOwnerFacilityAsync(1, 3, new OwnerFacilityRequest
        {
            Name = "Cơ sở A",
            Address = "1 Đường A",
            OpenTime = "20:00",
            CloseTime = "08:00"
        });

        Assert.False(result.Success);
        Assert.True((await context.Facilities.AsNoTracking().SingleAsync()).IsApproved);
    }

    [Fact]
    public async Task AdminIsNotifiedWhenAnOldFacilityNeedsReApproval()
    {
        await using var context = await CreateContextAsync(isApproved: false, CourtStatus.Active);
        var facility = await context.Facilities.SingleAsync();
        facility.CreatedAt = DateTime.UtcNow.AddMonths(-3);
        facility.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        var items = await new NotificationService(context).GetNotificationsAsync(1, UserRole.Admin);

        Assert.Equal("facility", Assert.Single(items).Type);
    }

    private static Task<CourtStatus[]> StatusesAsync(AppDbContext context)
        => context.Courts.AsNoTracking().OrderBy(court => court.Id).Select(court => court.Status).ToArrayAsync();

    private static async Task<AppDbContext> CreateContextAsync(bool isApproved, params CourtStatus[] statuses)
    {
        var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Users.Add(new User
        {
            Id = 3, FullName = "Chủ sân", Email = "owner@test.vn", PhoneNumber = "0900000000",
            PasswordHash = "x", Role = UserRole.CourtOwner, IsActive = true
        });
        context.CourtTypes.Add(new CourtType { Id = 1, Name = "Cầu lông" });
        context.Facilities.Add(new Facility
        {
            Id = 1, OwnerId = 3, Name = "Cơ sở A", Address = "1 Đường A", IsApproved = isApproved
        });
        context.Courts.AddRange(statuses.Select((status, index) => new Court
        {
            Id = index + 1, OwnerId = 3, FacilityId = 1, CourtTypeId = 1, Name = $"Sân {index + 1}", Status = status
        }));
        await context.SaveChangesAsync();
        return context;
    }
}
