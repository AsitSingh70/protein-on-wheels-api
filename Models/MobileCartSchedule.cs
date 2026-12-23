namespace ProteinOnWheelsAPI.Models;

public class MobileCartSchedule
{
    public int Id { get; set; }

    public int MobileCartId { get; set; }

    public MobileCart? MobileCart { get; set; }

    public string LocationName { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string GoogleMapsUrl { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public TimeOnly OpeningTime { get; set; }

    public TimeOnly ClosingTime { get; set; }

    public bool IsAvailable { get; set; } = true;

    public string? Message { get; set; }
}