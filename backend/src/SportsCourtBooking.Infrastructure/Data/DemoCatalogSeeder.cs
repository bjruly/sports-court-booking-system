using Microsoft.EntityFrameworkCore;
using SportsCourtBooking.Domain.Entities;

namespace SportsCourtBooking.Infrastructure.Data;

/// <summary>Nạp 5 cơ sở và 15 sân mẫu vào database chưa có cơ sở nào.</summary>
public static class DemoCatalogSeeder
{
    // Sân 1-4 đã được migration đầu tiên tạo với thông tin cũ nên cần cập nhật; chỉ đụng tới sân của Chủ Sân mẫu.
    private const string SeedCourtsSql = """
        INSERT INTO "Courts" ("Id", "OwnerId", "FacilityId", "Name", "CourtTypeId", "Location", "District", "PricePerHour", "Status", "Description", "CreatedAt", "PeakStartHour", "PeakSurcharge")
        VALUES
            (1, {0}, {1}, 'Sân Cầu Lông VIP 1', 1, 'Quận 7, TP. Hồ Chí Minh', 'Quận 7', 80000, 1, 'Thảm Yonex đạt chuẩn BWF thi đấu, đèn LED chống chói mắt.', '2026-01-01 00:00:00+00', 17, 50000),
            (6, {0}, {1}, 'Sân Cầu Lông VIP 2', 1, 'Quận 7, TP. Hồ Chí Minh', 'Quận 7', 80000, 1, 'Thảm Yonex chống trơn trượt, hệ thống quạt mát tự nhiên.', '2026-01-01 00:00:00+00', 17, 50000),
            (7, {0}, {1}, 'Sân Cầu Lông VIP 3', 1, 'Quận 7, TP. Hồ Chí Minh', 'Quận 7', 90000, 1, 'Sân VIP trung tâm, có ghế nghỉ vận động viên và khán đài mini.', '2026-01-01 00:00:00+00', 17, 50000),
            (2, {0}, {2}, 'Sân Cầu Lông 1 - Bình Thạnh', 1, 'Bình Thạnh, TP. Hồ Chí Minh', 'Bình Thạnh', 75000, 1, 'Thảm cao su chống sốc, không gian thoáng mát.', '2026-01-01 00:00:00+00', 17, 50000),
            (8, {0}, {2}, 'Sân Cầu Lông 2 - Bình Thạnh', 1, 'Bình Thạnh, TP. Hồ Chí Minh', 'Bình Thạnh', 75000, 1, 'Thảm thi đấu tiêu chuẩn, hệ thống đèn chiếu sáng góc rộng.', '2026-01-01 00:00:00+00', 17, 50000),
            (9, {0}, {2}, 'Sân Cầu Lông 3 - Bình Thạnh', 1, 'Bình Thạnh, TP. Hồ Chí Minh', 'Bình Thạnh', 85000, 1, 'Sân VIP máy lạnh, sàn cao cấp nhập khẩu.', '2026-01-01 00:00:00+00', 17, 50000),
            (3, {0}, {3}, 'Sân Bóng Đá 5 Người (Sân A)', 2, 'Thủ Đức, TP. Hồ Chí Minh', 'Thủ Đức', 250000, 1, 'Mặt cỏ nhân tạo mới thay, hệ thống thoát nước mưa cực tốt.', '2026-01-01 00:00:00+00', 17, 50000),
            (10, {0}, {3}, 'Sân Bóng Đá 5 Người (Sân B)', 2, 'Thủ Đức, TP. Hồ Chí Minh', 'Thủ Đức', 250000, 1, 'Cỏ sợi mềm tiêu chuẩn FIFA, đèn cao áp chiếu sáng đêm.', '2026-01-01 00:00:00+00', 17, 50000),
            (11, {0}, {3}, 'Sân Bóng Đá 7 Người (Sân C)', 2, 'Thủ Đức, TP. Hồ Chí Minh', 'Thủ Đức', 350000, 1, 'Sân thi đấu 7 người rộng rãi, khán đài có mái che.', '2026-01-01 00:00:00+00', 17, 50000),
            (4, {0}, {4}, 'Sân Pickleball Số 1', 3, 'Quận 10, TP. Hồ Chí Minh', 'Quận 10', 120000, 1, 'Mặt sân Acrylic tiêu chuẩn thi đấu, chống trơn trượt tối đa.', '2026-01-01 00:00:00+00', 17, 50000),
            (12, {0}, {4}, 'Sân Pickleball Số 2', 3, 'Quận 10, TP. Hồ Chí Minh', 'Quận 10', 120000, 1, 'Mặt sân cao cấp, có mái che mát mẻ và hệ thống thông gió.', '2026-01-01 00:00:00+00', 17, 50000),
            (13, {0}, {4}, 'Sân Pickleball Số 3', 3, 'Quận 10, TP. Hồ Chí Minh', 'Quận 10', 130000, 1, 'Sân VIP trung tâm có lưới thi đấu chuyên nghiệp USA Pickleball.', '2026-01-01 00:00:00+00', 17, 50000),
            (5, {0}, {5}, 'Sân Tennis Tiêu Chuẩn 1', 4, 'Quận 2, TP. Hồ Chí Minh', 'Quận 2', 180000, 1, 'Mặt sân cứng Plexicushion tiêu chuẩn Grand Slam.', '2026-01-01 00:00:00+00', 17, 50000),
            (14, {0}, {5}, 'Sân Tennis Tiêu Chuẩn 2', 4, 'Quận 2, TP. Hồ Chí Minh', 'Quận 2', 180000, 1, 'Mặt sân cứng cao cấp, đèn LED công suất lớn không chói.', '2026-01-01 00:00:00+00', 17, 50000),
            (15, {0}, {5}, 'Sân Tennis VIP Có Mái Che', 4, 'Quận 2, TP. Hồ Chí Minh', 'Quận 2', 220000, 1, 'Sân có mái che hiện đại, đánh thoải mái bất kể thời tiết.', '2026-01-01 00:00:00+00', 17, 50000)
        ON CONFLICT ("Id") DO UPDATE SET
            "FacilityId" = EXCLUDED."FacilityId",
            "Name" = EXCLUDED."Name",
            "CourtTypeId" = EXCLUDED."CourtTypeId",
            "Location" = EXCLUDED."Location",
            "District" = EXCLUDED."District",
            "PricePerHour" = EXCLUDED."PricePerHour",
            "Description" = EXCLUDED."Description"
        WHERE "Courts"."OwnerId" = {0};
        """;

