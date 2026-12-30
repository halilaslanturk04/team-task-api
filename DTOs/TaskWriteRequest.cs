using System.ComponentModel.DataAnnotations;

namespace TeamTaskApi.DTOs;

public class TaskWriteRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int AssigneeId { get; set; }

    [Required]
    [RegularExpression("^(Low|Medium|High)$")]
    public string Priority { get; set; } = "";

    [Required]
    public DateTimeOffset? DueDate { get; set; }
}