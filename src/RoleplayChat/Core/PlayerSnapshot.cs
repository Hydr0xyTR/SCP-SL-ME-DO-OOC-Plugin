using PlayerRoles;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Immutable point-in-time snapshot of a player's state used for spectator filtering and HUD rendering.
    /// </summary>
    public sealed class PlayerSnapshot
    {
        public PlayerSnapshot(
            string userId,
            int networkId,
            string displayName,
            bool isConnected,
            bool isAlive,
            bool isDead,
            bool isOverwatchEnabled,
            RoleTypeId roleType,
            float positionX = 0f,
            float positionY = 0f,
            float positionZ = 0f)
        {
            UserId = userId ?? string.Empty;
            NetworkId = networkId;
            DisplayName = displayName ?? "Unknown";
            IsConnected = isConnected;
            IsAlive = isAlive;
            IsDead = isDead;
            IsOverwatchEnabled = isOverwatchEnabled;
            RoleType = roleType;
            PositionX = positionX;
            PositionY = positionY;
            PositionZ = positionZ;
        }

        public string UserId { get; }
        public int NetworkId { get; }
        public string DisplayName { get; }
        public bool IsConnected { get; }
        public bool IsAlive { get; }
        public bool IsDead { get; }
        public bool IsOverwatchEnabled { get; }
        public RoleTypeId RoleType { get; }
        public float PositionX { get; }
        public float PositionY { get; }
        public float PositionZ { get; }

        public float DistanceSquaredTo(float x, float y, float z)
        {
            float dx = PositionX - x;
            float dy = PositionY - y;
            float dz = PositionZ - z;
            return (dx * dx) + (dy * dy) + (dz * dz);
        }
    }
}
