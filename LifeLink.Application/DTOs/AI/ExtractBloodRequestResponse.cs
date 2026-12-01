namespace LifeLink.Application.DTOs.AI;

public class ExtractBloodRequestResponse
{
    public string? BloodGroup { get; set; }

    public int? UnitsRequired { get; set; }

    public string? HospitalName { get; set; }

    public string? HospitalAddress { get; set; }

    public string? CityName { get; set; }

    public string? Urgency { get; set; }

    public DateOnly? RequiredDate { get; set; }

    public List<string> MissingFields { get; set; } = [];

    public string? ClarificationQuestion { get; set; }

    public bool RequiresConfirmation { get; set; } = true;
}