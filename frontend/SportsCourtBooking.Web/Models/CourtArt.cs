namespace SportsCourtBooking.Web.Models;

/// <summary>Hình sân theo từng môn: vạch sân, icon bóng hoặc cầu và lớp màu, dùng chung cho thẻ sân, bảng giờ và vé.</summary>
public static class CourtArt
{
    /// <summary>Vạch sân nhìn từ trên xuống, vẽ trong khung 268 x 122.</summary>
    public static string Lines(string sport) => Kind(sport) switch
    {
        "football" => "M1 1H267V121H1ZM134 1V121M1 26H41V96H1M267 26H227V96H267M1 45H15V77H1M267 45H253V77H267M158 61a24 24 0 1 1-48 0a24 24 0 1 1 48 0",
        "tennis" => "M1 1H267V121H1ZM1 16H267M1 106H267M134 1V121M62 16V106M206 16V106M62 61H206",
        "pickleball" => "M1 1H267V121H1ZM134 1V121M91 1V121M177 1V121M1 61H91M177 61H267",
        _ => "M1 1H267V121H1ZM1 10H267M1 112H267M134 1V121M94 1V121M174 1V121M16 1V121M252 1V121M1 61H94M174 61H267"
    };

    /// <summary>Thứ bay trên sân: bóng của môn đó, hoặc quả cầu lông.</summary>
    public static string BallIcon(string sport) => Kind(sport) switch
    {
        "football" => "#i-football",
        "tennis" => "#i-tennis",
        "pickleball" => "#i-ball",
        _ => "#i-badminton"
    };

    public static string Kind(string sport)
        => sport.Contains("Bóng đá", StringComparison.OrdinalIgnoreCase) ? "football"
            : sport.Contains("Tennis", StringComparison.OrdinalIgnoreCase) ? "tennis"
            : sport.Contains("Pickleball", StringComparison.OrdinalIgnoreCase) ? "pickleball"
            : "badminton";
}
