using TeamTaskApi.Services;
using Microsoft.EntityFrameworkCore;
using TeamTaskApi.Data;
using TeamTaskApi.Middleware;

var benchmark = args.Contains("--benchmark");
var builder = WebApplication.CreateBuilder(args.Where(a => a != "--benchmark").ToArray());


builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState.Values.SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage);
        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(
            new { message = string.Join(" ", errors) });
    };
});
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ReportService>();
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    if (benchmark)
    {
        await ReportBenchmark.RunAsync(db, scope.ServiceProvider.GetRequiredService<ReportService>());
        return;
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "TeamTaskApi v1");
    });
}

app.UseHttpsRedirection();

app.UseMiddleware<CurrentUserMiddleware>();

app.UseAuthorization();

app.MapControllers();

app.Run();
