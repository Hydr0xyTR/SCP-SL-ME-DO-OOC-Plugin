using System;
using System.Collections.Generic;
using System.Linq;
using PlayerRoles;
using RoleplayChat.Core;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class RoleplayChatServiceTests
    {
        private static (RoleplayChatService Service, TestClock Clock, TestScheduler Scheduler, TestPlayerDirectory Directory, TestHudSurface Hud)
            CreateHarness(HudStyleOptions options = null)
        {
            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var service = new RoleplayChatService(options ?? new HudStyleOptions(), clock, scheduler, directory, hud);
            return (service, clock, scheduler, directory, hud);
        }

        [Theory]
        [InlineData(RoleplayMessageType.Me, "Kullanım: .me Kapıya Yumruk Atar.")]
        [InlineData(RoleplayMessageType.Do, "Kullanım: .do Kapı Sağlam Görünüyor.")]
        [InlineData(RoleplayMessageType.Ooc, "Kullanım: .ooc Sunucuya Hoş Geldiniz!")]
        public void EmptyOrWhitespaceMessages_AreRejectedWithUsageForSenderOnly(RoleplayMessageType type, string expectedUsage)
        {
            var (service, _, scheduler, directory, hud) = CreateHarness();
            var alice = TestPlayerDirectory.ActivePlayer("alice@steam", "Alice");
            var bob = TestPlayerDirectory.ActivePlayer("bob@steam", "Bob", netId: 2);
            directory.SetPlayer(alice);
            directory.SetPlayer(bob);

            CommandExecutionResult emptyResult = service.SubmitCommand(alice, type, string.Empty);
            CommandExecutionResult whitespaceResult = service.SubmitCommand(alice, type, "   \t  ");

            Assert.False(emptyResult.Success);
            Assert.Equal(expectedUsage, emptyResult.FeedbackMessage);
            Assert.False(whitespaceResult.Success);
            Assert.Equal(expectedUsage, whitespaceResult.FeedbackMessage);

            Assert.Equal(0, service.ActiveMessageCount);
            Assert.Empty(hud.RenderLog);
            Assert.Empty(scheduler.Scheduled);
        }

        [Fact]
        public void DefaultFiveSecondDuration_ExpiresEachMessageIndependentlyWithoutResettingOlderOnes()
        {
            var (service, clock, scheduler, directory, hud) = CreateHarness();
            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "Oyuncu1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "Oyuncu2", RoleTypeId.Scientist, 2);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);

            // t = 0: Message 1 sent (5s default -> expires at t = 5)
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Me, "Birinci mesaj").Success);
            // t = 3: Message 2 sent (5s default -> expires at t = 8; Message 1's expiry stays at t = 5!)
            clock.AdvanceSeconds(3);
            Assert.True(service.SubmitCommand(p2, RoleplayMessageType.Do, "İkinci mesaj").Success);

            Assert.Equal(2, hud.RenderedByUser["p1@steam"].Count);
            Assert.InRange(scheduler.Scheduled[0].DelaySeconds, 1.9f, 2.1f); // Next expiry in 2s (t = 5)

            // t = 5: Message 1 expires while Message 2 stays with 3s remaining!
            clock.AdvanceSeconds(2);
            scheduler.TriggerLatest();

            Assert.Single(hud.RenderedByUser["p1@steam"]);
            Assert.Equal("İkinci mesaj", hud.RenderedByUser["p1@steam"][0].SanitizedText);
            Assert.InRange(scheduler.Scheduled[0].DelaySeconds, 2.9f, 3.1f); // Next expiry at t = 8

            // t = 8: Message 2 expires and HUD clears cleanly!
            clock.AdvanceSeconds(3);
            scheduler.TriggerLatest();

            Assert.Equal(0, service.ActiveMessageCount);
            Assert.False(hud.RenderedByUser.ContainsKey("p1@steam"));
            Assert.Empty(scheduler.Scheduled);
        }

        [Fact]
        public void SequentialMessages_StackOldestTopToNewestBottom_AndExpireIndependently()
        {
            var options = new HudStyleOptions { MessageDurationSeconds = 8f, MaxMessages = 6 };
            var (service, clock, scheduler, directory, hud) = CreateHarness(options);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "Oyuncu1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "Oyuncu2", RoleTypeId.Scientist, 2);
            var p3 = TestPlayerDirectory.ActivePlayer("p3@steam", "Oyuncu3", RoleTypeId.FacilityGuard, 3);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);
            directory.SetPlayer(p3);

            // t = 0: Player 1 sends .me (expires at t = 8)
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Me, "Kapıya yaklaşır.").Success);
            // t = 3: Player 2 sends .do (expires at t = 11)
            clock.AdvanceSeconds(3);
            Assert.True(service.SubmitCommand(p2, RoleplayMessageType.Do, "Kapı kilitli görünüyor.").Success);
            // t = 5: Player 3 sends .ooc (expires at t = 13)
            clock.AdvanceSeconds(2);
            Assert.True(service.SubmitCommand(p3, RoleplayMessageType.Ooc, "Bir dakika bekleyin.").Success);

            IReadOnlyList<RoleplayMessage> p1Hud = hud.RenderedByUser["p1@steam"];
            Assert.Equal(3, p1Hud.Count);
            Assert.Equal("Kapıya yaklaşır.", p1Hud[0].SanitizedText);        // Oldest at top
            Assert.Equal("Kapı kilitli görünüyor.", p1Hud[1].SanitizedText);
            Assert.Equal("Bir dakika bekleyin.", p1Hud[2].SanitizedText);    // Newest at bottom

            // Advance to t = 8: Player 1's message expires; Players 2 & 3 remain!
            clock.AdvanceSeconds(3);
            scheduler.TriggerLatest();

            p1Hud = hud.RenderedByUser["p1@steam"];
            Assert.Equal(2, p1Hud.Count);
            Assert.Equal("Kapı kilitli görünüyor.", p1Hud[0].SanitizedText);
            Assert.Equal("Bir dakika bekleyin.", p1Hud[1].SanitizedText);
            Assert.Single(scheduler.Scheduled); // Next expiry at t = 11 (3s remaining)
            Assert.InRange(scheduler.Scheduled[0].DelaySeconds, 2.9f, 3.1f);

            // Advance to t = 11: Player 2's message expires; Player 3 remains!
            clock.AdvanceSeconds(3);
            scheduler.TriggerLatest();

            p1Hud = hud.RenderedByUser["p1@steam"];
            Assert.Single(p1Hud);
            Assert.Equal("Bir dakika bekleyin.", p1Hud[0].SanitizedText);

            // Advance to t = 13: Player 3's message expires; HUD cleared and NO timer left running!
            clock.AdvanceSeconds(2);
            scheduler.TriggerLatest();

            Assert.Equal(0, service.ActiveMessageCount);
            Assert.False(hud.RenderedByUser.ContainsKey("p1@steam"));
            Assert.Empty(scheduler.Scheduled);
        }

        [Fact]
        public void HighVolumeBurst_RespectsMaxMessagesWithoutCorruptingOrder()
        {
            var options = new HudStyleOptions { MaxMessages = 4, MessageDurationSeconds = 10f, CommandCooldownSeconds = 0f };
            var (service, clock, _, directory, hud) = CreateHarness(options);

            var sender = TestPlayerDirectory.ActivePlayer("s@steam", "Sender");
            directory.SetPlayer(sender);

            for (int i = 1; i <= 20; i++)
            {
                clock.AdvanceSeconds(0.05);
                Assert.True(service.SubmitCommand(sender, RoleplayMessageType.Me, $"Mesaj {i}").Success);
            }

            IReadOnlyList<RoleplayMessage> visible = hud.RenderedByUser["s@steam"];
            Assert.Equal(4, visible.Count);
            Assert.Equal(new[] { "Mesaj 17", "Mesaj 18", "Mesaj 19", "Mesaj 20" }, visible.Select(m => m.SanitizedText).ToArray());
        }

        [Fact]
        public void Spectators_CannotSendOrReceiveAnyCommands_AndClearedImmediatelyOnDeath()
        {
            var (service, clock, _, directory, hud) = CreateHarness(new HudStyleOptions { CommandCooldownSeconds = 0f });

            var alive1 = TestPlayerDirectory.ActivePlayer("a1@steam", "Alive1", RoleTypeId.ClassD, 1);
            var alive2 = TestPlayerDirectory.ActivePlayer("a2@steam", "Alive2", RoleTypeId.Scientist, 2);
            var spec = TestPlayerDirectory.SpectatorPlayer("spec@steam", "Spec", RoleTypeId.Spectator, 3);
            var overwatch = TestPlayerDirectory.SpectatorPlayer("ow@steam", "Overwatch", RoleTypeId.Overwatch, 4);

            directory.SetPlayer(alive1);
            directory.SetPlayer(alive2);
            directory.SetPlayer(spec);
            directory.SetPlayer(overwatch);

            // Spectator & Overwatch cannot send any of .me / .do / .ooc
            foreach (RoleplayMessageType type in new[] { RoleplayMessageType.Me, RoleplayMessageType.Do, RoleplayMessageType.Ooc })
            {
                Assert.False(service.SubmitCommand(spec, type, "Gizli mesaj").Success);
                Assert.False(service.SubmitCommand(overwatch, type, "Overwatch mesajı").Success);
            }

            Assert.Equal(0, service.ActiveMessageCount);

            // Alive1 sends all three types -> Alive2 sees all, Spectator & Overwatch NEVER receive them.
            Assert.True(service.SubmitCommand(alive1, RoleplayMessageType.Me, "Etrafa bakar.").Success);
            Assert.True(service.SubmitCommand(alive1, RoleplayMessageType.Do, "Oda sessiz.").Success);
            Assert.True(service.SubmitCommand(alive1, RoleplayMessageType.Ooc, "Selam!").Success);

            Assert.Equal(3, hud.RenderedByUser["a1@steam"].Count);
            Assert.Equal(3, hud.RenderedByUser["a2@steam"].Count);
            Assert.False(hud.RenderedByUser.ContainsKey("spec@steam"));
            Assert.False(hud.RenderedByUser.ContainsKey("ow@steam"));
            Assert.DoesNotContain(hud.RenderLog, r => r.UserId == "spec@steam" || r.UserId == "ow@steam");

            // Alive2 becomes Spectator mid-round -> Alive2's HUD is cleared immediately.
            clock.AdvanceSeconds(1);
            var alive2AsSpec = TestPlayerDirectory.SpectatorPlayer("a2@steam", "Alive2", RoleTypeId.Spectator, 2);
            directory.SetPlayer(alive2AsSpec);
            service.HandlePlayerBecameSpectator("a2@steam");

            Assert.False(hud.RenderedByUser.ContainsKey("a2@steam"));
            Assert.Contains("a2@steam", hud.ClearedUsers);
            Assert.False(service.SubmitCommand(alive2AsSpec, RoleplayMessageType.Ooc, "Öldüm").Success);

            // While Alive2 is Spectator, Alive1 sends another message -> Alive2 still never receives it.
            Assert.True(service.SubmitCommand(alive1, RoleplayMessageType.Me, "Kapıyı kapatır.").Success);
            Assert.False(hud.RenderedByUser.ContainsKey("a2@steam"));

            // Alive2 respawns into active role (NtfPrivate) -> can send & receive new messages again,
            // while messages sent while Spectator do not leak to them.
            var alive2Respawned = TestPlayerDirectory.ActivePlayer("a2@steam", "Alive2", RoleTypeId.NtfPrivate, 2);
            directory.SetPlayer(alive2Respawned);
            service.HandlePlayerBecameActive("a2@steam");

            Assert.Empty(service.GetVisibleMessagesForPlayer("a2@steam"));
            Assert.True(service.SubmitCommand(alive2Respawned, RoleplayMessageType.Do, "Kapı tekrar açıldı.").Success);
            Assert.Single(hud.RenderedByUser["a2@steam"]);
            Assert.Equal("Kapı tekrar açıldı.", hud.RenderedByUser["a2@steam"][0].SanitizedText);
        }

        [Fact]
        public void BecomingSpectator_ClearsAuthoredMessagesWhenConfigured()
        {
            var options = new HudStyleOptions { ClearPlayerMessagesOnSpectator = true };
            var (service, _, _, directory, hud) = CreateHarness(options);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "P1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "P2", RoleTypeId.ClassD, 2);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);

            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Me, "P1 eylemi").Success);
            Assert.True(service.SubmitCommand(p2, RoleplayMessageType.Do, "P2 durumu").Success);
            Assert.Equal(2, hud.RenderedByUser["p2@steam"].Count);

            // P1 dies and becomes Spectator -> P1's HUD cleared and P1's authored message removed, P2's message stays!
            directory.SetPlayer(TestPlayerDirectory.SpectatorPlayer("p1@steam", "P1"));
            service.HandlePlayerBecameSpectator("p1@steam");

            Assert.False(hud.RenderedByUser.ContainsKey("p1@steam"));
            Assert.Single(hud.RenderedByUser["p2@steam"]);
            Assert.Equal("P2 durumu", hud.RenderedByUser["p2@steam"][0].SanitizedText);
        }

        [Fact]
        public void DisconnectCleanup_RemovesCooldownsAndRecipientReferences()
        {
            var options = new HudStyleOptions { CommandCooldownSeconds = 2f };
            var (service, _, _, directory, hud) = CreateHarness(options);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "P1");
            directory.SetPlayer(p1);
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Ooc, "Test").Success);
            Assert.True(service.HasCooldownEntry("p1@steam"));
            Assert.True(service.HasTrackedHud("p1@steam"));

            directory.RemovePlayer("p1@steam");
            service.HandlePlayerLeft("p1@steam");

            Assert.False(service.HasCooldownEntry("p1@steam"));
            Assert.False(service.HasTrackedHud("p1@steam"));
            Assert.Contains("p1@steam", hud.DisconnectedUsers);
        }

        [Fact]
        public void SharedThreeSecondCooldown_EnforcesPerPlayerDynamicCountdownAcrossAllCommands()
        {
            var (service, clock, _, directory, hud) = CreateHarness();
            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "Oyuncu1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "Oyuncu2", RoleTypeId.Scientist, 2);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);

            // Empty messages must NEVER trigger cooldown
            Assert.False(service.SubmitCommand(p1, RoleplayMessageType.Me, "   ").Success);
            Assert.False(service.HasCooldownEntry("p1@steam"));

            // t = 0: Player 1 sends .do -> succeeds immediately after empty message
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Do, "Selam").Success);
            Assert.True(service.HasCooldownEntry("p1@steam"));

            // t = 0: Player 1 sends .me immediately -> blocked with 3s dynamic warning; HUD untouched
            CommandExecutionResult atZero = service.SubmitCommand(p1, RoleplayMessageType.Me, "Selam");
            Assert.False(atZero.Success);
            Assert.Equal("Bir mesaj daha göndermek için 3 saniye beklemelisin.", atZero.FeedbackMessage);
            Assert.Equal(1, service.ActiveMessageCount);

            // Cooldown is independent per player: Player 2 can send immediately at t = 0
            Assert.True(service.SubmitCommand(p2, RoleplayMessageType.Ooc, "Merhaba").Success);

            // t = 1.2: Player 1 tries .ooc -> 1.8s remaining -> ceiling = 2 seconds
            clock.AdvanceSeconds(1.2);
            CommandExecutionResult atOnePointTwo = service.SubmitCommand(p1, RoleplayMessageType.Ooc, "Bekle");
            Assert.False(atOnePointTwo.Success);
            Assert.Equal("Bir mesaj daha göndermek için 2 saniye beklemelisin.", atOnePointTwo.FeedbackMessage);

            // t = 2.5: Player 1 tries .do -> 0.5s remaining -> ceiling = 1 second
            clock.AdvanceSeconds(1.3);
            CommandExecutionResult atTwoPointFive = service.SubmitCommand(p1, RoleplayMessageType.Do, "Az kaldı");
            Assert.False(atTwoPointFive.Success);
            Assert.Equal("Bir mesaj daha göndermek için 1 saniye beklemelisin.", atTwoPointFive.FeedbackMessage);

            // t = 3.05: Cooldown elapsed -> Player 1 sends .me cleanly and stacks below existing messages
            clock.AdvanceSeconds(0.55);
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Me, "Selam").Success);

            IReadOnlyList<RoleplayMessage> rendered = hud.RenderedByUser["p1@steam"];
            Assert.Equal(3, rendered.Count);
            Assert.Equal(RoleplayMessageType.Do, rendered[0].Type);
            Assert.Equal(RoleplayMessageType.Ooc, rendered[1].Type);
            Assert.Equal(RoleplayMessageType.Me, rendered[2].Type);
        }

        [Fact]
        public void OocThenDoThenMe_BuildsSingleCentralHudContentWithSeparateLinesAndCleanExpiryReflow()
        {
            var style = new HudStyleOptions();
            var (service, clock, scheduler, directory, hud) = CreateHarness(style);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "Oyuncu1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "Oyuncu2", RoleTypeId.Scientist, 2);
            var p3 = TestPlayerDirectory.ActivePlayer("p3@steam", "Oyuncu3", RoleTypeId.FacilityGuard, 3);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);
            directory.SetPlayer(p3);

            // 1. t = 0: Player 1 sends .ooc Selam
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Ooc, "Selam").Success);
            string centralStage1 = HudFormatter.BuildCentralHudContent(hud.RenderedByUser["p1@steam"], style);
            Assert.Single(centralStage1.Split('\n'));
            Assert.Contains("<color=#C96B72>OOC</color>", centralStage1);

            // Cooldown (3s) blocks Player 1 from immediately sending .do Selam, but allows after 3.1s while .ooc is still active (5s)
            Assert.False(service.SubmitCommand(p1, RoleplayMessageType.Do, "Selam").Success);
            clock.AdvanceSeconds(3.1);
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Do, "Selam").Success);

            // 2-3. Both .ooc Selam and .do Selam must exist on separate real lines inside one centralized HUD block
            string centralStage2 = HudFormatter.BuildCentralHudContent(hud.RenderedByUser["p1@steam"], style);
            string[] stage2Lines = centralStage2.Split('\n');
            Assert.Equal(2, stage2Lines.Length);
            Assert.Contains("<b><color=#C96B72>OOC</color></b>  <color=#F1F3F5>Selam</color>", stage2Lines[0]);
            Assert.Contains("<b><color=#B39DDB>DO</color></b>  <color=#F1F3F5>Selam</color>", stage2Lines[1]);

            IReadOnlyList<HudLineSlot> stage2Slots = HudFormatter.BuildPositionedSlots(hud.RenderedByUser["p1@steam"], style);
            Assert.Equal(2, stage2Slots.Count);
            Assert.Equal(825, stage2Slots[0].YCoordinate);
            Assert.Equal(860, stage2Slots[1].YCoordinate);

            // 4-5. Concurrent player sends .me Selam while .ooc + .do are both on screen -> all 3 occupy distinct lines
            clock.AdvanceSeconds(0.5); // t = 3.6
            Assert.True(service.SubmitCommand(p2, RoleplayMessageType.Me, "Selam").Success);

            foreach (string uid in new[] { "p1@steam", "p2@steam", "p3@steam" })
            {
                string centralStage3 = HudFormatter.BuildCentralHudContent(hud.RenderedByUser[uid], style);
                string[] stage3Lines = centralStage3.Split('\n');
                Assert.Equal(3, stage3Lines.Length);
                Assert.Contains("<b><color=#C96B72>OOC</color></b>", stage3Lines[0]);
                Assert.Contains("<b><color=#B39DDB>DO</color></b>", stage3Lines[1]);
                Assert.Contains("<b><color=#56B4E9>ME</color></b>", stage3Lines[2]);

                IReadOnlyList<HudLineSlot> slots3 = HudFormatter.BuildPositionedSlots(hud.RenderedByUser[uid], style);
                Assert.Equal(new[] { 790, 825, 860 }, slots3.Select(s => s.YCoordinate).ToArray());
            }

            // 6. t = 5.0: First message (.ooc Selam) expires -> only .ooc disappears, .do and .me reflow cleanly
            clock.AdvanceSeconds(1.4);
            scheduler.TriggerLatest();

            string centralAfterFirstExpiry = HudFormatter.BuildCentralHudContent(hud.RenderedByUser["p1@steam"], style);
            string[] stage4Lines = centralAfterFirstExpiry.Split('\n');
            Assert.Equal(2, stage4Lines.Length);
            Assert.Contains("<b><color=#B39DDB>DO</color></b>", stage4Lines[0]);
            Assert.Contains("<b><color=#56B4E9>ME</color></b>", stage4Lines[1]);
            Assert.Equal(new[] { 825, 860 }, HudFormatter.BuildPositionedSlots(hud.RenderedByUser["p1@steam"], style).Select(s => s.YCoordinate).ToArray());
        }
    }
}
