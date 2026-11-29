using System;
using System.Collections.Generic;

namespace LifeLink.Infrastructure.Data.Entities;

public partial class DonorInvitation
{
    public int Id { get; set; }

    public int BloodRequestId { get; set; }

    public int DonorProfileId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? RespondedAt { get; set; }

    public DateTime? CancelledAt { get; set; }
}
