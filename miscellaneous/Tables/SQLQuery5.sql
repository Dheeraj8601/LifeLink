
CREATE TABLE dbo.Donations
(
    Id INT IDENTITY(1,1) NOT NULL,

    BloodRequestId INT NOT NULL,
    DonorProfileId INT NOT NULL,

    Status VARCHAR(40) NOT NULL
        CONSTRAINT DF_Donations_Status
        DEFAULT ('PendingRequesterConfirmation'),

    DonorConfirmedAt DATETIME2 NOT NULL
        CONSTRAINT DF_Donations_DonorConfirmedAt
        DEFAULT (SYSUTCDATETIME()),

    RequesterConfirmedAt DATETIME2 NULL,

    CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_Donations_CreatedAt
        DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_Donations
        PRIMARY KEY CLUSTERED (Id),

    CONSTRAINT FK_Donations_BloodRequests
        FOREIGN KEY (BloodRequestId)
        REFERENCES dbo.BloodRequests(Id),

    CONSTRAINT FK_Donations_DonorProfiles
        FOREIGN KEY (DonorProfileId)
        REFERENCES dbo.DonorProfiles(Id),

    CONSTRAINT UQ_Donations_BloodRequest_Donor
        UNIQUE (BloodRequestId, DonorProfileId),

    CONSTRAINT CK_Donations_Status
        CHECK
        (
            Status IN
            (
                'PendingRequesterConfirmation',
                'Confirmed',
                'Disputed'
            )
        )
);
GO

CREATE INDEX IX_Donations_BloodRequestId_Status
ON dbo.Donations(BloodRequestId, Status);
GO

CREATE INDEX IX_Donations_DonorProfileId_Status
ON dbo.Donations(DonorProfileId, Status);
GO
