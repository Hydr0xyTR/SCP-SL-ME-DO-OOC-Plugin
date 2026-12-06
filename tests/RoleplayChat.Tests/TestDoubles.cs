using System;
using System.Collections.Generic;
using System.Linq;
using PlayerRoles;
using RoleplayChat.Core;

namespace RoleplayChat.Tests
{
    internal sealed class TestClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);

        public void AdvanceSeconds(double seconds)
        {
            UtcNow = UtcNow.AddSeconds(seconds);
        }
    }

    internal sealed class TestScheduler : IScheduler
    {
        public readonly List<(float DelaySeconds, Action Callback)> Scheduled = new List<(float, Action)>();
        public int CancelCount { get; private set; }

        public void ScheduleOnce(float delaySeconds, Action callback)
        {
            Scheduled.Add((delaySeconds, callback));
        }

        public void CancelAll()
        {
            CancelCount++;
            Scheduled.Clear();
        }

        public void TriggerLatest()
        {
            if (Scheduled.Count == 0)
                return;

            Action cb = Scheduled[Scheduled.Count - 1].Callback;
            Scheduled.Clear();
            cb();
        }
    }

    internal sealed class TestPlayerDirectory : IPlayerDirectory
    {
        public readonly Dictionary<string, PlayerSnapshot> Players = new Dictionary<string, PlayerSnapshot>(StringComparer.Ordinal);

        public void SetPlayer(PlayerSnapshot snapshot)
        {
            Players[snapshot.UserId] = snapshot;
        }

        public void RemovePlayer(string userId)
        {
            Players.Remove(userId);
        }

        public IReadOnlyList<PlayerSnapshot> GetAllPlayers()
        {
            return Players.Values.ToList();
        }

        public PlayerSnapshot GetPlayer(string userId)
        {
            return Players.TryGetValue(userId, out PlayerSnapshot snapshot) ? snapshot : null;
        }

        public static PlayerSnapshot ActivePlayer(string userId, string name, RoleTypeId role = RoleTypeId.ClassD, int netId = 1)
        {
            return new PlayerSnapshot(userId, netId, name, true, true, false, false, role);
        }

        public static PlayerSnapshot SpectatorPlayer(string userId, string name, RoleTypeId role = RoleTypeId.Spectator, int netId = 2)
        {
            return new PlayerSnapshot(userId, netId, name, true, false, true, role == RoleTypeId.Overwatch, role);
        }
    }

    internal sealed class TestHudSurface : IHudSurface
    {
        public readonly Dictionary<string, IReadOnlyList<RoleplayMessage>> RenderedByUser =
            new Dictionary<string, IReadOnlyList<RoleplayMessage>>(StringComparer.Ordinal);

        public readonly List<(string UserId, int MessageCount, float RemainingSeconds)> RenderLog =
            new List<(string, int, float)>();

        public readonly List<string> ClearedUsers = new List<string>();
        public readonly List<string> DisconnectedUsers = new List<string>();
        public int ClearAllCount { get; private set; }

        public void RenderHud(string userId, IReadOnlyList<RoleplayMessage> orderedMessages, HudStyleOptions style, float remainingSeconds)
        {
            var copy = orderedMessages.ToList();
            RenderedByUser[userId] = copy;
            RenderLog.Add((userId, copy.Count, remainingSeconds));
        }

        public void ClearHud(string userId)
        {
            RenderedByUser.Remove(userId);
            ClearedUsers.Add(userId);
        }

        public void ClearAll()
        {
            RenderedByUser.Clear();
            ClearAllCount++;
        }

        public void OnPlayerDisconnected(string userId)
        {
            RenderedByUser.Remove(userId);
            DisconnectedUsers.Add(userId);
        }
    }
}
