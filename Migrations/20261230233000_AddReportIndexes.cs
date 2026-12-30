using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamTaskApi.Migrations;

public partial class AddReportIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Tasks_AssigneeId", table: "Tasks");
        migrationBuilder.CreateIndex(name: "IX_Tasks_AssigneeId_Status", table: "Tasks", columns: new[] { "AssigneeId", "Status" });
        migrationBuilder.CreateIndex(name: "IX_StatusHistories_NewStatus_ChangedAt_TeamTaskId", table: "StatusHistories", columns: new[] { "NewStatus", "ChangedAt", "TeamTaskId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Tasks_AssigneeId_Status", table: "Tasks");
        migrationBuilder.DropIndex(name: "IX_StatusHistories_NewStatus_ChangedAt_TeamTaskId", table: "StatusHistories");
        migrationBuilder.CreateIndex(name: "IX_Tasks_AssigneeId", table: "Tasks", column: "AssigneeId");
    }
}
