using System;
using System.Collections.Generic;
using Exiled.API.Features;
using Hints;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    /// <summary>
    /// Fallback HUD backend using EXILED's native <see cref="Player.ShowHint(string, HintEffect[], float)"/>
    /// when HintServiceMeow is not installed on the server.
    /// </summary>
    internal sealed class NativeHintHudBackend : IHudSurface
    {
        private static readonly HintEffect[] NoEffects = Array.Empty<HintEffect>();

        public void RenderHud(string userId, IReadOnlyList<RoleplayMessage> orderedMessages, HudStyleOptions style, float remainingSeconds)
        {
            Player player = ExiledPlayerDirectory.FindOnlinePlayer(userId);
            if (player == null || !player.IsConnected)
                return;

            string payload = HudFormatter.BuildNativeHintPayload(orderedMessages, style);
            if (string.IsNullOrEmpty(payload))
            {
                ClearHud(userId);
                return;
            }

            try
            {
                float duration = Math.Max(0.5f, remainingSeconds + 0.35f);
                player.ShowHint(payload, NoEffects, duration);
            }
            catch (Exception ex)
            {
                Log.Debug($"[RoleplayChat] NativeHint render error for {userId}: {ex.Message}");
            }
        }

        public void ClearHud(string userId)
        {
            Player player = ExiledPlayerDirectory.FindOnlinePlayer(userId);
            if (player == null || !player.IsConnected)
                return;

            ClearPlayerHint(player);
        }

        public void ClearAll()
        {
            foreach (Player player in Player.List)
            {
                if (player == null || !player.IsConnected)
                    continue;

                ClearPlayerHint(player);
            }
        }

        public void OnPlayerDisconnected(string userId)
        {
            // No cached state held per player.
        }

        private static void ClearPlayerHint(Player player)
        {
            try
            {
                player.ShowHint(" ", NoEffects, 0.01f);
            }
            catch (Exception ex)
            {
                Log.Debug($"[RoleplayChat] NativeHint clear error: {ex.Message}");
            }
        }
    }
}
