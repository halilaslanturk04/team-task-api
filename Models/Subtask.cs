namespace TeamTaskApi.Models;

public class Subtask
{
    public int Id { get; set; }
    public string Title { get; set; } = "";

    public int TeamTaskId { get; set; }
    public TeamTask TeamTask { get; set; } = null!;

    public bool IsCompleted { get; set; } = false;
}