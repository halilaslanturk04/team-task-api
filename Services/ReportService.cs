using Microsoft.EntityFrameworkCore;
using TeamTaskApi.Data;
using TeamTaskApi.DTOs;

namespace TeamTaskApi.Services;

public class ReportService
{
    private readonly AppDbContext _context;

    public ReportService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<WorkloadReportRow>> GetWorkloadAsync()
    {
        var now = DateTime.UtcNow;
        var cutoff = now.AddDays(-30);

        return await _context.Database.SqlQuery<WorkloadReportRow>($"""
            WITH counts AS (
                SELECT "AssigneeId",
                    (COUNT(*) FILTER (WHERE "Status" IN ('To Do', 'In Progress')))::int AS opened,
                    (COUNT(*) FILTER (WHERE "Status" <> 'Done' AND "DueDate" < {now}))::int AS overdue
                FROM "Tasks"
                GROUP BY "AssigneeId"
            ), durations AS (
                SELECT t."AssigneeId",
                    AVG(EXTRACT(EPOCH FROM (finish."ChangedAt" - start."ChangedAt")) / 60)::double precision AS average_minutes
                FROM "Tasks" t
                JOIN "StatusHistories" finish ON finish."TeamTaskId" = t."Id"
                    AND finish."OldStatus" = 'In Progress' AND finish."NewStatus" = 'Done'
                JOIN "StatusHistories" start ON start."TeamTaskId" = t."Id"
                    AND start."NewStatus" = 'In Progress'
                WHERE t."Status" = 'Done' AND finish."ChangedAt" >= {cutoff}
                    AND finish."ChangedAt" <= {now}
                GROUP BY t."AssigneeId"
            )
            SELECT u."Id" AS "UserId", u."Name" AS "Name",
                COALESCE(c.opened, 0) AS "OpenTaskCount",
                COALESCE(c.overdue, 0) AS "OverdueTaskCount",
                d.average_minutes AS "AverageCompletionMinutes"
            FROM "Users" u
            LEFT JOIN counts c ON c."AssigneeId" = u."Id"
            LEFT JOIN durations d ON d."AssigneeId" = u."Id"
            ORDER BY u."Id"
            """).ToListAsync();
    }
}
