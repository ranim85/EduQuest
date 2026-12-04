using EduQuest.Application.Abstractions;
using EduQuest.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EduQuest.Api.Hubs;

/// <summary>Strongly-typed client contract: the browser only ever receives these calls.</summary>
public interface ILiveClient
{
    Task LiveEvent(LiveEventDto liveEvent);
}

/// <summary>
/// Real-time channel for parents and teachers (/hubs/live). Each connection joins the group of its own account,
/// so an adult only ever receives events about the children of that account. Clients cannot send anything.
/// </summary>
[Authorize]
public sealed class LiveHub : Hub<ILiveClient>
{
    public const string Path = "/hubs/live";

    public static string GroupOf(Guid accountId) => $"account:{accountId:N}";

    public override async Task OnConnectedAsync()
    {
        if (Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var accountId))
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(accountId));
        else
            Context.Abort();
        await base.OnConnectedAsync();
    }
}

/// <summary>Adapter from the Application port to SignalR. Failures never break the game flow.</summary>
public sealed class SignalRAccountNotifier(IHubContext<LiveHub, ILiveClient> hub, ILogger<SignalRAccountNotifier> logger)
    : IAccountNotifier
{
    public async Task NotifyAsync(Guid accountId, LiveEventDto liveEvent, CancellationToken ct)
    {
        try
        {
            await hub.Clients.Group(LiveHub.GroupOf(accountId)).LiveEvent(liveEvent);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Live event {Kind} could not be pushed", liveEvent.Kind);
        }
    }
}
