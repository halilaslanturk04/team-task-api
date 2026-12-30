namespace TeamTaskApi.Models;

public class StatusHistory
{
    public int Id { get; set; }

    public int TeamTaskId { get; set; }
    public TeamTask TeamTask { get; set; } = null!;

    public int ChangedById { get; set; }
    public User ChangedBy { get; set; } = null!;

    public string OldStatus { get; set; } = "";
    public string NewStatus { get; set; } = "";

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}