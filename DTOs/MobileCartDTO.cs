using System.ComponentModel.DataAnnotations;

namespace ProteinOnWheelsAPI.DTOs;

public class MobileCartDTO
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}