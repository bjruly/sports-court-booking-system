using System.Globalization;

namespace SportsCourtBooking.Application.Common;

/// <summary>Định dạng tiền trong thông báo, không phụ thuộc ngôn ngữ của máy chủ (container Docker chạy văn hóa Invariant).</summary>
public static class VietnamCurrency
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("vi-VN");

    public static string Format(decimal amount) => amount.ToString("N0", Culture) + "₫";
}
