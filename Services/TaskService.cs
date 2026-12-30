using Microsoft.EntityFrameworkCore;
using TeamTaskApi.Data;
using TeamTaskApi.DTOs;
using TeamTaskApi.Models;

namespace TeamTaskApi.Services;

public class TaskService
{
    private readonly AppDbContext _context;

    public TaskService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<TeamTask?> CreateAsync(TaskWriteRequest request)
    {
        var userExists = await _context.Users
            .AnyAsync(u => u.Id == request.AssigneeId);

        if (!userExists)
            return null;

        var task = new TeamTask
        {
            Title = request.Title.Trim(),
            AssigneeId = request.AssigneeId,
            Priority = request.Priority,
            DueDate = request.DueDate!.Value.UtcDateTime,
            Status = "To Do"
        };

        _context.Tasks.Add(task);

        await _context.SaveChangesAsync();

        return task;
    }

    public async Task<TeamTask?> GetByIdAsync(int id)
    {
        return await _context.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<(List<TeamTask> Items, int TotalCount)> GetAllAsync(
        string? status, int? assigneeId, int page, int pageSize)
    {
        var query = _context.Tasks.AsNoTracking();

        if (!string.IsNullOrEmpty(status))
            query = query.Where(t => t.Status == status);

        if (assigneeId.HasValue)
            query = query.Where(t => t.AssigneeId == assigneeId.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<(TeamTask? Task, int StatusCode, string? Error)>
        UpdateAsync(int id, TaskWriteRequest request)
    {
        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return (null, 404, "Task not found.");

        var userExists = await _context.Users
            .AnyAsync(u => u.Id == request.AssigneeId);

        if (!userExists)
            return (null, 400, "Assignee not found.");

        if (task.Status == "In Progress" &&
            task.AssigneeId != request.AssigneeId)
        {
            var activeCount = await _context.Tasks.CountAsync(t =>
            t.AssigneeId == request.AssigneeId &&
            t.Status == "In Progress");

            if (activeCount >= 3)
            return (null, 409, "Assignee has reached the active task limit.");
        }

        task.Title = request.Title.Trim();
        task.AssigneeId = request.AssigneeId;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate!.Value.UtcDateTime;

        await _context.SaveChangesAsync();

        return (task, 200, null);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return false;

        _context.Tasks.Remove(task);

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<(Subtask? Item, int StatusCode, string? Error)>
        AddSubtaskAsync(int taskId, CreateSubtaskRequest request)
    {
        var task = await _context.Tasks.FindAsync(taskId);

        if (task == null)
            return (null, 404, "Task not found.");

        if (task.Status == "Done")
            return (null, 409, "Task is already completed.");

        var subtask = new Subtask
        {
            TeamTaskId = taskId,
            Title = request.Title.Trim(),
            IsCompleted = false
        };

        _context.Subtasks.Add(subtask);

        await _context.SaveChangesAsync();

        return (subtask, 201, null);
    }

    public async Task<List<Subtask>?> GetSubtasksAsync(int taskId)
    {
        if (!await _context.Tasks.AnyAsync(t => t.Id == taskId))
            return null;

        return await _context.Subtasks
            .AsNoTracking()
            .Where(s => s.TeamTaskId == taskId)
            .OrderBy(s => s.Id)
            .ToListAsync();
    }

    public async Task<Subtask?> CompleteSubtaskAsync(
        int taskId, int subtaskId)
    {
        var subtask = await _context.Subtasks
            .FirstOrDefaultAsync(s =>
                s.Id == subtaskId && s.TeamTaskId == taskId);

        if (subtask == null)
            return null;

        subtask.IsCompleted = true;

        await _context.SaveChangesAsync();

        return subtask;
    }

    public async Task<(TeamTask? Task, int StatusCode, string? Error)>
        ChangeStatusAsync(int id, string newStatus, User currentUser)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null)
            return (null, 404, "Task not found.");

        if (currentUser.Role != "Admin" && task.AssigneeId != currentUser.Id)
            return (null, 403, "You cannot change this task's status.");

        bool validTransition =
            (task.Status == "To Do" && newStatus == "In Progress") ||
            (task.Status == "In Progress" && newStatus == "Done");

        if (!validTransition)
            return (null, 409, "Invalid status transition.");

        if (newStatus == "In Progress")
        {
            var activeCount = await _context.Tasks.CountAsync(t =>
                t.AssigneeId == task.AssigneeId && t.Status == "In Progress");
            if (activeCount >= 3)
                return (null, 409, "Active task limit reached.");
        }

        if (newStatus == "Done" && await _context.Subtasks.AnyAsync(s =>
            s.TeamTaskId == id && !s.IsCompleted))
            return (null, 409, "Complete all subtasks first.");

        _context.StatusHistories.Add(new StatusHistory
        {
            TeamTaskId = task.Id,
            ChangedById = currentUser.Id,
            OldStatus = task.Status,
            NewStatus = newStatus,
            ChangedAt = DateTime.UtcNow
        });

        task.Status = newStatus;
        await _context.SaveChangesAsync();
        return (task, 200, null);
    }

    public async Task<List<StatusHistory>?> GetHistoryAsync(int taskId)
    {
        if (!await _context.Tasks.AnyAsync(t => t.Id == taskId))
            return null;

        return await _context.StatusHistories.AsNoTracking()
            .Include(h => h.ChangedBy)
            .Where(h => h.TeamTaskId == taskId)
            .OrderBy(h => h.ChangedAt)
            .ThenBy(h => h.Id)
            .ToListAsync();
    }
}
