namespace TeamTaskApi.Models;

public class TeamTask
{
    public int Id { get; set; }
    public string Title { get; set; } = "";

    public int AssigneeId { get; set; }
    public User Assignee { get; set; } = null!;

    public string Priority { get; set; } = "";
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "To Do";
}