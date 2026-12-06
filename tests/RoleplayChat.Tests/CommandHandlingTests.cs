using System;
using System.Globalization;
using System.Threading;
using CommandSystem;
using PlayerRoles;
using RoleplayChat.Commands;
using RoleplayChat.Core;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class CommandHandlingTests
    {
        [Theory]
        [InlineData("me", typeof(MeCommand))]
        [InlineData("ME", typeof(MeCommand))]
        [InlineData("Me", typeof(MeCommand))]
        [InlineData("do", typeof(DoCommand))]
        [InlineData("DO", typeof(DoCommand))]
        [InlineData("Do", typeof(DoCommand))]
        [InlineData("ooc", typeof(OocCommand))]
        [InlineData("OOC", typeof(OocCommand))]
        [InlineData("Ooc", typeof(OocCommand))]
        public void ClientCommandHandler_ResolvesCommandsCaseInsensitively(string inputCommand, Type expectedCommandType)
        {
            CultureInfo original = Thread.CurrentThread.CurrentCulture;
            try
            {
                // Ensure case-insensitive matching works even under tr-TR culture (I vs İ).
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                var handler = ClientCommandHandler.Create();
                handler.RegisterCommand(new MeCommand());
                handler.RegisterCommand(new DoCommand());
                handler.RegisterCommand(new OocCommand());

                bool found = handler.TryGetCommand(inputCommand, out ICommand resolved);
                Assert.True(found);
                Assert.IsType(expectedCommandType, resolved);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }

        [Fact]
        public void Commands_ExecuteThroughRoleplayChatServiceCorrectly()
        {
            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var service = new RoleplayChatService(new HudStyleOptions { CommandCooldownSeconds = 0f }, clock, scheduler, directory, hud);

            var active = TestPlayerDirectory.ActivePlayer("u1@steam", "Ahmet", RoleTypeId.ClassD, 1);
            var spectator = TestPlayerDirectory.SpectatorPlayer("u2@steam", "Izleyici", RoleTypeId.Spectator, 2);
            directory.SetPlayer(active);
            directory.SetPlayer(spectator);

            var meCmd = new MeCommand(service);
            var doCmd = new DoCommand(service);
            var oocCmd = new OocCommand(service);

            // Empty checks
            Assert.False(meCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(Array.Empty<string>()), service, out string meEmptyResp));
            Assert.Equal("Kullanım: .me Kapıya Yumruk Atar.", meEmptyResp);

            Assert.False(doCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(new[] { "   " }), service, out string doEmptyResp));
            Assert.Equal("Kullanım: .do Kapı Sağlam Görünüyor.", doEmptyResp);

            Assert.False(oocCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(Array.Empty<string>()), service, out string oocEmptyResp));
            Assert.Equal("Kullanım: .ooc Sunucuya Hoş Geldiniz!", oocEmptyResp);

            // Spectator blocked on all three commands
            Assert.False(meCmd.ExecuteWithSnapshot(spectator, new ArraySegment<string>(new[] { "test" }), service, out _));
            Assert.False(doCmd.ExecuteWithSnapshot(spectator, new ArraySegment<string>(new[] { "test" }), service, out _));
            Assert.False(oocCmd.ExecuteWithSnapshot(spectator, new ArraySegment<string>(new[] { "test" }), service, out _));
            Assert.Equal(0, service.ActiveMessageCount);

            // Valid commands from active player
            Assert.True(meCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(new[] { "Kapıya", "Yumruk", "Atar." }), service, out _));
            Assert.True(doCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(new[] { "Kapı", "Sağlam", "Görünüyor." }), service, out _));
            Assert.True(oocCmd.ExecuteWithSnapshot(active, new ArraySegment<string>(new[] { "Sunucuya", "Hoş", "Geldiniz!" }), service, out _));

            Assert.Equal(3, hud.RenderedByUser["u1@steam"].Count);
            Assert.False(hud.RenderedByUser.ContainsKey("u2@steam"));
        }
    }
}
