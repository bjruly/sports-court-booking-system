using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsCourtBooking.Application.Common;
using SportsCourtBooking.Application.DTOs;
using SportsCourtBooking.Application.Interfaces;
using SportsCourtBooking.Application.Rules;
using SportsCourtBooking.Web.Extensions;
using SportsCourtBooking.Web.Models;
using SportsCourtBooking.Domain.Enums;

namespace SportsCourtBooking.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ICourtService _courtService;
    private readonly IBookingService _bookingService;
    private readonly IVoucherService _voucherService;

    public HomeController(
        ILogger<HomeController> logger,
        ICourtService courtService,
        IBookingService bookingService,
        IVoucherService voucherService)
    {
        _logger = logger;
        _courtService = courtService;
        _bookingService = bookingService;
        _voucherService = voucherService;
    }

    public async Task<IActionResult> Index(string? sport, string? area, DateOnly? date, decimal? minPrice, decimal? maxPrice, string? sortBy, int? startHour, int? endHour)
    {
    if (!ModelState.IsValid)
        {
        TempData["ErrorMessage"] =
            "Dữ liệu tìm kiếm không hợp lệ. Vui lòng chọn lại.";

        return RedirectToAction(nameof(Index));
        }

    if ((minPrice.HasValue && minPrice.Value < 0)
        || (maxPrice.HasValue && maxPrice.Value < 0))
        {
        TempData["ErrorMessage"] =
            "Giá tìm kiếm không được là số âm.";

        return RedirectToAction(nameof(Index));
       }

    if (minPrice.HasValue
        && maxPrice.HasValue
        && minPrice.Value > maxPrice.Value)
       {
        TempData["ErrorMessage"] =
            "Giá thấp nhất phải nhỏ hơn hoặc bằng giá cao nhất.";

        return RedirectToAction(nameof(Index));
       }

    var now = VietnamClock.Now;
    if (ExplainUnbookableDate(date, now) is { } dateFix)
    {
        TempData["ErrorMessage"] = dateFix.Message;
        return RedirectToAction(nameof(Index), new
        {
            sport, area, date = dateFix.Date.ToString("yyyy-MM-dd"), minPrice, maxPrice, sortBy, startHour, endHour
        });
    }

    var playDate = date ?? BookingRules.FirstBookableDate(now);

    TimeOnly? searchStartTime = null;
    TimeOnly? searchEndTime = null;

    if (startHour.HasValue != endHour.HasValue)
    {
    TempData["ErrorMessage"] =
        "Vui lòng chọn đủ giờ bắt đầu và giờ kết thúc.";

    return RedirectToAction(nameof(Index));
    }

    if (startHour.HasValue && endHour.HasValue)
    {
    if (startHour.Value < BookingRules.OpeningHour
        || startHour.Value >= BookingRules.ClosingHour
        || endHour.Value <= BookingRules.OpeningHour
        || endHour.Value > BookingRules.ClosingHour)
    {
        TempData["ErrorMessage"] =
            $"Vui lòng chọn giờ chơi trong khoảng {HourRange.Format(BookingRules.OpeningHour, BookingRules.ClosingHour)}.";

        return RedirectToAction(nameof(Index));
    }

    searchStartTime = new TimeOnly(startHour.Value, 0);
    searchEndTime = new TimeOnly(endHour.Value, 0);

    var timeError = BookingRules.ValidateTimeRange(
        playDate,
        searchStartTime.Value,
        searchEndTime.Value,
        now
    );

    if (timeError != null)
    {
        // Chỉ bỏ khung giờ sai, các bộ lọc khác giữ nguyên.
        TempData["ErrorMessage"] = timeError;

        return RedirectToAction(nameof(Index), new
        {
            sport, area, date = playDate.ToString("yyyy-MM-dd"), minPrice, maxPrice, sortBy
        });
    }
    }

    var allCourts = await LoadCourtCardsFromDbAsync(homeCatalogOnly: true);

    var courts = allCourts
        .Where(court =>
            string.IsNullOrWhiteSpace(sport)
            || court.Sport.Contains(
                sport,
                StringComparison.OrdinalIgnoreCase
            )
        )
        .Where(court =>
            string.IsNullOrWhiteSpace(area)
            || court.District.Contains(
                area,
                StringComparison.OrdinalIgnoreCase
            )
            || court.City.Contains(
                area,
                StringComparison.OrdinalIgnoreCase
            )
        );

    if (minPrice.HasValue)
       {
        courts = courts.Where(court =>
            court.StartingPrice >= minPrice.Value
        );
       }

    if (maxPrice.HasValue)
    {
        courts = courts.Where(court =>
            court.StartingPrice <= maxPrice.Value
        );
    }

    if (searchStartTime.HasValue && searchEndTime.HasValue)
    {
    var bookings = await _bookingService.GetBookingsByDateAsync(
        playDate
    );

    var busyCourtIds = bookings
        .Where(booking =>
            searchStartTime.Value < booking.EndTime
            && searchEndTime.Value > booking.StartTime
        )
        .Select(booking => booking.CourtId)
        .ToHashSet();

    // Một thẻ là cả cơ sở: chỉ ẩn khi mọi sân của cơ sở đều bận trong khung giờ đang tìm.
    courts = courts.Where(court =>
        court.OpeningHour <= startHour
        && court.ClosingHour >= endHour
        && court.CourtIds.Any(courtId => !busyCourtIds.Contains(courtId))
    );
    }

    var selectedSort = "default";

    if (sortBy == "price_asc")
    {
        courts = courts.OrderBy(court => court.StartingPrice);
        selectedSort = "price_asc";
    }
    else if (sortBy == "price_desc")
    {
        courts = courts.OrderByDescending(court => court.StartingPrice);
        selectedSort = "price_desc";
    }

    var viewModel = new CourtCatalogViewModel
    {
        Sport = sport,
        Area = area,
        PlayDate = playDate,
        StartHour = startHour,
        EndHour = endHour,
        SelectedHours = startHour.HasValue && endHour.HasValue
            ? Enumerable.Range(startHour.Value, endHour.Value - startHour.Value).ToArray()
            : [],
        Dashboard = await BuildDashboardAsync(),
        MinPrice = minPrice,
        MaxPrice = maxPrice,
        SortBy = selectedSort,
        Courts = courts.ToArray()
    };

    return View(viewModel);
    }

    public async Task<IActionResult> Schedule(int id, DateOnly? date, int[]? selectedHours)
    {
        if (RedirectToBookableDate(nameof(Schedule), id, date, selectedHours) is { } redirect)
        {
            return redirect;
        }

        var allCourts = await LoadCourtCardsFromDbAsync(homeCatalogOnly: false);
        var court = allCourts.SingleOrDefault(item => item.Id == id);
        if (court is null)
        {
            TempData["ErrorMessage"] = "Sân này đang bảo trì hoặc ngừng hoạt động. Vui lòng chọn sân khác.";
            return RedirectToAction(nameof(Index));
        }

        var playDate = date ?? BookingRules.FirstBookableDate(VietnamClock.Now, court.ClosingHour);
        var dateError = date is null && Request.Query.ContainsKey("date")
            ? $"Ngày chơi không hợp lệ. Đang hiển thị lịch ngày {playDate:dd/MM/yyyy}."
            : null;
        var schedule = await CreateScheduleFromDbAsync(
            court, playDate, FindSiblingCourts(allCourts, court), selectedHours, dateError);

        // Thông báo thành công/lỗi sau khi đặt sân (TempData) được _Layout hiển thị chung cho mọi trang.
        return View(schedule);
    }

    // Ngày đã qua hoặc quá xa: chuyển sang ngày gần nhất còn nhận đặt và báo cho khách.
    private RedirectToActionResult? RedirectToBookableDate(string action, int id, DateOnly? date, int[]? selectedHours)
    {
        if (ExplainUnbookableDate(date, VietnamClock.Now) is not { } dateFix)
        {
            return null;
        }

        TempData["ErrorMessage"] = dateFix.Message;
        return RedirectToAction(action, new
        {
            id,
            date = dateFix.Date.ToString("yyyy-MM-dd"),
            selectedHours
        });
    }

    private static (DateOnly Date, string Message)? ExplainUnbookableDate(DateOnly? date, DateTime now)
    {
        if (date is null)
        {
            return null;
        }

        if (date < DateOnly.FromDateTime(now))
        {
            var nearestDate = BookingRules.FirstBookableDate(now);
            return (nearestDate, $"Ngày {date:dd/MM/yyyy} đã qua. Đang hiển thị lịch ngày {nearestDate:dd/MM/yyyy}.");
        }

        return BookingRules.ValidateAdvanceLimit(date.Value, now) is { } limitError
            ? (BookingRules.LastBookableDate(now), $"{limitError} Đang hiển thị lịch ngày này.")
            : null;
    }

    [HttpGet]
    public async Task<IActionResult> CourtDetails(
        int id,
        DateOnly? date,
        int[]? selectedHours)
    {
        if (RedirectToBookableDate(nameof(CourtDetails), id, date, selectedHours) is { } redirect)
        {
            return redirect;
        }

        var dbCourt = await _courtService.GetCourtByIdAsync(id);
        if (dbCourt is null)
        {
            TempData["ErrorMessage"] = "Không tìm thấy sân này hoặc cơ sở đang tạm ngưng. Vui lòng chọn sân khác.";
            return RedirectToAction(nameof(Index));
        }

        var allCourts = await LoadCourtCardsFromDbAsync(homeCatalogOnly: false);
        var court = allCourts.SingleOrDefault(item => item.Id == id);
        if (court is null)
        {
            // Sân đang bảo trì hoặc ngừng hoạt động: mở sân khác của cùng cơ sở nếu còn.
            var sibling = allCourts.FirstOrDefault(item =>
                dbCourt.FacilityId.HasValue && item.FacilityId == dbCourt.FacilityId);
            if (sibling is null)
            {
                TempData["ErrorMessage"] = "Cơ sở này đang tạm ngưng hoặc bảo trì. Vui lòng chọn cơ sở khác.";
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = $"{dbCourt.Name} đang bảo trì hoặc tạm ngưng. Đây là các sân khác của cơ sở.";
            return RedirectToAction(nameof(CourtDetails), new
            {
                id = sibling.Id,
                date = date?.ToString("yyyy-MM-dd"),
                selectedHours
            });
        }

        var playDate = date ?? BookingRules.FirstBookableDate(VietnamClock.Now, court.ClosingHour);
        var hours = BookingRules.TryNormalizeHours(selectedHours, out var validHours, out _) ? validHours : [];
        var calendar = await LoadCalendarAsync(FindSiblingCourts(allCourts, court), playDate, VietnamClock.Now, hours);
        return View(new CourtDetailsViewModel
        {
            Court = court,
            Address = PickAddress(dbCourt, court),
            PlayDate = playDate,
            Courts = calendar.Courts,
            Days = calendar.Days,
            SelectedHours = hours
        });
    }

    private static string PickAddress(CourtDto dbCourt, CourtCardViewModel court)
        => !string.IsNullOrWhiteSpace(dbCourt.FacilityAddress) ? dbCourt.FacilityAddress
            : string.IsNullOrWhiteSpace(dbCourt.Location) || dbCourt.Location.StartsWith("Khu", StringComparison.OrdinalIgnoreCase)
                ? $"{court.District}, {court.City}"
                : dbCourt.Location;

    public async Task<IActionResult> Review(
        int id,
        DateOnly? date,
        int[]? selectedHours,
        string? voucherCode)
    {
        var allCourts = await LoadCourtCardsFromDbAsync(homeCatalogOnly: false);
        var court = allCourts.SingleOrDefault(item => item.Id == id);
        if (court is null)
        {
            TempData["ErrorMessage"] = "Sân này đang bảo trì hoặc ngừng hoạt động. Vui lòng chọn sân khác.";
            return RedirectToAction(nameof(Index));
        }

        var playDate = date ?? BookingRules.FirstBookableDate(VietnamClock.Now, court.ClosingHour);
        if (ExplainUnbookableDate(playDate, VietnamClock.Now) is not null)
        {
            // Schedule tự chuyển sang ngày còn nhận đặt và báo cho khách.
            return RedirectToAction(nameof(Schedule), new
            {
                id,
                date = playDate.ToString("yyyy-MM-dd"),
                selectedHours
            });
        }

        var hasValidHours = BookingRules.TryNormalizeHours(selectedHours, out var hours, out var hoursError);
        var schedule = await CreateScheduleFromDbAsync(
            court, playDate, FindSiblingCourts(allCourts, court), selectedHours, hoursError);
        var selectedSlots = hasValidHours
            ? schedule.Slots.Where(slot => hours.Contains(slot.StartHour)).ToArray()
            : Array.Empty<CourtSlotViewModel>();
        var areAvailable = hasValidHours
            && selectedSlots.Length == hours.Length
            && selectedSlots.All(slot => slot.IsAvailable);

        if (!areAvailable)
        {
            // schedule đã giữ các giờ còn trống và nêu rõ giờ nào không còn đặt được, nên không cần báo lỗi lần hai.
            TempData.Remove("ErrorMessage");
            return View("Schedule", schedule);
        }

        var returnUrl = Url.Action(nameof(Review), new
        {
            id,
            date = playDate.ToString("yyyy-MM-dd"),
            selectedHours = hours,
            voucherCode
        }) ?? Url.Action(nameof(Index))!;

        var voucher = string.IsNullOrWhiteSpace(voucherCode)
            ? null
            : await _voucherService.ValidateForCourtAsync(
                id, VietnamClock.Today, selectedSlots.Sum(slot => slot.Price), voucherCode);

        return View(new BookingReviewViewModel
        {
            Court = court,
            PlayDate = playDate,
            Slots = selectedSlots,
            ReturnUrl = returnUrl,
            VoucherCode = voucher?.Code,
            VoucherError = voucher is { Success: false } ? voucher.Message : null,
            DiscountAmount = voucher is { Success: true } ? voucher.DiscountAmount : 0m
        });
    }

    // Nếu phiên đăng nhập hết hạn lúc đang ở trang Review, sau khi đăng nhập lại trình duyệt sẽ quay về
    // địa chỉ này bằng GET. Chuyển về trang chủ kèm hướng dẫn thay vì báo lỗi 405.
    [HttpGet]
    public IActionResult ConfirmBooking()
    {
        TempData["ErrorMessage"] = "Vui lòng chọn lại sân và khung giờ để tiếp tục đặt sân.";
        return RedirectToAction(nameof(Index));
    }

    // Lưu đơn đặt sân thật vào PostgreSQL. Bắt buộc đăng nhập; người đặt luôn là người trong cookie đăng nhập.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmBooking(
        int id,
        DateOnly date,
        int[]? selectedHours,
        string? note,
        string? voucherCode)
    {
        // Kiểm tra phía server: gửi thẳng request (bỏ qua giao diện) cũng không thể đặt giờ sai quy tắc.
        if (!BookingRules.TryNormalizeHours(selectedHours, out var hours, out var hoursError))
        {
            TempData["ErrorMessage"] = hoursError;
            return RedirectToAction(nameof(Schedule), new { id, date = date.ToString("yyyy-MM-dd") });
        }

        var userId = User.GetUserId();
        if (userId is null)
        {
            return Challenge();
        }

        // TryNormalizeHours đã đảm bảo giờ nằm trong 06..21 nên hours[^1] + 1 tối đa là 22.
        var startTime = new TimeOnly(hours[0], 0);
        var endTime = new TimeOnly(hours[^1] + 1, 0);

        var result = await _bookingService.CreateBookingAsync(new CreateBookingRequest
        {
            UserId = userId.Value,
            CourtId = id,
            BookingDate = date,
            StartTime = startTime,
            EndTime = endTime,
            Note = note,
            VoucherCode = voucherCode
        });

        if (!result.Success)
        {
            // Bấm xác nhận hai lần hoặc tải lại trang: lần đầu đã giữ chỗ rồi, đưa khách tới đúng đơn đó.
            var ownBookings = await GetActiveBookingsAsync(userId.Value, date, date);
            if (ownBookings.FirstOrDefault(booking =>
                    booking.CourtId == id && booking.StartTime == startTime && booking.EndTime == endTime) is { } existing)
            {
                return RedirectToBooking(existing.Id, existing.Status);
            }

            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Review), new
            {
                id,
                date = date.ToString("yyyy-MM-dd"),
                selectedHours = hours,
                voucherCode
            });
        }

        return RedirectToBooking(result.Data!.Id, result.Data.Status);
    }

    // Đơn đang chờ thanh toán thì mở luôn trang thanh toán, vì thời gian giữ chỗ đã bắt đầu chạy.
    private RedirectToActionResult RedirectToBooking(int bookingId, BookingStatus status)
        => RedirectToAction(status == BookingStatus.Pending ? "Checkout" : "Details", "Booking", new { id = bookingId });

    // Các đơn còn giữ chỗ của khách trong khoảng ngày.
    private async Task<IReadOnlyList<BookingDto>> GetActiveBookingsAsync(int userId, DateOnly from, DateOnly to)
        => (await _bookingService.GetBookingsByUserAsync(userId, fromDate: from, toDate: to))
            .Where(booking => booking.Status is not (BookingStatus.Cancelled or BookingStatus.Expired))
            .ToArray();

    public async Task<IActionResult> Login(string? returnUrl)
    {
        var localUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View(new AccountPrototypeViewModel
        {
            ReturnUrl = localUrl,
            PendingBooking = await DescribePendingBookingAsync(localUrl)
        });
    }

    // Khách được mời đăng nhập giữa chừng: nhắc lại lịch đang đặt để yên tâm là không mất.
    private async Task<string?> DescribePendingBookingAsync(string? returnUrl)
    {
        var parts = returnUrl?.Split('?', 2);
        if (parts is not { Length: 2 }
            || !parts[0].StartsWith("/Home/Review/", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(parts[0].Split('/')[^1], out var courtId))
        {
            return null;
        }

        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(parts[1]);
        var requested = query["selectedHours"].Select(value => int.TryParse(value, out var hour) ? hour : -1);
        if (!DateOnly.TryParseExact(query["date"], "yyyy-MM-dd", out var date)
            || !BookingRules.TryNormalizeHours(requested, out var hours, out _)
            || await _courtService.GetCourtByIdAsync(courtId) is not { } court)
        {
            return null;
        }

        return $"{court.Name}, {HourRange.Format(hours)}, {date:dd/MM}";
    }

    public IActionResult Register(string? returnUrl)
    {
        return View(new AccountPrototypeViewModel
        {
            ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index))
        });
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task<HomeDashboardViewModel> BuildDashboardAsync()
    {
        var now = VietnamClock.Now;
        var courts = await _courtService.GetAllCourtsAsync(onlyActive: true);
        var dayBookings = await _bookingService.GetBookingsByDateAsync(
            HomeDashboardViewModel.PickAvailabilityDate(now));
        var userId = User.GetUserId();
        var myBookings = userId is null
            ? null
            : await _bookingService.GetBookingsByUserAsync(userId.Value);

        return HomeDashboardViewModel.Build(now, courts, dayBookings, myBookings);
    }

    // Chuyển đổi dữ liệu Sân từ PostgreSQL sang CourtCardViewModel của giao diện (chỉ lấy sân và cơ sở đã được duyệt và đang hoạt động)
    private async Task<IReadOnlyList<CourtCardViewModel>> LoadCourtCardsFromDbAsync(bool homeCatalogOnly = false)
    {
        var dbCourts = await _courtService.GetAllCourtsAsync(onlyActive: true);

        if (homeCatalogOnly)
        {
            // Mỗi Cơ sở thể thao đại diện cho 1 tấm thẻ trên trang chủ
            var facilityGroups = dbCourts
                .GroupBy(c => c.FacilityId.HasValue ? $"fac_{c.FacilityId.Value}" : $"type_{c.CourtTypeId}_{c.District}")
                .ToList();

            var cards = new List<CourtCardViewModel>();

            foreach (var group in facilityGroups)
            {
                var groupList = group.OrderBy(c => c.Id).ToList();
                var primaryCourt = groupList.First();

                var district = string.IsNullOrWhiteSpace(primaryCourt.District) ? "TP. Hồ Chí Minh" : primaryCourt.District;
                var facilityName = !string.IsNullOrWhiteSpace(primaryCourt.FacilityName)
                    ? primaryCourt.FacilityName
                    : primaryCourt.Location;

                var (openingHour, closingHour) = BookingRules.GetBookableHours(
                    primaryCourt.FacilityOpenTime, primaryCourt.FacilityCloseTime);

                var courtNamesSummary = string.Join(", ", groupList.Select(c =>
                {
                    var name = c.Name;
                    var parenIdx = name.IndexOf('(');
                    return parenIdx > 0 ? name[..parenIdx].Trim() : name;
                }));

                cards.Add(new CourtCardViewModel
                {
                    Id = primaryCourt.Id,
                    FacilityName = facilityName,
                    CourtName = primaryCourt.Name,
                    Sport = string.IsNullOrWhiteSpace(primaryCourt.CourtTypeName) ? "Cầu lông" : primaryCourt.CourtTypeName,
                    District = district,
                    City = "TP. Hồ Chí Minh",
                    OpeningHour = openingHour,
                    ClosingHour = closingHour,
                    StartingPrice = groupList.Min(c => c.PricePerHour),
                    PeakStartHour = primaryCourt.PeakStartHour,
                    PeakSurcharge = primaryCourt.PeakSurcharge,
                    Description = primaryCourt.Description ?? "Không gian thoáng, sân đạt chuẩn thi đấu.",
                    VisualClass = $"court-visual--{CourtArt.Kind(primaryCourt.CourtTypeName ?? string.Empty)}",
                    CourtIds = groupList.Select(c => c.Id).ToArray(),
                    CourtCount = groupList.Count,
                    CourtNamesSummary = courtNamesSummary
                });
            }

            return cards;
        }

        return dbCourts.Select(c =>
        {
            var district = string.IsNullOrWhiteSpace(c.District) ? "TP. Hồ Chí Minh" : c.District;
            var facilityName = !string.IsNullOrWhiteSpace(c.FacilityName) ? c.FacilityName : c.Location;
            var (openingHour, closingHour) = BookingRules.GetBookableHours(c.FacilityOpenTime, c.FacilityCloseTime);

            return new CourtCardViewModel
            {
                Id = c.Id,
                FacilityId = c.FacilityId,
                FacilityName = facilityName,
                CourtName = c.Name,
                Sport = string.IsNullOrWhiteSpace(c.CourtTypeName) ? "Cầu lông" : c.CourtTypeName,
                District = district,
                City = "TP. Hồ Chí Minh",
                OpeningHour = openingHour,
                ClosingHour = closingHour,
                StartingPrice = c.PricePerHour,
                PeakStartHour = c.PeakStartHour,
                PeakSurcharge = c.PeakSurcharge,
                Phone = c.FacilityPhone,
                Description = c.Description ?? "Không gian thoáng, sân đạt chuẩn thi đấu.",
                VisualClass = $"court-visual--{CourtArt.Kind(c.CourtTypeName ?? string.Empty)}",
                CourtIds = [c.Id],
                CourtCount = 1,
                CourtNamesSummary = c.Name
            };
        }).ToArray();
    }

    // Các sân khách có thể chuyển qua lại: cùng cơ sở. Sân chưa gán cơ sở thì gom theo môn và quận như trang chủ.
    private static IReadOnlyList<CourtCardViewModel> FindSiblingCourts(
        IEnumerable<CourtCardViewModel> courts,
        CourtCardViewModel court)
        => courts
            .Where(item => court.FacilityId.HasValue
                ? item.FacilityId == court.FacilityId
                : !item.FacilityId.HasValue && item.Sport == court.Sport && item.District == court.District)
            .OrderBy(item => item.Id)
            .ToArray();

    // Giờ này đã nằm trong đơn đặt nào của sân trong database chưa?
    private static bool IsBooked(IEnumerable<BookedSlotDto> booked, int courtId, DateOnly date, int hour)
        => booked.Any(slot =>
            slot.CourtId == courtId
            && slot.BookingDate == date
            && new TimeOnly(hour, 0) < slot.EndTime
            && new TimeOnly(hour + 1, 0) > slot.StartTime);

    private sealed record FacilityCalendar(
        IReadOnlyList<CourtAvailabilityViewModel> Courts,
        IReadOnlyList<DayOptionViewModel> Days,
        IReadOnlyList<BookedSlotDto> Booked);

    // Giờ trống của mọi sân trong cơ sở, cho ngày đang xem và cả dải 7 ngày để biết ngày nào đã kín.
    private async Task<FacilityCalendar> LoadCalendarAsync(
        IReadOnlyList<CourtCardViewModel> courts,
        DateOnly playDate,
        DateTime now,
        int[] pickedHours)
    {
        // Dải ngày bắt đầu từ hôm nay; ngày xa hơn thì dời dải để ngày đang xem luôn nằm trong đó.
        const int daysShown = 7;
        var today = DateOnly.FromDateTime(now);
        var firstDay = playDate < today.AddDays(daysShown) ? today : playDate.AddDays(-3);
        var latestFirstDay = BookingRules.LastBookableDate(now).AddDays(1 - daysShown);
        firstDay = firstDay > latestFirstDay ? latestFirstDay : firstDay;
        var days = Enumerable.Range(0, daysShown).Select(offset => firstDay.AddDays(offset)).ToArray();
        var lastDate = BookingRules.LastBookableDate(now);
        var booked = await _bookingService.GetBookedSlotsAsync(
            courts.Select(court => court.Id).ToArray(), days[0], lastDate);

        int[] FreeHours(CourtCardViewModel court, DateOnly date)
            => Enumerable.Range(court.OpeningHour, court.ClosingHour - court.OpeningHour)
                .Where(hour => !BookingRules.IsSlotInPast(date, hour, now) && !IsBooked(booked, court.Id, date, hour))
                .ToArray();

        // Ngày kế tiếp trống đủ giờ đang tìm; không có thì ngày kế tiếp còn bất kỳ giờ nào.
        (DateOnly? Date, bool Fits) NextFreeDate(CourtCardViewModel court)
        {
            DateOnly? anyFreeDate = null;
            for (var day = playDate.AddDays(1); day <= lastDate; day = day.AddDays(1))
            {
                var freeHours = FreeHours(court, day);
                if (pickedHours.Length > 0 && pickedHours.All(freeHours.Contains))
                {
                    return (day, true);
                }

                anyFreeDate ??= freeHours.Length > 0 ? day : null;
            }

            return (anyFreeDate, false);
        }

        return new FacilityCalendar(
            courts.Select(court =>
            {
                var (nextFreeDate, fits) = NextFreeDate(court);
                return new CourtAvailabilityViewModel
                {
                    Court = court,
                    FreeHours = FreeHours(court, playDate),
                    BookedHours = Enumerable.Range(court.OpeningHour, court.ClosingHour - court.OpeningHour)
                        .Where(hour => !BookingRules.IsSlotInPast(playDate, hour, now) && IsBooked(booked, court.Id, playDate, hour))
                        .ToArray(),
                    PickedHours = pickedHours,
                    NextFreeDate = nextFreeDate,
                    NextFreeDateFits = fits
                };
            }).ToArray(),
            days.Select(day => new DayOptionViewModel(day, courts.All(court => FreeHours(court, day).Length == 0))).ToArray(),
            booked);
    }

    // Kiểm tra lịch đặt sân thật từ bảng Bookings cho từng khung giờ (06:00 -> 22:00).
    // Khung giờ đã trôi qua (theo giờ Việt Nam) cũng không cho chọn.
    private async Task<CourtScheduleViewModel> CreateScheduleFromDbAsync(
        CourtCardViewModel court,
        DateOnly playDate,
        IReadOnlyList<CourtCardViewModel> siblingCourts,
        int[]? requestedHours,
        string? errorMessage)
    {
        var now = VietnamClock.Now;
        var hours = BookingRules.TryNormalizeHours(requestedHours, out var validHours, out _) ? validHours : [];
        var calendar = await LoadCalendarAsync(siblingCourts, playDate, now, hours);

        var ownBookings = User.GetUserId() is { } userId
            ? (await GetActiveBookingsAsync(userId, playDate, playDate)).Where(booking => booking.CourtId == court.Id).ToArray()
            : [];

        var slots = Enumerable.Range(BookingRules.OpeningHour, BookingRules.ClosingHour - BookingRules.OpeningHour)
            .Select(hour =>
            {
                var isClosed = hour < court.OpeningHour || hour >= court.ClosingHour;
                var isBookedInDb = IsBooked(calendar.Booked, court.Id, playDate, hour);
                var isPast = BookingRules.IsSlotInPast(playDate, hour, now);
                var ownBooking = ownBookings.FirstOrDefault(booking =>
                    new TimeOnly(hour, 0) >= booking.StartTime && new TimeOnly(hour, 0) < booking.EndTime);

                return new CourtSlotViewModel
                {
                    StartHour = hour,
                    // Cùng công thức giá với BookingService nên giá hiển thị luôn khớp giá lưu trong database
                    Price = court.PriceAt(hour),
                    IsAvailable = !isClosed && !isBookedInDb && !isPast,
                    IsClosed = isClosed,
                    IsPast = isPast && !isBookedInDb,
                    OwnBookingId = ownBooking?.Id,
                    StatusLabel = isClosed ? "Ngoài giờ mở cửa" : ownBooking is not null ? "Lịch của bạn" : isBookedInDb ? "Đã có người đặt" : isPast ? "Đã qua" : "Còn trống"
                };
            })
            .ToArray();

        var restored = SlotSelectionRules.Restore(
            requestedHours,
            bookedHours: slots.Where(slot => !slot.IsAvailable && !slot.IsPast).Select(slot => slot.StartHour).ToArray(),
            pastHours: slots.Where(slot => slot.IsPast).Select(slot => slot.StartHour).ToArray(),
            closedHours: slots.Where(slot => slot.IsClosed).Select(slot => slot.StartHour).ToArray(),
            ownHours: slots.Where(slot => slot.OwnBookingId is not null).Select(slot => slot.StartHour).ToArray());
        // Ngày đã kín có thông báo riêng ở giữa trang, không nhắc lại từng giờ.
        var hasFreeSlot = slots.Any(slot => slot.IsAvailable);
        var messages = new[] { errorMessage, hasFreeSlot ? restored.Message : null }.Where(message => message is not null);

        return new CourtScheduleViewModel
        {
            Court = court,
            PlayDate = playDate,
            Slots = slots,
            Courts = calendar.Courts,
            Days = calendar.Days,
            SelectedHours = restored.Hours,
            RequestedHours = hours,
            ErrorMessage = string.Join(" ", messages)
        };
    }
}
