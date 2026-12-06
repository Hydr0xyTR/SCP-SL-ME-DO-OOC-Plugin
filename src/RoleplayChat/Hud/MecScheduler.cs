using System;
using MEC;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    /// <summary>
    /// Schedules a single delayed expiration callback using MEC without running an idle polling loop.
    /// </summary>
    internal sealed class MecScheduler : IScheduler
    {
        private CoroutineHandle _activeHandle;

        public void ScheduleOnce(float delaySeconds, Action callback)
        {
            CancelAll();

            if (callback == null)
                return;

            float safeDelay = delaySeconds < 0.05f ? 0.05f : delaySeconds;
            _activeHandle = Timing.CallDelayed(safeDelay, callback);
        }

        public void CancelAll()
        {
            if (_activeHandle.IsRunning)
            {
                Timing.KillCoroutines(_activeHandle);
            }

            _activeHandle = default;
        }
    }
}
