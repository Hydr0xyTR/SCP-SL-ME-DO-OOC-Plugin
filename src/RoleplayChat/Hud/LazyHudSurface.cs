using System;
using System.Collections.Generic;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    /// <summary>
    /// Lazily resolves the configured HUD backend so plugin load order never prevents
    /// HintServiceMeow auto-detection.
    /// </summary>
    internal sealed class LazyHudSurface : IHudSurface
    {
        private readonly Func<HudBackendMode> _modeProvider;
        private readonly object _lock = new object();
        private IHudSurface _inner;

        public LazyHudSurface(Func<HudBackendMode> modeProvider)
        {
            _modeProvider = modeProvider ?? throw new ArgumentNullException(nameof(modeProvider));
        }

        public void RenderHud(string userId, IReadOnlyList<RoleplayMessage> orderedMessages, HudStyleOptions style, float remainingSeconds)
        {
            GetBackend().RenderHud(userId, orderedMessages, style, remainingSeconds);
        }

        public void ClearHud(string userId)
        {
            GetBackend().ClearHud(userId);
        }

        public void ClearAll()
        {
            if (_inner != null)
            {
                _inner.ClearAll();
            }
        }

        public void OnPlayerDisconnected(string userId)
        {
            if (_inner != null)
            {
                _inner.OnPlayerDisconnected(userId);
            }
        }

        public void ResetBackend()
        {
            lock (_lock)
            {
                _inner?.ClearAll();
                _inner = null;
            }
        }

        private IHudSurface GetBackend()
        {
            if (_inner != null)
                return _inner;

            lock (_lock)
            {
                if (_inner == null)
                {
                    _inner = HudBackendResolver.Resolve(_modeProvider());
                }

                return _inner;
            }
        }
    }
}
