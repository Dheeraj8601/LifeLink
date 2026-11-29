namespace LifeLink.Application.DTOs.Admin;

public class AdminDashboardStatisticsResponse
{
    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int TotalDonors { get; set; }

    public int VerifiedDonors { get; set; }

    public int PendingDonors { get; set; }

    public int RejectedDonors { get; set; }

    public int TotalBloodRequests { get; set; }

    public int OpenBloodRequests { get; set; }

    public int PartiallyFulfilledRequests { get; set; }

    public int FulfilledRequests { get; set; }

    public int CancelledRequests { get; set; }
}