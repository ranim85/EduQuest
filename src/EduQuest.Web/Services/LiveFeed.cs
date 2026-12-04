using EduQuest.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

namespace EduQuest.Web.Services;

/// <summary>
/// SignalR connection to /hubs/live for the adults' dashboards. Keeps the last events in memory, reconnects
/// automatically and degrades silently (the dashboards still work without real time).
/// </summary>
public sealed class LiveFeed(AuthSession auth, Uri baseAddress) : IAsyncDisposable
{
    public const int MaxEvents = 30;

    private readonly List<LiveEventDto> _events = [];
    private HubConnection? _connection;

    public IReadOnlyList<LiveEventDto> Events => _events;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public event Action? Changed;

    public async Task StartAsync()
    {
        if (_connection is not null || auth.Token is null) return;

        _connection = new HubConnectionBuilder()
            .WithUrl(new Uri(baseAddress, "hubs/live"), o => o.AccessTokenProvider = () => Task.FromResult<string?>(auth.Token))
            .WithAutomaticReconnect()
            .Build();

        _connection.On<LiveEventDto>("LiveEvent", e =>
        {
            _events.Insert(0, e);
            if (_events.Count > MaxEvents) _events.RemoveAt(_events.Count - 1);
            Changed?.Invoke();
        });
        _connection.Reconnected += _ => { Changed?.Invoke(); return Task.CompletedTask; };
        _connection.Reconnecting += _ => { Changed?.Invoke(); return Task.CompletedTask; };
        _connection.Closed += _ => { Changed?.Invoke(); return Task.CompletedTask; };

        try
        {
            await _connection.StartAsync();
        }
        catch (Exception)
        {
            // Offline or hub unavailable: the feed simply stays empty.
        }
        Changed?.Invoke();
    }

    public async Task StopAsync()
    {
        if (_connection is null) return;
        try { await _connection.DisposeAsync(); } catch (Exception) { }
        _connection = null;
        _events.Clear();
        Changed?.Invoke();
    }

    public ValueTask DisposeAsync() => new(StopAsync());
}
