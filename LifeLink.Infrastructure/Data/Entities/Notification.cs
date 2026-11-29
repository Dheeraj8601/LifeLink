using System;
using System.Collections.Generic;

namespace LifeLink.Infrastructure.Data.Entities;

public partial class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int? BloodRequestId { get; set; }

    public string Title { get; set; } = null!;

    public string Message { get; set; } = null!;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual BloodRequest? BloodRequest { get; set; }

    public virtual User User { get; set; } = null!;

    public string NotificationType { get; set; } = "General";

    public int? ResponseId { get; set; }

    public string? PayloadJson { get; set; }

}