    /// <summary>
    /// Chỉ chạy một lần: khi đã có cơ sở thì dữ liệu thuộc về chủ sân và quản trị viên,
    /// nên lần khởi động sau không được ghi đè tên, giá, hay cơ sở của sân.
    /// </summary>
    public static async Task SeedDemoCatalogAsync(this AppDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Facilities.AnyAsync(cancellationToken))
        {
            return;
        }

        var demoOwnerId = await db.GetDemoOwnerIdAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var seedTime = DateTime.UtcNow.AddMonths(-1);
        var facilities = new List<Facility>
        {
            new()
            {
                OwnerId = demoOwnerId,
                Name = "Cơ sở Cầu Lông Nam Sài Gòn - Quận 7",
                Address = "328 Nguyễn Thị Thập, Tân Quy, Quận 7, TP. Hồ Chí Minh",
                PhoneNumber = "0901111001",
                Description = "Cụm 3 sân cầu lông thảm Yonex đạt chuẩn BWF thi đấu, hệ thống đèn LED chống chói.",
                OpenTime = "06:00",
                CloseTime = "22:00",
                IsApproved = true,
                IsActive = true,
                CreatedAt = seedTime
            },
            new()
            {
                OwnerId = demoOwnerId,
                Name = "Cơ sở Cầu Lông Chu Văn An - Bình Thạnh",
                Address = "45 Chu Văn An, Phường 26, Bình Thạnh, TP. Hồ Chí Minh",
                PhoneNumber = "0901111002",
                Description = "Cụm 3 sân cầu lông thảm cao su chống sốc, không gian thoáng mát và có khán đài.",
                OpenTime = "06:00",
                CloseTime = "22:00",
                IsApproved = true,
                IsActive = true,
                CreatedAt = seedTime.AddDays(2)
            },
            new()
            {
                OwnerId = demoOwnerId,
                Name = "Cụm Sân Bóng Đá Mini Thủ Đức",
                Address = "120 Võ Văn Ngân, Bình Thọ, Thủ Đức, TP. Hồ Chí Minh",
                PhoneNumber = "0901111003",
                Description = "Tổ hợp sân bóng đá mini cỏ nhân tạo 5 người và 7 người tiêu chuẩn FIFA, thoát nước mưa tốt.",
                OpenTime = "06:00",
                CloseTime = "22:00",
                IsApproved = true,
                IsActive = true,
                CreatedAt = seedTime.AddDays(4)
            },
            new()
            {
                OwnerId = demoOwnerId,
                Name = "Trung Tâm Pickleball Quận 10",
                Address = "210 Thành Thái, Phường 12, Quận 10, TP. Hồ Chí Minh",
                PhoneNumber = "0901111004",
                Description = "Cụm 3 sân Pickleball mặt acrylic cao cấp chuẩn thi đấu, có mái che mát mẻ ban ngày.",
                OpenTime = "06:00",
                CloseTime = "22:00",
                IsApproved = true,
                IsActive = true,
                CreatedAt = seedTime.AddDays(6)
            },
            new()
            {
                OwnerId = demoOwnerId,
                Name = "CLB Tennis Thảo Điền - Quận 2",
                Address = "18 Nguyễn Văn Hưởng, Thảo Điền, Quận 2, TP. Hồ Chí Minh",
                PhoneNumber = "0901111005",
                Description = "Cụm sân tennis mặt cứng Plexicushion tiêu chuẩn Grand Slam và sân có mái che.",
                OpenTime = "06:00",
                CloseTime = "22:00",
                IsApproved = true,
                IsActive = true,
                CreatedAt = seedTime.AddDays(8)
            }
        };

        db.Facilities.AddRange(facilities);
        await db.SaveChangesAsync(cancellationToken);

        var parameters = facilities.Select(facility => (object)facility.Id).Prepend(demoOwnerId).ToArray();
        await db.Database.ExecuteSqlRawAsync(SeedCourtsSql, parameters, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
