using Microsoft.EntityFrameworkCore;

namespace SportsCourtBooking.Infrastructure.Data;

public static class BookingSchemaExtensions
{
    private const string BookingSchemaSql = """
        CREATE EXTENSION IF NOT EXISTS btree_gist;

        ALTER TABLE "Bookings"
            ADD COLUMN IF NOT EXISTS "ExpiresAt" timestamp with time zone NULL;

        ALTER TABLE "Bookings"
            ADD COLUMN IF NOT EXISTS "GuestName" character varying(100) NULL;

        ALTER TABLE "Bookings"
            ADD COLUMN IF NOT EXISTS "GuestPhone" character varying(20) NULL;

        ALTER TABLE "Bookings"
            ADD COLUMN IF NOT EXISTS "CheckInAt" timestamp with time zone NULL;

        ALTER TABLE "Bookings"
            ALTER COLUMN "UserId" DROP NOT NULL;

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1
                FROM pg_constraint
                WHERE conname = 'ck_bookings_customer_identity'
                  AND conrelid = '"Bookings"'::regclass
            ) THEN
                ALTER TABLE "Bookings"
                ADD CONSTRAINT ck_bookings_customer_identity
                CHECK ("UserId" IS NOT NULL OR ("GuestName" IS NOT NULL AND "GuestPhone" IS NOT NULL));
            END IF;
        END $$;

        UPDATE "Bookings"
        SET "ExpiresAt" = "CreatedAt" + interval '10 minutes'
        WHERE "Status" = 1 AND "ExpiresAt" IS NULL;

        UPDATE "Bookings"
        SET "Status" = 5,
            "UpdatedAt" = CURRENT_TIMESTAMP
        WHERE "Status" = 1 AND "ExpiresAt" <= CURRENT_TIMESTAMP;

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1
                FROM pg_constraint
                WHERE conname = 'ck_bookings_pending_expires_at'
                  AND conrelid = '"Bookings"'::regclass
            ) THEN
                ALTER TABLE "Bookings"
                ADD CONSTRAINT ck_bookings_pending_expires_at
                CHECK ("Status" <> 1 OR "ExpiresAt" IS NOT NULL);
            END IF;
        END $$;

        DO $$
        BEGIN
            IF NOT EXISTS (
                SELECT 1
                FROM pg_constraint
                WHERE conname = 'ex_booking_reservations_no_overlap'
                  AND conrelid = '"Bookings"'::regclass
            ) THEN
                ALTER TABLE "Bookings"
                ADD CONSTRAINT ex_booking_reservations_no_overlap
                EXCLUDE USING gist (
                    "CourtId" WITH =,
                    tsrange("BookingDate" + "StartTime", "BookingDate" + "EndTime", '[)') WITH &&
                )
                WHERE ("Status" IN (1, 2));
            END IF;
        END $$;

        -- UC26: Cấu trúc bảng Reviews
        ALTER TABLE "Reviews"
            ADD COLUMN IF NOT EXISTS "IsHidden" boolean NOT NULL DEFAULT false,
            ADD COLUMN IF NOT EXISTS "HiddenReason" character varying(500) NULL,
            ADD COLUMN IF NOT EXISTS "HiddenAt" timestamp with time zone NULL,
            ADD COLUMN IF NOT EXISTS "IsReported" boolean NOT NULL DEFAULT false;

        -- UC13, UC23: Cấu trúc bảng Facilities và liên kết Courts
        CREATE TABLE IF NOT EXISTS "Facilities" (
            "Id" serial PRIMARY KEY,
            "Name" character varying(150) NOT NULL,
            "Address" character varying(255) NOT NULL,
            "PhoneNumber" character varying(30) NOT NULL,
            "Description" text NULL,
            "OpenTime" character varying(10) NOT NULL DEFAULT '06:00',
            "CloseTime" character varying(10) NOT NULL DEFAULT '22:00',
            "ImageUrl" character varying(500) NULL,
            "OwnerId" integer NULL REFERENCES "Users"("Id") ON DELETE SET NULL,
            "IsApproved" boolean NOT NULL DEFAULT true,
            "IsActive" boolean NOT NULL DEFAULT true,
            "SuspensionReason" character varying(500) NULL,
            "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
            "UpdatedAt" timestamp with time zone NULL
        );

        ALTER TABLE "Courts"
            ADD COLUMN IF NOT EXISTS "FacilityId" integer NULL REFERENCES "Facilities"("Id") ON DELETE SET NULL;
        """;

    public static async Task EnsureBookingSchemaAsync(this AppDbContext db, CancellationToken cancellationToken = default)
    {
        if (!db.Database.IsNpgsql())
        {
            throw new InvalidOperationException("Booking exclusion constraints require PostgreSQL.");
        }

        await db.Database.ExecuteSqlRawAsync(BookingSchemaSql, cancellationToken);

        // Không tự xóa booking, payment, refund hoặc tài khoản khi ứng dụng khởi động.
        // Booking có thể có Payment/Refund liên quan và dữ liệu này cần được giữ lại.
        var demoOwnerId = await db.GetDemoOwnerIdAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Facilities\" SET \"OwnerId\" = {demoOwnerId} WHERE \"OwnerId\" IS NULL",
            cancellationToken);

        await db.SeedDemoCatalogAsync(cancellationToken);
    }
}
