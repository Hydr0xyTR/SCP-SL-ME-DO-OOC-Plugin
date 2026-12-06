using System;
using System.Collections.Generic;

namespace RoleplayChat.Core
{
    public interface IClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }

    public interface IScheduler
    {
        void ScheduleOnce(float delaySeconds, Action callback);
        void CancelAll();
    }

    public interface IPlayerDirectory
    {
        IReadOnlyList<PlayerSnapshot> GetAllPlayers();
        PlayerSnapshot GetPlayer(string userId);
    }

    public interface IHudSurface
    {
        void RenderHud(string userId, IReadOnlyList<RoleplayMessage> orderedMessages, HudStyleOptions style, float remainingSeconds);
        void ClearHud(string userId);
        void ClearAll();
        void OnPlayerDisconnected(string userId);
    }
}
