ALTER TABLE dbo.Users
ADD
    PasswordResetTokenHash VARCHAR(64) NULL,
    PasswordResetTokenExpiresAt DATETIME2 NULL;
GO

CREATE NONCLUSTERED INDEX IX_Users_PasswordResetTokenHash
ON dbo.Users (PasswordResetTokenHash)
WHERE PasswordResetTokenHash IS NOT NULL;
GO