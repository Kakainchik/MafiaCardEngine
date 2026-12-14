namespace WebServer.Hubs
{
    public sealed class RoomConnectionTracker
    {
        private readonly object syncRoot = new();
        private readonly Dictionary<string, (long UserId, int RoomId)> connections = new();
        private readonly Dictionary<long, HashSet<string>> userConnections = new();

        public void Add(long userId, int roomId, string connectionId)
        {
            lock(syncRoot)
            {
                connections[connectionId] = (userId, roomId);
                if(!userConnections.TryGetValue(userId, out HashSet<string>? connectionIds))
                {
                    connectionIds = new HashSet<string>();
                    userConnections.Add(userId, connectionIds);
                }

                connectionIds.Add(connectionId);
            }
        }

        public bool Remove(string connectionId, out long userId, out int roomId, out bool isLastConnection)
        {
            lock(syncRoot)
            {
                if(!connections.Remove(connectionId, out var connection))
                {
                    userId = default;
                    roomId = default;
                    isLastConnection = false;
                    return false;
                }

                userId = connection.UserId;
                roomId = connection.RoomId;
                HashSet<string> connectionIds = userConnections[userId];
                connectionIds.Remove(connectionId);
                isLastConnection = connectionIds.Count == 0;
                if(isLastConnection)
                {
                    userConnections.Remove(userId);
                }

                return true;
            }
        }
    }
}
