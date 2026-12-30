using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TeamTaskApi.Services;

namespace TeamTaskApi.Data;

public static class ReportBenchmark
{
    public static async Task RunAsync(AppDbContext db, ReportService reports)
    {
        // Sample rows are visible to the report in this transaction only.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("""
            WITH inserted AS (
                INSERT INTO "Tasks" ("Title", "AssigneeId", "Priority", "DueDate", "Status")
                SELECT 'Benchmark task ' || n, 2 + n % 2, 'Medium',
                    now() + ((n % 20) - 10) * interval '1 day',
                    CASE n % 3 WHEN 0 THEN 'To Do' WHEN 1 THEN 'In Progress' ELSE 'Done' END
                FROM generate_series(1, 10000) AS g(n)
                RETURNING "Id", "AssigneeId", "Status"
            )
            INSERT INTO "StatusHistories" ("TeamTaskId", "ChangedById", "OldStatus", "NewStatus", "ChangedAt")
            SELECT i."Id", i."AssigneeId", h.old_status, h.new_status, h.changed_at
            FROM inserted i
            CROSS JOIN LATERAL (VALUES
                ('To Do', 'In Progress', now() - interval '2 days'),
                ('In Progress', 'Done', now() - interval '1 day')
            ) AS h(old_status, new_status, changed_at)
            WHERE i."Status" = 'Done' OR
                (i."Status" = 'In Progress' AND h.new_status = 'In Progress');
            """);

        var taskCount = await db.Tasks.CountAsync();
        var warmup = await reports.GetWorkloadAsync();
        Console.WriteLine($"Tasks: {taskCount}; users: {warmup.Count}");
        var measurements = new List<double>();
        for (int i = 0; i < 5; i++)
        {
            var timer = Stopwatch.StartNew();
            await reports.GetWorkloadAsync();
            timer.Stop();
            measurements.Add(timer.Elapsed.TotalMilliseconds);
            Console.WriteLine($"Run {i + 1}: {timer.Elapsed.TotalMilliseconds:F2} ms");
        }
        Console.WriteLine($"Average: {measurements.Average():F2} ms");
        await transaction.RollbackAsync();
    }
}
