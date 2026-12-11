namespace SportsCourtBooking.Domain.Enums;

public static class PaymentStatusRules
{
    public static bool IsPaid(PaymentStatus? status)
        => status is PaymentStatus.Paid or PaymentStatus.DemoPaid;

    /// <summary>Đơn đã giữ sân nhưng khách hẹn trả tiền mặt khi tới nơi.</summary>
    public static bool PaysAtVenue(BookingStatus bookingStatus, PaymentStatus? paymentStatus, string? paymentMethod)
        => bookingStatus == BookingStatus.Confirmed
            && paymentStatus == PaymentStatus.Unpaid
            && paymentMethod == nameof(PaymentMethodType.CashAtVenue);

    public static bool IsRefunded(PaymentStatus? status)
        => status is PaymentStatus.Refunded or PaymentStatus.DemoRefunded;
}
