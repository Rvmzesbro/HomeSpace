using System.Collections.Concurrent;

namespace HomeSpaceApi.Services;

public sealed class UserPresenceService
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> _connections = new();

    public bool MarkOnline(Guid userId, string connectionId)
    {
        var userConnections = _connections.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>());
        userConnections[connectionId] = 0;
        return userConnections.Count == 1;
    }

    public bool MarkOffline(Guid userId, string connectionId)
    {
        if (!_connections.TryGetValue(userId, out var userConnections))
        {
            return false;
        }

        userConnections.TryRemove(connectionId, out _);
        if (!userConnections.IsEmpty)
        {
            return false;
        }

        _connections.TryRemove(userId, out _);
        return true;
    }

    public bool IsOnline(Guid userId)
    {
        return _connections.TryGetValue(userId, out var userConnections) && !userConnections.IsEmpty;
    }
}
