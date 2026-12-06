using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using CommandSystem;
using PlayerRoles;
using RoleplayChat.Commands;
using RoleplayChat.Core;
using RoleplayChat.Hud;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class EdgeCaseAndMetadataTests
    {
        [Fact]
        public void PluginMetadata_MatchesTargetExiled9152AndAuthorHydroxy()
        {
            var plugin = new Plugin();
            Assert.Equal("RoleplayChat", plugin.Name);
            Assert.Equal("Hydr0xy", plugin.Author);
            Assert.Equal("roleplay_chat", plugin.Prefix);
            Assert.Equal(new Version(1, 0, 0), plugin.Version);
            Assert.Equal(new Version(9, 15, 2), plugin.RequiredExiledVersion);
        }

        [Theory]
        [InlineData(typeof(MeCommand), "me")]
        [InlineData(typeof(DoCommand), "do")]
        [InlineData(typeof(OocCommand), "ooc")]
        public void RoleplayCommands_AreDecoratedWithClientCommandHandlerAttribute(Type cmdType, string expectedCommandName)
        {
            CustomAttributeData attrData = CustomAttributeData.GetCustomAttributes(cmdType)
                .FirstOrDefault(a => a.AttributeType == typeof(CommandHandlerAttribute));
            Assert.NotNull(attrData);
            Assert.Equal(typeof(ClientCommandHandler), attrData.ConstructorArguments[0].Value);

            var instance = (ICommand)Activator.CreateInstance(cmdType);
            Assert.Equal(expectedCommandName, instance.Command);
        }

        [Fact]
        public void ClearPlayerMessagesOnSpectatorFalse_ClearsSpectatorHudWhileKeepingAlivePlayersHud()
        {
            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var service = new RoleplayChatService(
                new HudStyleOptions { ClearPlayerMessagesOnSpectator = false },
                clock,
                scheduler,
                directory,
                hud);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "P1", RoleTypeId.ClassD, 1);
            var p2 = TestPlayerDirectory.ActivePlayer("p2@steam", "P2", RoleTypeId.Scientist, 2);
            directory.SetPlayer(p1);
            directory.SetPlayer(p2);

            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Me, "Son hareketini yapar.").Success);

            directory.SetPlayer(TestPlayerDirectory.SpectatorPlayer("p1@steam", "P1"));
            service.HandlePlayerBecameSpectator("p1@steam");

            Assert.False(hud.RenderedByUser.ContainsKey("p1@steam"));
            Assert.Contains("p1@steam", hud.ClearedUsers);
            Assert.Single(hud.RenderedByUser["p2@steam"]);
        }

        [Fact]
        public void NativeHintPayload_NeverAssignsDuplicateVOffsetsAcrossMultiLineMessages()
        {
            var style = new HudStyleOptions { MaxCharsPerLine = 36, FontSize = 18, LineSpacing = 6f };
            var now = DateTime.UtcNow;
            var messages = new List<RoleplayMessage>
            {
                new RoleplayMessage(1, "u1", "Oyuncu1", RoleplayMessageType.Me, "Bu uzun bir birinci mesajdır ve birden fazla satıra sarılacaktır.", now, now.AddSeconds(8), new[] { "u1" }),
                new RoleplayMessage(2, "u2", "Oyuncu2", RoleplayMessageType.Do, "İkinci mesaj da altta ayrı satırda görünmelidir.", now.AddSeconds(1), now.AddSeconds(9), new[] { "u1" })
            };

            string payload = HudFormatter.BuildNativeHintPayload(messages, style);
            var matches = Regex.Matches(payload, @"<line-height=0><voffset=([-\d.]+)>");
            var vOffsets = matches.Cast<Match>().Select(m => float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();

            Assert.True(vOffsets.Count >= 4);
            // Every consecutive visual line must have a strictly lower voffset (moving downwards on screen).
            for (int i = 1; i < vOffsets.Count; i++)
            {
                Assert.True(vOffsets[i] < vOffsets[i - 1], $"Expected voffset[{i}] ({vOffsets[i]}) < voffset[{i - 1}] ({vOffsets[i - 1]}).");
            }
        }

        [Fact]
        public void UpdateOptionsDisabled_ClearsActiveHudsAndCancelsTimers()
        {
            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var service = new RoleplayChatService(new HudStyleOptions(), clock, scheduler, directory, hud);

            var p1 = TestPlayerDirectory.ActivePlayer("p1@steam", "P1");
            directory.SetPlayer(p1);
            Assert.True(service.SubmitCommand(p1, RoleplayMessageType.Ooc, "Aktif mesaj").Success);
            Assert.Single(scheduler.Scheduled);

            service.UpdateOptions(new HudStyleOptions { IsEnabled = false });

            Assert.Equal(0, service.ActiveMessageCount);
            Assert.Empty(scheduler.Scheduled);
            Assert.True(hud.ClearAllCount >= 1);
            Assert.False(service.SubmitCommand(p1, RoleplayMessageType.Me, "Devre dışı").Success);
        }

        [Fact]
        public void CooldownAndRangeFilter_WorkWhileStillBlockingSpectatorsInRange()
        {
            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var service = new RoleplayChatService(
                new HudStyleOptions { CommandCooldownSeconds = 2f, MeRange = 10f },
                clock,
                scheduler,
                directory,
                hud);

            var nearActive = new PlayerSnapshot("near@steam", 1, "Near", true, true, false, false, RoleTypeId.ClassD, 0f, 0f, 0f);
            var farActive = new PlayerSnapshot("far@steam", 2, "Far", true, true, false, false, RoleTypeId.ClassD, 50f, 0f, 0f);
            var nearSpectator = new PlayerSnapshot("spec@steam", 3, "Spec", true, false, true, false, RoleTypeId.Spectator, 1f, 0f, 0f);

            directory.SetPlayer(nearActive);
            directory.SetPlayer(farActive);
            directory.SetPlayer(nearSpectator);

            Assert.True(service.SubmitCommand(nearActive, RoleplayMessageType.Me, "Yakın eylem").Success);
            Assert.True(hud.RenderedByUser.ContainsKey("near@steam"));
            Assert.False(hud.RenderedByUser.ContainsKey("far@steam"));
            Assert.False(hud.RenderedByUser.ContainsKey("spec@steam"));

            // Cooldown blocks immediate second message with Turkish remaining-seconds warning
            CommandExecutionResult cooldownBlocked = service.SubmitCommand(nearActive, RoleplayMessageType.Me, "Spam");
            Assert.False(cooldownBlocked.Success);
            Assert.Equal("Bir mesaj daha göndermek için 2 saniye beklemelisin.", cooldownBlocked.FeedbackMessage);

            // Control-only text returns usage message
            clock.AdvanceSeconds(3);
            CommandExecutionResult controlOnly = service.SubmitCommand(nearActive, RoleplayMessageType.Ooc, "\u200B\r\n");
            Assert.False(controlOnly.Success);
            Assert.Equal("Kullanım: .ooc Sunucuya Hoş Geldiniz!", controlOnly.FeedbackMessage);
        }

        [Fact]
        public void RoleplayChatAssembly_HasNoHardReferenceToHintServiceMeowVariants()
        {
            AssemblyName[] refs = typeof(Plugin).Assembly.GetReferencedAssemblies();
            Assert.DoesNotContain(refs, r => r.Name.IndexOf("HintServiceMeow", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        [Fact]
        public void HintServiceMeowBackend_TryCreateRejectsNullAndInvalidAssembliesSafely()
        {
            Assert.False(HintServiceMeowHudBackend.TryCreate(null, out _));
            Assert.False(HintServiceMeowHudBackend.TryCreate(typeof(Plugin).Assembly, out _));
        }
    }
}
