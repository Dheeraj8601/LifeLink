
-- Extend the existing Notifications table.
-- Safe to run more than once.

IF COL_LENGTH('dbo.Notifications', 'NotificationType') IS NULL
BEGIN
    ALTER TABLE dbo.Notifications
    ADD NotificationType NVARCHAR(50) NOT NULL
        CONSTRAINT DF_Notifications_NotificationType
        DEFAULT ('General');
END;
GO

IF COL_LENGTH('dbo.Notifications', 'ResponseId') IS NULL
BEGIN
    ALTER TABLE dbo.Notifications
    ADD ResponseId INT NULL;
END;
GO

IF COL_LENGTH('dbo.Notifications', 'PayloadJson') IS NULL
BEGIN
    ALTER TABLE dbo.Notifications
    ADD PayloadJson NVARCHAR(MAX) NULL;
END;
GO
