
CREATE OR ALTER PROCEDURE dbo.usp_Admin_GetDashboardStatistics
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        -- User statistics
        COUNT(U.Id) AS TotalUsers,

        SUM(
            CASE WHEN U.IsActive = 1 THEN 1 ELSE 0 END
        ) AS ActiveUsers,

        -- Donor statistics
        COUNT(DP.Id) AS TotalDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Verified' THEN 1
                ELSE 0
            END
        ) AS VerifiedDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Pending' THEN 1
                ELSE 0
            END
        ) AS PendingDonors,

        SUM(
            CASE
                WHEN DP.VerificationStatus = 'Rejected' THEN 1
                ELSE 0
            END
        ) AS RejectedDonors,

        -- Blood request statistics
        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
        ) AS TotalBloodRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Open'
        ) AS OpenBloodRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'PartiallyFulfilled'
        ) AS PartiallyFulfilledRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Fulfilled'
        ) AS FulfilledRequests,

        (
            SELECT COUNT(*)
            FROM dbo.BloodRequests
            WHERE Status = 'Cancelled'
        ) AS CancelledRequests

    FROM dbo.Users U
    LEFT JOIN dbo.DonorProfiles DP
        ON DP.UserId = U.Id
        AND U.Role = 'Donor';
END;
