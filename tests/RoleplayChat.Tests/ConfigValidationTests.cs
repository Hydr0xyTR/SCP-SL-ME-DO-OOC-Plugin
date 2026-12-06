using RoleplayChat.Core;
using RoleplayChat.Hud;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class ConfigValidationTests
    {
        [Fact]
        public void DefaultConfig_HasExactRequestedDefaultColorsAndSettings()
        {
            var cfg = new Config();

            Assert.True(cfg.IsEnabled);
            Assert.Equal(5f, cfg.MessageDuration);
            Assert.Equal(3f, cfg.CommandCooldownSeconds);
            Assert.Equal(6, cfg.MaxMessages);
            Assert.Equal(0f, cfg.HudX);
            Assert.Equal(860f, cfg.HudY);
            Assert.Equal(22, cfg.FontSize);
            Assert.Equal(8f, cfg.LineSpacing);
            Assert.Equal(52, cfg.MaxCharsPerLine);
            Assert.Equal("#E9C46A", cfg.PlayerNameColor);
            Assert.Equal("#56B4E9", cfg.MeTagColor);
            Assert.Equal("#B39DDB", cfg.DoTagColor);
            Assert.Equal("#C96B72", cfg.OocTagColor);
            Assert.Equal("#F1F3F5", cfg.MessageColor);
            Assert.True(cfg.EnableMe);
            Assert.True(cfg.EnableDo);
            Assert.True(cfg.EnableOoc);
            Assert.True(cfg.ShowMeMessages);
            Assert.True(cfg.ShowDoMessages);
            Assert.True(cfg.ShowOocMessages);
            Assert.Equal(HudBackendMode.Auto, cfg.HudBackend);
        }

        [Fact]
        public void ToHudStyleOptions_ClampsInvalidNumbersAndFallsBackOnBadHex()
        {
            var cfg = new Config
            {
                MessageDuration = -5f,
                MaxMessages = 0,
                FontSize = 2,
                LineSpacing = -10f,
                MaxMessageLength = 3,
                MaxCharsPerLine = 5,
                PlayerNameColor = "not-a-color",
                MeTagColor = "#12",
                DoTagColor = "9333ea",
                OocTagColor = "",
                MessageColor = "#ffffff"
            };

            HudStyleOptions opts = cfg.ToHudStyleOptions();

            Assert.Equal(0.5f, opts.MessageDurationSeconds);
            Assert.Equal(1, opts.MaxMessages);
            Assert.Equal(8, opts.FontSize);
            Assert.Equal(0f, opts.LineSpacing);
            Assert.Equal(16, opts.MaxMessageLength);
            Assert.Equal(20, opts.MaxCharsPerLine);
            Assert.Equal("#E9C46A", opts.PlayerNameColor);
            Assert.Equal("#56B4E9", opts.MeTagColor);
            Assert.Equal("#9333EA", opts.DoTagColor);
            Assert.Equal("#C96B72", opts.OocTagColor);
            Assert.Equal("#FFFFFF", opts.MessageColor);
        }

        [Fact]
        public void CommandAndVisibilityToggles_ControlExecutionAndRendering()
        {
            var cfg = new Config
            {
                EnableMe = false,
                ShowDoMessages = false
            };

            var clock = new TestClock();
            var scheduler = new TestScheduler();
            var directory = new TestPlayerDirectory();
            var hud = new TestHudSurface();
            var active = TestPlayerDirectory.ActivePlayer("u1@steam", "Oyuncu");
            directory.SetPlayer(active);

            var service = new RoleplayChatService(cfg.ToHudStyleOptions(), clock, scheduler, directory, hud);

            // Disabled .me command fails
            Assert.False(service.SubmitCommand(active, RoleplayMessageType.Me, "Deneme").Success);

            // Hidden .do message succeeds as command but is not rendered to HUD
            Assert.True(service.SubmitCommand(active, RoleplayMessageType.Do, "Gizli durum").Success);
            Assert.Equal(0, service.ActiveMessageCount);
            Assert.False(hud.RenderedByUser.ContainsKey("u1@steam"));

            // Advance past default 3s shared cooldown before next command from same player
            clock.AdvanceSeconds(3.1);

            // Visible .ooc renders normally
            Assert.True(service.SubmitCommand(active, RoleplayMessageType.Ooc, "Görünür mesaj").Success);
            Assert.Single(hud.RenderedByUser["u1@steam"]);
        }
    }
}
