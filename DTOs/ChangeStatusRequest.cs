using System.ComponentModel.DataAnnotations;

namespace TeamTaskApi.DTOs;

public class ChangeStatusRequest
{
    [Required]
    [RegularExpression("^(To Do|In Progress|Done)$")]
    public string Status { get; set; } = "";
}
