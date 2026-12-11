namespace SportsCourtBooking.Application.Common;

/// <summary>Tên sân rút gọn cho chỗ hẹp, nơi tên cơ sở và môn đã hiện sẵn.</summary>
public static class CourtNames
{
    /// <summary>
    /// "Sân Bóng Đá 5 Người (Sân A)" thành "Sân A (5 Người)", "Sân Cầu Lông VIP 1" thành "Sân VIP 1".
    /// Không rút được thì giữ nguyên tên.
    /// </summary>
    public static string Shorten(string name, string sport)
    {
        var full = name.Trim();
        var open = full.LastIndexOf('(');
        if (open > 0 && full.EndsWith(')'))
        {
            var label = full[(open + 1)..^1].Trim();
            var kind = RemoveSport(full[..open].Trim(), sport);
            if (kind.StartsWith("Sân ", StringComparison.OrdinalIgnoreCase))
            {
                kind = kind[4..].Trim();
            }

            return label.Length == 0 ? full
                : kind.Length == 0 || kind.Equals("Sân", StringComparison.OrdinalIgnoreCase) ? label
                : $"{label} ({kind})";
        }

        var shortened = RemoveSport(full, sport);
        return shortened.Length == 0 || shortened.Equals("Sân", StringComparison.OrdinalIgnoreCase) ? full : shortened;
    }

    // Môn trong danh mục có thể dài hơn tên sân ("Bóng đá mini" với "Sân Bóng Đá 5 Người"), nên thử bớt từ cuối.
    private static string RemoveSport(string text, string sport)
    {
        var words = sport.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var count = words.Length; count >= Math.Min(2, words.Length) && count > 0; count--)
        {
            var phrase = string.Join(' ', words.Take(count));
            var index = text.IndexOf(phrase, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                var rest = text.Remove(index, phrase.Length);
                return string.Join(' ', rest.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }
        }

        return text;
    }
}
