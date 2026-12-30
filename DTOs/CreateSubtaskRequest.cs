using System.ComponentModel.DataAnnotations;

namespace TeamTaskApi.DTOs;

public class CreateSubtaskRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = "";
}