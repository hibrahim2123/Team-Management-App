using Microsoft.AspNetCore.SignalR;
using RealtimeTeamManagement.Api.Models;
using RealtimeTeamManagement.Api.Services;

namespace RealtimeTeamManagement.Api.Hubs;

public interface ITaskBoardClient
{
    Task BoardUpdated(TaskBoardResponse board);
}

public sealed class TaskBoardHub(TaskBoardService taskBoardService) : Hub<ITaskBoardClient>
{
    public override async Task OnConnectedAsync()
    {
        await Clients.Caller.BoardUpdated(taskBoardService.GetBoard());
        await base.OnConnectedAsync();
    }
}