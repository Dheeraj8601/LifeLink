
USE LifeLinkDb;
GO

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Add expiration-related columns.
    ALTER TABLE dbo.BloodRequests
    ADD
        ExpiresAt DATETIME2 NULL,
        ReopenedAt DATETIME2 NULL,
        ReopenCount INT NOT NULL
            CONSTRAINT DF_BloodRequests_ReopenCount DEFAULT (0),
        ExpirationReminderSentAt DATETIME2 NULL;

    -- 2. Backfill existing records.
    EXEC sys.sp_executesql N'
        UPDATE dbo.BloodRequests
        SET ExpiresAt =
            CASE
                WHEN Status IN (''Open'', ''PartiallyFulfilled'')
                    THEN DATEADD(HOUR, 48, SYSUTCDATETIME())
                ELSE DATEADD(HOUR, 48, CreatedAt)
            END;
    ';

    -- 3. Make ExpiresAt mandatory.
    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.BloodRequests
        ALTER COLUMN ExpiresAt DATETIME2 NOT NULL;
    ';

    -- 4. Update the status constraint.
    ALTER TABLE dbo.BloodRequests
    DROP CONSTRAINT CK_BloodRequests_Status;

    ALTER TABLE dbo.BloodRequests
    ADD CONSTRAINT CK_BloodRequests_Status
        CHECK
        (
            Status IN
            (
                'Open',
                'PartiallyFulfilled',
                'Fulfilled',
                'Cancelled',
                'Expired'
            )
        );

    -- 5. Create expiration lookup index.
    CREATE NONCLUSTERED INDEX IX_BloodRequests_Status_ExpiresAt
    ON dbo.BloodRequests (Status, ExpiresAt);

    COMMIT TRANSACTION;

    PRINT 'Blood request expiration database changes completed successfully.';

END TRY
BEGIN CATCH

    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;

END CATCH;
GO
