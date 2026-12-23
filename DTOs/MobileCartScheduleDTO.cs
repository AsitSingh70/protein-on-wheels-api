using System.ComponentModel.DataAnnotations;

namespace ProteinOnWheelsAPI.DTOs;

public class MobileCartScheduleDTO
{
    [Range(1, int.MaxValue)]
    public int MobileCartId { get; set; }

    [Required]
    [MaxLength(150)]
    public string LocationName { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required]
    [Url]
    public string GoogleMapsUrl { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public TimeOnly OpeningTime { get; set; }

    public TimeOnly ClosingTime { get; set; }

    public bool IsAvailable { get; set; } = true;

    [MaxLength(500)]
    public string? Message { get; set; }
}