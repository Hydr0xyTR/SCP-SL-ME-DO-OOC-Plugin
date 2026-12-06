using System;
using System.Collections.Generic;
using Exiled.API.Enums;
using Exiled.API.Features;
using PlayerRoles;
using RoleplayChat.Core;

namespace RoleplayChat.Hud
{
    /// <summary>
    /// Bridges EXILED's live <see cref="Player"/> list to <see cref="IPlayerDirectory"/> snapshots.
    /// </summary>
    internal sealed class ExiledPlayerDirectory : IPlayerDirectory
    {
        public static string GetCanonicalUserId(Player player)
        {
            if (player == null)
                return string.Empty;

            return !string.IsNullOrWhiteSpace(player.UserId)
                ? player.UserId
                : $"net:{player.Id}";
        }

        public static string ResolveDisplayName(Player player)
        {
            if (player == null)
                return "Unknown";

            try
            {
                if (!string.IsNullOrWhiteSpace(player.CustomName))
                    return player.CustomName;
                if (!string.IsNullOrWhiteSpace(player.DisplayNickname))
                    return player.DisplayNickname;
                if (!string.IsNullOrWhiteSpace(player.Nickname))
                    return player.Nickname;
            }
            catch
            {
                // Ignore transient property read errors on disconnecting players.
            }

            return !string.IsNullOrWhiteSpace(player.Nickname) ? player.Nickname : "Unknown";
        }

        public static PlayerSnapshot ToSnapshot(Player player)
        {
            if (player == null)
                return null;

            bool isConnected = false;
            bool isAlive = false;
            bool isDead = true;
            bool isOverwatch = false;
            RoleTypeId roleType = RoleTypeId.None;
            float px = 0f, py = 0f, pz = 0f;

            try
            {
                isConnected = player.IsConnected;
                isOverwatch = player.IsOverwatchEnabled;
                if (player.Role != null)
                {
                    roleType = player.Role.Type;
                    isDead = player.IsDead || player.Role.Team == Team.Dead;
                }
                else
                {
                    isDead = player.IsDead;
                }

                isAlive = player.IsAlive && !isDead;

                if (isConnected && player.GameObject != null)
                {
                    var pos = player.Position;
                    px = pos.x;
                    py = pos.y;
                    pz = pos.z;
                }
            }
            catch
            {
                isConnected = false;
                isAlive = false;
                isDead = true;
            }

            return new PlayerSnapshot(
                GetCanonicalUserId(player),
                player.Id,
                ResolveDisplayName(player),
                isConnected,
                isAlive,
                isDead,
                isOverwatch,
                roleType,
                px,
                py,
                pz);
        }

        public static Player FindOnlinePlayer(string userId)
        {
            if (string.IsNullOrEmpty(userId))
                return null;

            foreach (Player player in Player.List)
            {
                if (player == null || !player.IsConnected)
                    continue;

                if (string.Equals(GetCanonicalUserId(player), userId, StringComparison.Ordinal))
                    return player;
            }

            return null;
        }

        public IReadOnlyList<PlayerSnapshot> GetAllPlayers()
        {
            var snapshots = new List<PlayerSnapshot>();
            foreach (Player player in Player.List)
            {
                if (player == null || !player.IsConnected)
                    continue;

                snapshots.Add(ToSnapshot(player));
            }

            return snapshots;
        }

        public PlayerSnapshot GetPlayer(string userId)
        {
            Player player = FindOnlinePlayer(userId);
            return player != null ? ToSnapshot(player) : null;
        }
    }
}
