namespace TeamTaskApi.DTOs;

public class WorkloadReportRow
{
    public int UserId { get; set; }
    public string Name { get; set; } = "";
    public int OpenTaskCount { get; set; }
    public int OverdueTaskCount { get; set; }
    public double? AverageCompletionMinutes { get; set; }
}
