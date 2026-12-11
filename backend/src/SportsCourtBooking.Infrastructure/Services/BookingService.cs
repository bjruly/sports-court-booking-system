using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsCourtBooking.Application.Common;
using SportsCourtBooking.Application.DTOs;
using SportsCourtBooking.Application.Interfaces;
using SportsCourtBooking.Application.Rules;
using SportsCourtBooking.Domain.Entities;
using SportsCourtBooking.Domain.Enums;
using SportsCourtBooking.Infrastructure.Data;
using Npgsql;
using System.Text.RegularExpressions;

namespace SportsCourtBooking.Infrastructure.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _context;
    private readonly ILogger<BookingService> _logger;
    private readonly PendingBookingExpirationService _expirationService;

    public BookingService(
        AppDbContext context,
        ILogger<BookingService> logger,
        PendingBookingExpirationService expirationService)
    {
        _context = context;
        _logger = logger;
        _expirationService = expirationService;
    }

    public async Task<List<BookingDto>> GetBookingsByDateAsync(DateOnly date, int? courtId = null, bool includeInactive = false)
    {
        await _expirationService.ExpireOverdueAsync();

        var query = _context.Bookings.Where(b => b.BookingDate == date);

        if (!includeInactive)
        {
            // Đơn đã hủy hoặc hết hạn không còn giữ khung giờ nên không được hiện là "đã đặt".
            query = query.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Expired);
        }

        if (courtId.HasValue)
        {
            query = query.Where(b => b.CourtId == courtId.Value);
        }

        return await query.OrderBy(b => b.StartTime).Select(b => new BookingDto
        {
            Id = b.Id,
            UserId = b.UserId,
            CustomerName = b.User != null ? b.User.FullName : b.GuestName ?? string.Empty,
            CustomerPhone = b.User != null ? b.User.PhoneNumber : b.GuestPhone ?? string.Empty,
            CourtId = b.CourtId,
            CourtName = b.Court != null ? b.Court.Name : string.Empty,
            BookingDate = b.BookingDate,
            StartTime = b.StartTime,
            EndTime = b.EndTime,
            TotalPrice = b.TotalPrice,
            Status = b.Status,
            CheckInAt = b.CheckInAt,
            VoucherCode = b.VoucherCode,
            DiscountAmount = b.DiscountAmount,
            PaymentStatus = b.Payment != null ? (PaymentStatus?)b.Payment.Status : null,
            RefundStatus = b.Payment != null && b.Payment.Refund != null
                ? b.Payment.Refund.Status
                : null,
            IsPaid = b.Payment != null
                && (b.Payment.Status == PaymentStatus.Paid
                    || b.Payment.Status == PaymentStatus.DemoPaid)
        }).ToListAsync();
    }

    public async Task<List<BookedSlotDto>> GetBookedSlotsAsync(
        IReadOnlyCollection<int> courtIds,
        DateOnly from,
        DateOnly to)
    {
        await _expirationService.ExpireOverdueAsync();

        return await _context.Bookings
            .AsNoTracking()
            .Where(b => courtIds.Contains(b.CourtId)
                && b.BookingDate >= from
                && b.BookingDate <= to
                && b.Status != BookingStatus.Cancelled
                && b.Status != BookingStatus.Expired)
            .Select(b => new BookedSlotDto(b.CourtId, b.BookingDate, b.StartTime, b.EndTime))
            .ToListAsync();
    }

    public async Task<List<BookingDto>> GetOwnerBookingsAsync(
        int ownerId,
        DateOnly? date = null,
        int? courtId = null,
        BookingStatus? status = null)
    {
        await _expirationService.ExpireOverdueAsync();

        var query = _context.Bookings
            .AsNoTracking()
            .Where(booking => booking.Court!.OwnerId == ownerId);

        if (date.HasValue)
        {
            query = query.Where(booking => booking.BookingDate == date.Value);
        }

        if (courtId.HasValue)
        {
            query = query.Where(booking => booking.CourtId == courtId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(booking => booking.Status == status.Value);
        }

        return await query
            .OrderByDescending(booking => booking.BookingDate)
            .ThenBy(booking => booking.StartTime)
            .Select(booking => new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                CustomerName = booking.User != null ? booking.User.FullName : booking.GuestName ?? string.Empty,
                CustomerPhone = booking.User != null ? booking.User.PhoneNumber : booking.GuestPhone ?? string.Empty,
                CourtId = booking.CourtId,
                CourtName = booking.Court != null ? booking.Court.Name : string.Empty,
                BookingDate = booking.BookingDate,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                CheckInAt = booking.CheckInAt,
                VoucherCode = booking.VoucherCode,
                DiscountAmount = booking.DiscountAmount,
                PaymentStatus = booking.Payment != null ? (PaymentStatus?)booking.Payment.Status : null,
                RefundStatus = booking.Payment != null && booking.Payment.Refund != null
                    ? booking.Payment.Refund.Status
                    : null,
                PaysAtVenue = booking.Status == BookingStatus.Confirmed
                    && booking.Payment != null
                    && booking.Payment.Status == PaymentStatus.Unpaid
                    && booking.Payment.PaymentMethod == nameof(PaymentMethodType.CashAtVenue),
                IsPaid = booking.Payment != null
                    && (booking.Payment.Status == PaymentStatus.Paid
                        || booking.Payment.Status == PaymentStatus.DemoPaid)
            })
            .ToListAsync();
    }

    public async Task<List<BookingDto>> GetOwnerBookingsForCalendarAsync(
        int ownerId,
        DateOnly startDate,
        DateOnly endDate,
        int? courtId = null)
    {
        await _expirationService.ExpireOverdueAsync();

        var query = _context.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.Court!.OwnerId == ownerId &&
                booking.BookingDate >= startDate &&
                booking.BookingDate <= endDate);

        if (courtId.HasValue)
        {
            query = query.Where(booking => booking.CourtId == courtId.Value);
        }

        return await query
            .OrderBy(booking => booking.BookingDate)
            .ThenBy(booking => booking.StartTime)
            .Select(booking => new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                CustomerName = booking.User != null ? booking.User.FullName : booking.GuestName ?? string.Empty,
                CustomerPhone = booking.User != null ? booking.User.PhoneNumber : booking.GuestPhone ?? string.Empty,
                CourtId = booking.CourtId,
                CourtName = booking.Court != null ? booking.Court.Name : string.Empty,
                BookingDate = booking.BookingDate,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                CheckInAt = booking.CheckInAt,
                VoucherCode = booking.VoucherCode,
                DiscountAmount = booking.DiscountAmount,
                PaymentStatus = booking.Payment != null ? (PaymentStatus?)booking.Payment.Status : null,
                PaysAtVenue = booking.Status == BookingStatus.Confirmed
                    && booking.Payment != null
                    && booking.Payment.Status == PaymentStatus.Unpaid
                    && booking.Payment.PaymentMethod == nameof(PaymentMethodType.CashAtVenue),
                IsPaid = booking.Payment != null
                    && (booking.Payment.Status == PaymentStatus.Paid
                        || booking.Payment.Status == PaymentStatus.DemoPaid)
            })
            .ToListAsync();
    }

    public async Task<List<BookingDto>> GetBookingsByUserAsync(
        int userId,
        BookingStatus? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        await _expirationService.ExpireOverdueAsync();

        var query = _context.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(b => b.BookingDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(b => b.BookingDate <= toDate.Value);
        }

        return await query
            .OrderByDescending(b => b.BookingDate)
            .ThenBy(b => b.StartTime)
            .Select(b => new BookingDto
            {
                Id = b.Id,
                UserId = b.UserId,
                CustomerName = b.User != null ? b.User.FullName : b.GuestName ?? string.Empty,
                CustomerPhone = b.User != null ? b.User.PhoneNumber : b.GuestPhone ?? string.Empty,
                CourtId = b.CourtId,
                CourtName = b.Court != null ? b.Court.Name : string.Empty,
                BookingDate = b.BookingDate,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                TotalPrice = b.TotalPrice,
                Status = b.Status,
                CheckInAt = b.CheckInAt,
                VoucherCode = b.VoucherCode,
                DiscountAmount = b.DiscountAmount
            })
            .ToListAsync();
    }

    public async Task<bool> IsTimeSlotAvailableAsync(int courtId, DateOnly date, TimeOnly startTime, TimeOnly endTime)
    {
        await _expirationService.ExpireOverdueAsync();
        return await IsTimeSlotAvailableCoreAsync(courtId, date, startTime, endTime);
    }

    public Task<(bool Success, string Message, BookingDto? Data)> CreateBookingAsync(CreateBookingRequest request)
        => CreateBookingCoreAsync(
            request.UserId,
            ownerId: null,
            request.CourtId,
            request.BookingDate,
            request.StartTime,
            request.EndTime,
            request.Note,
            guestName: null,
            guestPhone: null,
            BookingStatus.Pending,
            request.VoucherCode);

    public Task<(bool Success, string Message, BookingDto? Data)> CreateOwnerWalkInBookingAsync(
        int ownerId,
        OwnerWalkInBookingRequest request)
    {
        var guestName = request.GuestName?.Trim();
        if (string.IsNullOrWhiteSpace(guestName) || guestName.Length > 100)
        {
            return Task.FromResult<(bool Success, string Message, BookingDto? Data)>(
                (false, "Tên khách phải từ 1 đến 100 ký tự.", null));
        }

        var guestPhone = request.GuestPhone?.Trim();
        if (string.IsNullOrWhiteSpace(guestPhone)
            || guestPhone.Length > 20
            || !Regex.IsMatch(guestPhone, @"^(0|\+84)\d{9}$"))
        {
            return Task.FromResult<(bool Success, string Message, BookingDto? Data)>(
                (false, "Số điện thoại khách không hợp lệ (ví dụ 0901234567).", null));
        }

        return CreateBookingCoreAsync(
            userId: null,
            ownerId,
            request.CourtId,
            request.BookingDate,
            request.StartTime,
            request.EndTime,
            request.Note,
            guestName,
            guestPhone,
            BookingStatus.Confirmed);
    }

    private async Task<(bool Success, string Message, BookingDto? Data)> CreateBookingCoreAsync(
        int? userId,
        int? ownerId,
        int courtId,
        DateOnly bookingDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string? note,
        string? guestName,
        string? guestPhone,
        BookingStatus status,
        string? voucherCode = null)
    {
        var now = VietnamClock.Now;
        var rangeError = BookingRules.ValidateTimeRange(bookingDate, startTime, endTime, now);
        if (rangeError is null && !ownerId.HasValue)
        {
            rangeError = BookingRules.ValidateAdvanceLimit(bookingDate, now);
        }

        if (rangeError != null)
            return (false, rangeError, null);

        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > BookingRules.MaxNoteLength })
            return (false, $"Ghi chú tối đa {BookingRules.MaxNoteLength} ký tự.", null);

        if (userId.HasValue && !await _context.Users.AnyAsync(user => user.Id == userId.Value && user.IsActive))
        {
            return (false, "Tài khoản không hợp lệ hoặc đã bị khóa. Vui lòng đăng nhập lại.", null);
        }

        try
        {
            await _expirationService.ExpireOverdueAsync();
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var courtQuery = _context.Courts
                .Include(court => court.Facility)
                .Where(court => court.Id == courtId);
            if (ownerId.HasValue)
            {
                courtQuery = courtQuery.Where(court => court.OwnerId == ownerId.Value);
            }

            var court = await courtQuery.SingleOrDefaultAsync();
            if (court == null || court.Status != CourtStatus.Active)
            {
                return (false, "Sân không tồn tại, không thuộc quyền quản lý của bạn hoặc đang tạm ngưng hoạt động.", null);
            }

            if (court.FacilityId.HasValue
                && (court.Facility is null || !court.Facility.IsApproved || !court.Facility.IsActive))
            {
                return (false, "Cơ sở của sân chưa được Admin phê duyệt hoặc đang tạm khóa.", null);
            }

            var (openingHour, closingHour) = BookingRules.GetBookableHours(
                court.Facility?.OpenTime, court.Facility?.CloseTime);
            if (startTime.Hour < openingHour || endTime.Hour > closingHour)
            {
                return (false, $"Cơ sở này chỉ nhận đặt từ {openingHour:00}:00 đến {closingHour:00}:00.", null);
            }

            // 2. Chống đặt trùng khi nhiều người bấm cùng lúc: khóa theo (sân, ngày) trong suốt transaction.
            //    Người đến sau sẽ đợi đến khi người trước commit xong rồi mới kiểm tra lại khung giờ.
            if (_context.Database.IsNpgsql())
            {
                // Chờ tối đa 10 giây để lấy khóa; quá hạn sẽ ném lỗi và được bắt ở khối catch bên dưới.
                await _context.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '10s'");
                var lockKey = $"booking:{court.Id}:{bookingDate:yyyyMMdd}";
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtext({lockKey}))");
            }

            var isAvailable = await IsTimeSlotAvailableCoreAsync(courtId, bookingDate, startTime, endTime);
            if (!isAvailable)
                return (false, "Khung giờ này đã có người đặt. Vui lòng chọn khung giờ khác!", null);

            // 3. Giá = tổng giá từng khung giờ (đã gồm phụ thu giờ cao điểm), cùng công thức với giao diện
            var subtotal = BookingRules.CalculateTotalPrice(
                court.PricePerHour, startTime, endTime, court.PeakStartHour, court.PeakSurcharge);
            Voucher? voucher = null;
            var discountAmount = 0m;
            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var voucherResult = await GetVoucherForBookingAsync(
                    court.OwnerId, voucherCode, VietnamClock.Today, subtotal);
                if (voucherResult.Error is not null)
                {
                    return (false, voucherResult.Error, null);
                }

                voucher = voucherResult.Voucher;
                discountAmount = voucherResult.DiscountAmount;
            }

            var createdAt = DateTime.UtcNow;
            var booking = new Booking
            {
                UserId = userId,
                GuestName = guestName,
                GuestPhone = guestPhone,
                CourtId = courtId,
                BookingDate = bookingDate,
                StartTime = startTime,
                EndTime = endTime,
                TotalPrice = subtotal - discountAmount,
                VoucherId = voucher?.Id,
                VoucherCode = voucher?.Code,
                DiscountAmount = discountAmount,
                Note = note,
                Status = status,
                CreatedAt = createdAt,
                ExpiresAt = status == BookingStatus.Pending
                    ? createdAt.AddMinutes(Booking.PendingExpirationMinutes)
                    : null
            };

            if (userId.HasValue)
            {
                booking.Payment = new Payment
                {
                    Amount = booking.TotalPrice,
                    PaymentMethod = "Demo",
                    Status = PaymentStatus.Unpaid,
                    CreatedAt = createdAt
                };
            }
            else if (ownerId.HasValue && status == BookingStatus.Confirmed)
            {
                // An owner-created walk-in booking represents a guest who has paid at the venue.
                booking.Payment = new Payment
                {
                    Amount = booking.TotalPrice,
                    PaymentMethod = PaymentMethodType.CashAtVenue.ToString(),
                    Status = PaymentStatus.Paid,
                    PaidAt = createdAt,
                    CreatedAt = createdAt
                };
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            if (ownerId.HasValue)
            {
                _context.RecordActivity(UserRole.CourtOwner, ownerId.Value, "Tạo đơn đặt hộ", BookingTarget(booking));
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            var message = status == BookingStatus.Confirmed
                ? "Đã tạo và xác nhận đơn đặt sân."
                : "Đã tạo đơn đặt sân. Vui lòng truy cập chi tiết đơn để tiến hành thanh toán trong thời hạn giữ chỗ.";

            return (true, message, new BookingDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                CustomerName = guestName ?? string.Empty,
                CustomerPhone = guestPhone ?? string.Empty,
                CourtId = booking.CourtId,
                CourtName = court.Name,
                BookingDate = booking.BookingDate,
                StartTime = booking.StartTime,
                EndTime = booking.EndTime,
                TotalPrice = booking.TotalPrice,
                Status = booking.Status,
                VoucherCode = booking.VoucherCode,
                DiscountAmount = booking.DiscountAmount
            });
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ExclusionViolation })
        {
            _logger.LogInformation(
                ex,
                "Booking bị từ chối do trùng khung giờ ở sân {CourtId} ngày {Date}",
                courtId,
                bookingDate);
            return (false, "Khung giờ này đã có người đặt. Vui lòng chọn khung giờ khác!", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không thể tạo booking cho sân {CourtId} ngày {Date}", courtId, bookingDate);
            return (false, "Hệ thống đang bận hoặc gặp lỗi khi lưu đơn đặt sân. Vui lòng thử lại.", null);
        }
    }

    private async Task<(Voucher? Voucher, decimal DiscountAmount, string? Error)> GetVoucherForBookingAsync(
        int ownerId,
        string code,
        DateOnly bookingDate,
        decimal subtotal)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var voucherId = await _context.Vouchers
            .Where(voucher => voucher.OwnerId == ownerId && voucher.Code == normalizedCode)
            .Select(voucher => (int?)voucher.Id)
            .SingleOrDefaultAsync();
        if (!voucherId.HasValue)
        {
            return (null, 0m, "Mã giảm giá không tồn tại hoặc không áp dụng cho sân này.");
        }

        if (_context.Database.IsNpgsql())
        {
            var lockKey = $"voucher:{voucherId.Value}";
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtext({lockKey}))");
        }

        var voucher = await _context.Vouchers.SingleOrDefaultAsync(item => item.Id == voucherId.Value);
        if (voucher is null || voucher.OwnerId != ownerId || voucher.Code != normalizedCode)
        {
            return (null, 0m, "Mã giảm giá đã thay đổi. Vui lòng kiểm tra lại mã.");
        }

        var now = DateTime.UtcNow;
        var usedCount = await _context.Bookings.CountAsync(booking =>
            booking.VoucherId == voucher.Id
            && booking.Status != BookingStatus.Cancelled
            && booking.Status != BookingStatus.Expired
            && (booking.Status != BookingStatus.Pending
                || !booking.ExpiresAt.HasValue
                || booking.ExpiresAt.Value > now));
        var validationError = VoucherRules.ValidateApplication(voucher, bookingDate, usedCount);
        if (validationError is not null)
        {
            return (null, 0m, validationError);
        }

        return (voucher, VoucherRules.CalculateDiscount(subtotal, voucher), null);
    }

    private async Task<bool> IsTimeSlotAvailableCoreAsync(int courtId, DateOnly date, TimeOnly startTime, TimeOnly endTime)
    {
        var isOverlapping = await _context.Bookings.AnyAsync(booking =>
            booking.CourtId == courtId &&
            booking.BookingDate == date &&
            (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed) &&
            startTime < booking.EndTime &&
            endTime > booking.StartTime);

        return !isOverlapping;
    }

    public Task<(bool Success, string Message)> ConfirmBookingAsync(int bookingId, int actorUserId)
        => ConfirmBookingScopedAsync(bookingId, actorUserId, null);

    public Task<(bool Success, string Message)> ConfirmOwnerBookingAsync(int bookingId, int ownerId, int actorUserId)
        => ConfirmBookingScopedAsync(bookingId, actorUserId, ownerId);

    public async Task<(bool Success, string Message)> CheckInOwnerBookingAsync(
        int bookingId,
        int ownerId,
        int actorUserId)
    {
        await _expirationService.ExpireOverdueAsync();

        var bookingScope = GetBookingScope(bookingId, ownerId);
        var now = DateTime.UtcNow;
        var today = VietnamClock.Today;
        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;
        bool collectsCash;

        if (transaction is null)
        {
            var booking = await bookingScope.SingleOrDefaultAsync();
            if (booking is null)
            {
                return (false, "Không tìm thấy đơn đặt sân thuộc sân của bạn.");
            }

            await _context.Entry(booking).Reference(item => item.Payment).LoadAsync();
            collectsCash = PaymentStatusRules.PaysAtVenue(
                booking.Status, booking.Payment?.Status, booking.Payment?.PaymentMethod);
            if (!collectsCash && !PaymentStatusRules.IsPaid(booking.Payment?.Status))
            {
                return (false, "Chỉ có thể check-in booking đã thanh toán.");
            }

            var failureMessage = GetCheckInFailureMessage(booking.Status, booking.BookingDate, booking.CheckInAt, today);
            if (failureMessage is not null)
            {
                return (false, failureMessage);
            }

            if (collectsCash)
            {
                booking.Payment!.Status = PaymentStatus.Paid;
                booking.Payment.PaidAt = now;
                booking.Payment.UpdatedAt = now;
            }

            booking.CheckInAt = now;
            booking.UpdatedAt = now;
        }
        else
        {
            // Khách hẹn trả tiền mặt: thu tiền cùng lúc check-in. Check-in hỏng thì transaction bỏ luôn lần thu này.
            var checkInIds = bookingScope
                .Where(booking =>
                    booking.Status == BookingStatus.Confirmed &&
                    booking.BookingDate == today &&
                    booking.CheckInAt == null)
                .Select(booking => booking.Id);
            collectsCash = await _context.Payments
                .Where(payment =>
                    checkInIds.Contains(payment.BookingId) &&
                    payment.Status == PaymentStatus.Unpaid &&
                    payment.PaymentMethod == nameof(PaymentMethodType.CashAtVenue))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(payment => payment.Status, PaymentStatus.Paid)
                    .SetProperty(payment => payment.PaidAt, now)
                    .SetProperty(payment => payment.UpdatedAt, now)) > 0;

            var updated = await bookingScope
                .Where(booking =>
                    booking.Status == BookingStatus.Confirmed &&
                    booking.BookingDate == today &&
                    booking.CheckInAt == null &&
                    booking.Payment != null &&
                    (booking.Payment.Status == PaymentStatus.Paid
                        || booking.Payment.Status == PaymentStatus.DemoPaid))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(booking => booking.CheckInAt, now)
                    .SetProperty(booking => booking.UpdatedAt, now));

            if (updated == 0)
            {
                var current = await bookingScope
                    .Select(booking => new
                    {
                        booking.Status,
                        booking.BookingDate,
                        booking.CheckInAt,
                        IsPaid = booking.Payment != null
                            && (booking.Payment.Status == PaymentStatus.Paid
                                || booking.Payment.Status == PaymentStatus.DemoPaid)
                    })
                    .SingleOrDefaultAsync();

                if (current is null)
                {
                    return (false, "Không tìm thấy đơn đặt sân thuộc sân của bạn.");
                }

                var failureMessage = GetCheckInFailureMessage(
                    current.Status, current.BookingDate, current.CheckInAt, today);
                if (!current.IsPaid)
                {
                    return (false, "Chỉ có thể check-in booking đã thanh toán.");
                }

                return (false, failureMessage ?? "Không thể check-in đơn đặt sân lúc này.");
            }
        }

        _context.RecordActivity(UserRole.CourtOwner, actorUserId, 
            collectsCash ? "Ghi nhận khách đến sân và thu tiền mặt" : "Ghi nhận khách đến sân", $"Đơn #{bookingId}");
        await _context.SaveChangesAsync();
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        _logger.LogInformation("Chủ sân {ActorUserId} đã check-in đơn {BookingId}", actorUserId, bookingId);
        return (true, collectsCash ? "Đã ghi nhận khách check-in và thu tiền mặt." : "Đã ghi nhận khách check-in.");
    }

    private static string? GetCheckInFailureMessage(
        BookingStatus status,
        DateOnly bookingDate,
        DateTime? checkInAt,
        DateOnly today)
    {
        if (checkInAt.HasValue)
        {
            return "Đơn này đã được check-in trước đó.";
        }

        if (status != BookingStatus.Confirmed)
        {
            return "Chỉ đơn đã xác nhận mới có thể check-in.";
        }

        if (bookingDate != today)
        {
            return "Chỉ có thể check-in vào ngày đặt sân.";
        }

        return null;
    }

    private async Task<(bool Success, string Message)> ConfirmBookingScopedAsync(
        int bookingId,
        int actorUserId,
        int? ownerId)
    {
        if (ownerId.HasValue)
        {
            return await ConfirmOwnerBookingAndRecordCashAsync(bookingId, ownerId.Value, actorUserId);
        }

        await _expirationService.ExpireOverdueAsync();

        // Nhân viên cũng dùng thao tác này, nhưng lịch sử chỉ ghi thao tác của quản trị viên và chủ sân.
        var isAdmin = await IsAdminActorAsync(actorUserId);
        await using var transaction = isAdmin ? await _context.Database.BeginTransactionAsync() : null;

        var now = DateTime.UtcNow;
        var bookingScope = GetBookingScope(bookingId, ownerId);

        // Một câu UPDATE có điều kiện: chỉ đổi khi đơn vẫn Pending và còn hạn, nên không tranh chấp với tác vụ hết hạn.
        var updated = await bookingScope
            .Where(b => b.Status == BookingStatus.Pending
                && b.Payment != null
                && (b.Payment.Status == PaymentStatus.Paid
                    || b.Payment.Status == PaymentStatus.DemoPaid)
                && (b.ExpiresAt == null || b.ExpiresAt > now))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(b => b.Status, BookingStatus.Confirmed)
                .SetProperty(b => b.ExpiresAt, (DateTime?)null)
                .SetProperty(b => b.UpdatedAt, now));

        if (updated == 0)
        {
            var current = await GetStatusAsync(bookingId, ownerId);
            _logger.LogWarning(
                "Người dùng {ActorUserId} xác nhận đơn {BookingId} thất bại, trạng thái hiện tại: {Status}",
                actorUserId, bookingId, current);

            return (false, current switch
            {
                null => ownerId.HasValue ? "Không tìm thấy đơn đặt sân thuộc sân của bạn." : "Không tìm thấy đơn đặt sân.",
                BookingStatus.Expired => "Đơn đã hết hạn giữ chỗ nên không thể xác nhận.",
                BookingStatus.Confirmed => "Đơn này đã được xác nhận trước đó.",
                _ => "Chỉ đơn đang chờ, còn hạn và đã thanh toán mới có thể xác nhận."
            });
        }

        if (transaction is not null)
        {
            _context.RecordActivity(UserRole.Admin, actorUserId, "Xác nhận đơn đặt sân", $"Đơn #{bookingId}");
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        _logger.LogInformation("Người dùng {ActorUserId} đã xác nhận đơn {BookingId}", actorUserId, bookingId);
        return (true, "Đã xác nhận đơn đặt sân.");
    }

    private async Task<(bool Success, string Message)> ConfirmOwnerBookingAndRecordCashAsync(
        int bookingId,
        int ownerId,
        int actorUserId)
    {
        await _expirationService.ExpireOverdueAsync();
        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;

        var booking = await GetBookingForUpdateAsync(bookingId);
        if (booking is null || !await _context.Courts.AnyAsync(
                court => court.Id == booking.CourtId && court.OwnerId == ownerId))
        {
            return (false, "Không tìm thấy đơn đặt sân thuộc sân của bạn.");
        }

        var now = DateTime.UtcNow;
        if (booking.Status != BookingStatus.Pending
            || (booking.ExpiresAt.HasValue && booking.ExpiresAt.Value <= now))
        {
            return (false, booking.Status == BookingStatus.Expired
                ? "Đơn đã hết hạn giữ chỗ nên không thể xác nhận."
                : "Chỉ đơn đang chờ và còn hạn mới có thể xác nhận.");
        }

        await _context.Entry(booking).Reference(item => item.Payment).LoadAsync();
        if (booking.Payment is not null)
        {
            await _context.Entry(booking.Payment).Reference(payment => payment.Refund).LoadAsync();
            if (PaymentStatusRules.IsRefunded(booking.Payment.Status)
                || booking.Payment.Refund is not null)
            {
                return (false, "Đơn đã có trạng thái hoàn tiền nên không thể xác nhận thu tiền lại.");
            }
        }

        if (booking.Payment is null)
        {
            booking.Payment = new Payment
            {
                Amount = booking.TotalPrice,
                PaymentMethod = PaymentMethodType.CashAtVenue.ToString(),
                Status = PaymentStatus.Paid,
                PaidAt = now,
                CreatedAt = now
            };
        }
        else if (!PaymentStatusRules.IsPaid(booking.Payment.Status))
        {
            booking.Payment.Amount = booking.TotalPrice;
            booking.Payment.PaymentMethod = PaymentMethodType.CashAtVenue.ToString();
            booking.Payment.Status = PaymentStatus.Paid;
            booking.Payment.PaidAt = now;
            booking.Payment.UpdatedAt = now;
        }

        booking.Status = BookingStatus.Confirmed;
        booking.ExpiresAt = null;
        booking.UpdatedAt = now;
        _context.RecordActivity(UserRole.CourtOwner, actorUserId, "Xác nhận đơn đặt sân", BookingTarget(booking));
        await _context.SaveChangesAsync();
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        _logger.LogInformation(
            "Owner {OwnerId} confirmed booking {BookingId} and recorded cash payment by actor {ActorUserId}",
            ownerId, bookingId, actorUserId);
        return (true, "Đã xác nhận đơn và ghi nhận khách thanh toán tiền mặt tại sân.");
    }

    public Task<(bool Success, string Message)> CancelBookingAsync(int bookingId, int actorUserId)
        => CancelBookingScopedAsync(bookingId, actorUserId, null);

    public Task<(bool Success, string Message)> CancelOwnerBookingAsync(int bookingId, int ownerId, int actorUserId)
        => CancelBookingScopedAsync(bookingId, actorUserId, ownerId);

    private async Task<(bool Success, string Message)> CancelBookingScopedAsync(
        int bookingId,
        int actorUserId,
        int? ownerId)
    {
        await _expirationService.ExpireOverdueAsync();
        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;

        var booking = await GetBookingForUpdateAsync(bookingId);
        if (booking is null)
        {
            return (false, ownerId.HasValue
                ? "Không tìm thấy đơn đặt sân thuộc sân của bạn."
                : "Không tìm thấy đơn đặt sân.");
        }

        if (ownerId.HasValue && !await _context.Courts.AnyAsync(
                court => court.Id == booking.CourtId && court.OwnerId == ownerId.Value))
        {
            return (false, "Không tìm thấy đơn đặt sân thuộc sân của bạn.");
        }

        await _context.Entry(booking).Reference(item => item.Payment).LoadAsync();
        if (booking.Payment is not null)
        {
            await _context.Entry(booking.Payment).Reference(payment => payment.Refund).LoadAsync();
        }

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
        {
            return (false, booking.Status == BookingStatus.Cancelled
                ? "Đơn này đã được hủy trước đó."
                : "Đơn ở trạng thái hiện tại không thể hủy.");
        }

        if (booking.CheckInAt.HasValue)
        {
            return (false, "Không thể hủy đơn sau khi khách đã check-in.");
        }

        if (booking.BookingDate.ToDateTime(booking.StartTime) <= VietnamClock.Now)
        {
            return (false, "Không thể hủy đơn vì khung giờ đặt sân đã bắt đầu.");
        }

        var now = DateTime.UtcNow;
        var paid = PaymentStatusRules.IsPaid(booking.Payment?.Status);
        var createsRefund = paid && booking.Payment!.Refund is null;
        if (createsRefund)
        {
            _context.Refunds.Add(new Refund
            {
                PaymentId = booking.Payment!.Id,
                Amount = booking.Payment.Amount,
                Reason = ownerId.HasValue ? "Hủy đơn do chủ sân" : "Hủy đơn do quản trị viên",
                Status = RefundStatus.Pending,
                RequestedAt = now,
                RequestedByUserId = actorUserId,
                CreatedAt = now
            });
        }

        booking.Status = BookingStatus.Cancelled;
        booking.ExpiresAt = null;
        booking.UpdatedAt = now;
        var action = createsRefund ? "Hủy đơn và tạo yêu cầu hoàn tiền" : "Hủy đơn đặt sân";
        if (ownerId.HasValue)
        {
            _context.RecordActivity(UserRole.CourtOwner, actorUserId, action, BookingTarget(booking));
        }
        else if (await IsAdminActorAsync(actorUserId))
        {
            _context.RecordActivity(UserRole.Admin, actorUserId, action, BookingTarget(booking));
        }

        await _context.SaveChangesAsync();
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        _logger.LogInformation("Người dùng {ActorUserId} đã hủy đơn {BookingId}, khung giờ được nhả", actorUserId, bookingId);
        return paid
            ? (true, "Đã hủy đơn và tạo yêu cầu hoàn tiền cho chủ sân xử lý.")
            : (true, "Đã hủy đơn đặt sân, khung giờ được mở lại.");
    }

    public async Task<(bool Success, string Message)> RefundOwnerBookingAsync(
        int bookingId,
        int ownerId,
        int actorUserId)
    {
        await _expirationService.ExpireOverdueAsync();
        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync()
            : null;

        var now = DateTime.UtcNow;
        var booking = await GetBookingForUpdateAsync(bookingId);

        if (booking is null || !await _context.Courts.AnyAsync(
                court => court.Id == booking.CourtId && court.OwnerId == ownerId))
        {
            return (false, "Không tìm thấy đơn đặt sân thuộc sân của bạn.");
        }

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed)
            || booking.CheckInAt.HasValue
            || booking.BookingDate.ToDateTime(booking.StartTime) <= VietnamClock.Now)
        {
            return (false, "Chỉ có thể hủy/hoàn booking chưa bắt đầu và chưa check-in.");
        }

        await _context.Entry(booking).Reference(item => item.Payment).LoadAsync();

        if (booking.Payment == null)
        {
            return (false, "Đơn đặt sân này chưa có bản ghi thanh toán để xử lý hoàn tiền.");
        }

        if (PaymentStatusRules.IsRefunded(booking.Payment.Status))
        {
            return (false, "Khoản thanh toán của đơn này đã được hoàn tiền trước đó.");
        }

        if (!PaymentStatusRules.IsPaid(booking.Payment.Status))
        {
            return (false, "Chỉ có thể hoàn tiền cho đơn đã thanh toán thành công.");
        }

        await _context.Entry(booking.Payment).Reference(payment => payment.Refund).LoadAsync();
        if (booking.Payment.Refund?.Status == RefundStatus.Completed)
        {
            return (false, "Yêu cầu hoàn tiền của đơn này đã được hoàn tất trước đó.");
        }

        if (booking.Payment.Refund != null)
        {
            if (booking.Payment.Refund.Status == RefundStatus.Pending)
            {
                if (booking.Status != BookingStatus.Cancelled)
                {
                    booking.Status = BookingStatus.Cancelled;
                    booking.ExpiresAt = null;
                    booking.UpdatedAt = now;
                    _context.RecordActivity(UserRole.CourtOwner, actorUserId, "Hủy đơn có yêu cầu hoàn tiền đang chờ", BookingTarget(booking));
                    await _context.SaveChangesAsync();
                    if (transaction is not null)
                    {
                        await transaction.CommitAsync();
                    }
                }

                return (true, "Yêu cầu hoàn tiền của đơn này đang chờ xử lý trên trang Hoàn tiền.");
            }

            return (false, "Yêu cầu hoàn tiền đã thất bại. Vui lòng xử lý thủ công trên trang Hoàn tiền.");
        }

        _context.Refunds.Add(new Refund
        {
            PaymentId = booking.Payment.Id,
            Amount = booking.Payment.Amount,
            Reason = "Yêu cầu hoàn tiền do chủ sân tạo",
            Status = RefundStatus.Pending,
            RequestedAt = now,
            RequestedByUserId = actorUserId,
            CreatedAt = now
        });

        if (booking.Status != BookingStatus.Cancelled)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.ExpiresAt = null;
            booking.UpdatedAt = now;
        }

        _context.RecordActivity(UserRole.CourtOwner, actorUserId, "Tạo yêu cầu hoàn tiền", BookingTarget(booking));
        await _context.SaveChangesAsync();
        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }
        _logger.LogInformation("Chủ sân {OwnerId} đã tạo yêu cầu hoàn tiền cho đơn {BookingId}", ownerId, bookingId);
        return (true, $"Đã gửi yêu cầu hoàn tiền {VietnamCurrency.Format(booking.Payment.Amount)} cho đơn #{bookingId}. Vui lòng tiếp tục xử lý trên trang Hoàn tiền.");
    }

    private Task<bool> IsAdminActorAsync(int actorUserId)
        => _context.Users.AnyAsync(user => user.Id == actorUserId && user.Role == UserRole.Admin);

    private static string BookingTarget(Booking booking) => $"Đơn #{booking.Id} · Sân #{booking.CourtId}";

    private async Task<Booking?> GetBookingForUpdateAsync(int bookingId)
    {
        if (_context.Database.IsNpgsql())
        {
            return await _context.Bookings
                .FromSqlInterpolated($"SELECT * FROM \"Bookings\" WHERE \"Id\" = {bookingId} FOR UPDATE")
                .SingleOrDefaultAsync();
        }

        return await _context.Bookings.SingleOrDefaultAsync(booking => booking.Id == bookingId);
    }

    private IQueryable<Booking> GetBookingScope(int bookingId, int? ownerId)
    {
        var query = _context.Bookings.Where(booking => booking.Id == bookingId);
        if (ownerId.HasValue)
        {
            var ownerCourtIds = _context.Courts
                .Where(court => court.OwnerId == ownerId.Value)
                .Select(court => court.Id);
            query = query.Where(booking => ownerCourtIds.Contains(booking.CourtId));
        }

        return query;
    }

    public async Task<BookingDetailDto?> GetOwnBookingAsync(
        int bookingId,
        int userId)
    {
        await _expirationService.ExpireOverdueAsync();

        var booking = await _context.Bookings
            .AsNoTracking()
            .Where(b => b.Id == bookingId && b.UserId == userId)
            .Select(b => new BookingDetailDto
            {
                Id = b.Id,
                UserId = b.UserId,
                CourtId = b.CourtId,

                CustomerName = b.User != null
                    ? b.User.FullName
                    : b.GuestName ?? string.Empty,

                CourtName = b.Court != null
                    ? b.Court.Name
                    : string.Empty,

                Location = b.Court != null
                    ? b.Court.Location
                    : string.Empty,

                Sport = b.Court != null && b.Court.CourtType != null ? b.Court.CourtType.Name : string.Empty,
                FacilityName = b.Court != null && b.Court.Facility != null ? b.Court.Facility.Name : null,
                FacilityAddress = b.Court != null && b.Court.Facility != null ? b.Court.Facility.Address : null,
                FacilityPhone = b.Court != null && b.Court.Facility != null ? b.Court.Facility.PhoneNumber : null,

                BookingDate = b.BookingDate,
                StartTime = b.StartTime,
                EndTime = b.EndTime,
                TotalPrice = b.TotalPrice,
                Status = b.Status,
                CheckInAt = b.CheckInAt,
                VoucherCode = b.VoucherCode,
                DiscountAmount = b.DiscountAmount,
                Note = b.Note,
                CreatedAt = b.CreatedAt,
                ExpiresAt = b.ExpiresAt,

                PaysAtVenue = b.Status == BookingStatus.Confirmed
                    && b.Payment != null
                    && b.Payment.Status == PaymentStatus.Unpaid
                    && b.Payment.PaymentMethod == nameof(PaymentMethodType.CashAtVenue),
                IsPaid = b.Payment != null
                    && (b.Payment.Status == PaymentStatus.Paid || b.Payment.Status == PaymentStatus.DemoPaid),
                PaymentStatus = b.Payment != null ? b.Payment.Status : null,
                PaymentMethod = b.Payment != null ? b.Payment.PaymentMethod : null,
                RefundStatus = b.Payment != null && b.Payment.Refund != null
                    ? b.Payment.Refund.Status
                    : null,
                RefundAmount = b.Payment != null && b.Payment.Refund != null
                    ? b.Payment.Refund.Amount
                    : null,ReviewId = b.Review != null ? b.Review.Id : null,
                ReviewRating = b.Review != null ? b.Review.Rating : null,
                ReviewComment = b.Review != null ? b.Review.Comment : null
            })
            .FirstOrDefaultAsync();

        if (booking is not null)
        {
            booking.CanReview = ReviewRules.CanReview(
                booking.Status, booking.BookingDate, booking.EndTime, VietnamClock.Now);
        }

        return booking;
    }

    private Task<BookingStatus?> GetStatusAsync(int bookingId, int? ownerId)
        => GetBookingScope(bookingId, ownerId)
            .Select(b => (BookingStatus?)b.Status)
            .FirstOrDefaultAsync();
            public async Task<(bool Success, string Message)> CancelOwnBookingAsync(
    int bookingId,
    int userId)
{
    await _expirationService.ExpireOverdueAsync();

    var nowUtc = DateTime.UtcNow;
    var nowVietnam = nowUtc.AddHours(7);

    var today = DateOnly.FromDateTime(nowVietnam);
    var currentTime = TimeOnly.FromDateTime(nowVietnam);

    var updated = await _context.Bookings
        .Where(b =>
            b.Id == bookingId
            && b.UserId == userId

            && b.User != null
            && b.User.IsActive

            && (
                b.Status == BookingStatus.Pending
                || b.Status == BookingStatus.Confirmed
            )

            && b.CheckInAt == null

            && (
                b.Status != BookingStatus.Pending
                || (
                    b.ExpiresAt.HasValue
                    && b.ExpiresAt.Value > nowUtc
                )
            )

            && (
                b.BookingDate > today
                || (
                    b.BookingDate == today
                    && b.StartTime > currentTime
                )
            )

            && (
                b.Payment == null
                || (b.Payment.Status != PaymentStatus.Paid
                    && b.Payment.Status != PaymentStatus.DemoPaid)
            )
        )
        .ExecuteUpdateAsync(setters => setters
            .SetProperty(b => b.Status, BookingStatus.Cancelled)
            .SetProperty(b => b.ExpiresAt, (DateTime?)null)
            .SetProperty(b => b.UpdatedAt, nowUtc)
        );

    if (updated == 0)
    {
        return (
            false,
            "Không thể hủy đơn. Tài khoản hoặc đơn không còn đáp ứng điều kiện hủy. Vui lòng tải lại trang hoặc liên hệ nhân viên."
        );
    }

    _logger.LogInformation(
        "Người dùng {UserId} đã tự hủy đơn {BookingId}",
        userId,
        bookingId
    );

    return (
        true,
        "Đã hủy đơn đặt sân. Khung giờ đã được mở lại."
    );
}
}
