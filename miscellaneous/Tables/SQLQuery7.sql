ALTER TABLE dbo.Donations
DROP CONSTRAINT CK_Donations_Status;
GO

ALTER TABLE dbo.Donations
ADD CONSTRAINT CK_Donations_Status
CHECK
(
    Status IN
    (
        'PendingRequesterConfirmation',
        'Confirmed',
        'Disputed',
        'Cancelled'
    )
);
GO