using PlayerRoles;
using RoleplayChat.Core;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class SpectatorPolicyTests
    {
        [Theory]
        [InlineData(RoleTypeId.Spectator)]
        [InlineData(RoleTypeId.Overwatch)]
        [InlineData(RoleTypeId.Filmmaker)]
        [InlineData(RoleTypeId.None)]
        [InlineData(RoleTypeId.Destroyed)]
        public void SpectatorAndInactiveRoles_AreBlocked(RoleTypeId role)
        {
            var snapshot = new PlayerSnapshot("u1@steam", 1, "SpecUser", true, false, true, role == RoleTypeId.Overwatch, role);
            Assert.False(SpectatorPolicy.CanUseAndViewRoleplayChat(snapshot));
            Assert.True(SpectatorPolicy.IsSpectatorOrIneligibleRole(role));
        }

        [Theory]
        [InlineData(RoleTypeId.ClassD)]
        [InlineData(RoleTypeId.Scientist)]
        [InlineData(RoleTypeId.FacilityGuard)]
        [InlineData(RoleTypeId.NtfPrivate)]
        [InlineData(RoleTypeId.ChaosConscript)]
        [InlineData(RoleTypeId.Scp049)]
        [InlineData(RoleTypeId.Scp079)]
        [InlineData(RoleTypeId.Tutorial)]
        public void ActiveRoles_AreAllowed(RoleTypeId role)
        {
            var snapshot = new PlayerSnapshot("u1@steam", 1, "ActiveUser", true, true, false, false, role);
            Assert.True(SpectatorPolicy.CanUseAndViewRoleplayChat(snapshot));
            Assert.False(SpectatorPolicy.IsSpectatorOrIneligibleRole(role));
        }

        [Fact]
        public void DisconnectedOrDeadOrOverwatchFlagged_AreBlocked()
        {
            Assert.False(SpectatorPolicy.CanUseAndViewRoleplayChat(null));
            Assert.False(SpectatorPolicy.CanUseAndViewRoleplayChat(
                new PlayerSnapshot("u1", 1, "DC", false, true, false, false, RoleTypeId.ClassD)));
            Assert.False(SpectatorPolicy.CanUseAndViewRoleplayChat(
                new PlayerSnapshot("u1", 1, "Dead", true, true, true, false, RoleTypeId.ClassD)));
            Assert.False(SpectatorPolicy.CanUseAndViewRoleplayChat(
                new PlayerSnapshot("u1", 1, "OW", true, true, false, true, RoleTypeId.Tutorial)));
        }
    }
}
