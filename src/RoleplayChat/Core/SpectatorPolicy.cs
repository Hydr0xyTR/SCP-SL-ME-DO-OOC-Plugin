using PlayerRoles;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Centralized spectator and role-eligibility enforcement shared across command execution,
    /// message distribution, and HUD rendering.
    /// </summary>
    public static class SpectatorPolicy
    {
        /// <summary>
        /// Returns true if the given role represents a spectator, overwatch, filmmaker, or unspawned state.
        /// </summary>
        public static bool IsSpectatorOrIneligibleRole(RoleTypeId roleType)
        {
            return roleType == RoleTypeId.Spectator
                || roleType == RoleTypeId.Overwatch
                || roleType == RoleTypeId.Filmmaker
                || roleType == RoleTypeId.None
                || roleType == RoleTypeId.Destroyed;
        }

        /// <summary>
        /// Returns true only when the player is connected and currently playing an active non-spectator role.
        /// </summary>
        public static bool CanUseAndViewRoleplayChat(PlayerSnapshot player)
        {
            if (player == null)
                return false;

            if (!player.IsConnected || string.IsNullOrEmpty(player.UserId))
                return false;

            if (player.IsDead || !player.IsAlive || player.IsOverwatchEnabled)
                return false;

            if (IsSpectatorOrIneligibleRole(player.RoleType))
                return false;

            return true;
        }
    }
}
