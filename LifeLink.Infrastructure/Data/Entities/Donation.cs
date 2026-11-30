using System;
using System.Collections.Generic;

namespace LifeLink.Infrastructure.Data.Entities;

public partial class Donation
{
    public int Id { get; set; }

    public int BloodRequestId { get; set; }

    public int DonorProfileId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime DonorConfirmedAt { get; set; }

    public DateTime? RequesterConfirmedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
