CREATE TABLE dbo.DonorInvitations
(
    Id INT IDENTITY(1,1) NOT NULL,

    BloodRequestId INT NOT NULL,
    DonorProfileId INT NOT NULL,

    Status VARCHAR(20) NOT NULL
        CONSTRAINT DF_DonorInvitations_Status DEFAULT ('Pending'),

    CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_DonorInvitations_CreatedAt
        DEFAULT (SYSUTCDATETIME()),

    RespondedAt DATETIME2 NULL,
    CancelledAt DATETIME2 NULL,

    CONSTRAINT PK_DonorInvitations
        PRIMARY KEY (Id),

    CONSTRAINT FK_DonorInvitations_BloodRequests
        FOREIGN KEY (BloodRequestId)
        REFERENCES dbo.BloodRequests(Id),

    CONSTRAINT FK_DonorInvitations_DonorProfiles
        FOREIGN KEY (DonorProfileId)
        REFERENCES dbo.DonorProfiles(Id),

    CONSTRAINT UQ_DonorInvitations_Request_Donor
        UNIQUE (BloodRequestId, DonorProfileId),

    CONSTRAINT CK_DonorInvitations_Status
        CHECK (Status IN ('Pending', 'Accepted', 'Declined', 'Cancelled'))
);
GO

CREATE INDEX IX_DonorInvitations_DonorProfileId_Status
ON dbo.DonorInvitations(DonorProfileId, Status);
GO

CREATE INDEX IX_DonorInvitations_BloodRequestId_Status
ON dbo.DonorInvitations(BloodRequestId, Status);
GO