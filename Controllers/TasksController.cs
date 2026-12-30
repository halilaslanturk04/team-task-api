using Microsoft.AspNetCore.Mvc;
using TeamTaskApi.DTOs;
using TeamTaskApi.Models;
using TeamTaskApi.Services;

namespace TeamTaskApi.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly TaskService _service;

    public TasksController(TaskService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> CreateTask(TaskWriteRequest request)
    {
        var task = await _service.CreateAsync(request);

        if (task == null)
                return BadRequest(new { message = "Assignee not found." });

        return CreatedAtAction(
            nameof(GetTask),
            new { id = task.Id },
            ToResponse(task)
        );
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTask(int id)
    {
        var task = await _service.GetByIdAsync(id);

        if (task == null)
            return NotFound(new { message = "Task not found." });

        return Ok(ToResponse(task));
    }

    private static object ToResponse(TeamTask task)
    {
        return new
        {
            task.Id,
            task.Title,
            task.AssigneeId,
            task.Priority,
            task.DueDate,
            task.Status
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetTasks(
        string? status = null,
        int? assigneeId = null,
        int page = 1,
        int pageSize = 10)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100 ||
            (long)(page - 1) * pageSize > int.MaxValue)
            return BadRequest(new { message = "Invalid pagination values." });

        if (status != null &&
            status != "To Do" &&
            status != "In Progress" &&
            status != "Done")
            return BadRequest(new { message = "Invalid status." });

        var result = await _service.GetAllAsync(
            status, assigneeId, page, pageSize
        );

        return Ok(new
        {
            page,
            pageSize,
            totalCount = result.TotalCount,
            items = result.Items.Select(ToResponse)
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(
        int id, TaskWriteRequest request)
    {
        var result = await _service.UpdateAsync(id, request);

        if (result.Task == null)
            return StatusCode(result.StatusCode, new { message = result.Error });

        return Ok(ToResponse(result.Task));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var deleted = await _service.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { message = "Task not found." });

        return NoContent();
    }

    [HttpPost("{taskId:int}/subtasks")]
    public async Task<IActionResult> AddSubtask(
        int taskId, CreateSubtaskRequest request)
    {
        var result = await _service.AddSubtaskAsync(taskId, request);

        if (result.Item == null)
            return StatusCode(result.StatusCode, new { message = result.Error });

        return StatusCode(201, ToSubtaskResponse(result.Item));
    }

    [HttpGet("{taskId:int}/subtasks")]
    public async Task<IActionResult> GetSubtasks(int taskId)
    {
        var items = await _service.GetSubtasksAsync(taskId);

        if (items == null)
            return NotFound(new { message = "Task not found." });

        return Ok(items.Select(ToSubtaskResponse));
    }

    [HttpPatch("{taskId:int}/subtasks/{subtaskId:int}/complete")]
    public async Task<IActionResult> CompleteSubtask(
        int taskId, int subtaskId)
    {
        var subtask = await _service.CompleteSubtaskAsync(
        taskId, subtaskId);

        if (subtask == null)
            return NotFound(new { message = "Subtask not found." });

        return Ok(ToSubtaskResponse(subtask));
    }

    private static object ToSubtaskResponse(Subtask subtask)
    {
        return new
        {
            subtask.Id,
            subtask.TeamTaskId,
            subtask.Title,
            subtask.IsCompleted
        };
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeStatusRequest request)
    {
        if (HttpContext.Items["CurrentUser"] is not User currentUser)
            return Unauthorized(new { message = "User not identified." });

        var result = await _service.ChangeStatusAsync(id, request.Status, currentUser);
        if (result.Task == null)
            return StatusCode(result.StatusCode, new { message = result.Error });

        return Ok(ToResponse(result.Task));
    }

    [HttpGet("{id:int}/history")]
    public async Task<IActionResult> GetHistory(int id)
    {
        var history = await _service.GetHistoryAsync(id);
        if (history == null)
            return NotFound(new { message = "Task not found." });

        return Ok(history.Select(h => new
        {
            h.Id,
            h.TeamTaskId,
            h.ChangedById,
            ChangedByName = h.ChangedBy.Name,
            h.OldStatus,
            h.NewStatus,
            h.ChangedAt
        }));
    }
}
