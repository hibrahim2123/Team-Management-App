using Microsoft.AspNetCore.SignalR;
using System.Text.Json.Serialization;
using RealtimeTeamManagement.Api.Hubs;
using RealtimeTeamManagement.Api.Models;
using RealtimeTeamManagement.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddSignalR();
builder.Services.AddSingleton<TaskBoardService>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("frontend");

var tasks = app.MapGroup("/api/tasks");

tasks.MapGet("/", (TaskBoardService taskBoardService) =>
{
    return Results.Ok(taskBoardService.GetBoard());
})
.WithName("GetTaskBoard");

tasks.MapPost("/", async (
    CreateTaskRequest request,
    TaskBoardService taskBoardService,
    IHubContext<TaskBoardHub, ITaskBoardClient> hubContext) =>
{
    var createdTask = taskBoardService.AddTask(request);
    var board = taskBoardService.GetBoard();

    await hubContext.Clients.All.BoardUpdated(board);

    return Results.Created($"/api/tasks/{createdTask.Id}", createdTask);
})
.WithName("CreateTask");

tasks.MapPatch("/{taskId:guid}/status", async (
    Guid taskId,
    MoveTaskRequest request,
    TaskBoardService taskBoardService,
    IHubContext<TaskBoardHub, ITaskBoardClient> hubContext) =>
{
    var updatedTask = taskBoardService.MoveTask(taskId, request);

    if (updatedTask is null)
    {
        return Results.NotFound();
    }

    var board = taskBoardService.GetBoard();
    await hubContext.Clients.All.BoardUpdated(board);

    return Results.Ok(updatedTask);
})
.WithName("MoveTask");

app.MapHub<TaskBoardHub>("/hubs/task-board");

app.Run();
