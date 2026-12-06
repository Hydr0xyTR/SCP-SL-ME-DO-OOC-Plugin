using System.ComponentModel;
using Exiled.API.Interfaces;
using RoleplayChat.Core;
using RoleplayChat.Hud;

namespace RoleplayChat
{
    /// <summary>
    /// Configuration options for the Roleplay Chat plugin.
    /// All descriptions are written in English for server administrators.
    /// </summary>
    public sealed class Config : IConfig
    {
        [Description("Whether the Roleplay Chat plugin is enabled.")]
        public bool IsEnabled { get; set; } = true;

        [Description("Whether verbose debug logging is enabled.")]
        public bool Debug { get; set; } = false;

        [Description("Duration (in seconds) that each roleplay message stays visible on the HUD (default: 5).")]
        public float MessageDuration { get; set; } = 5f;

        [Description("Maximum number of concurrent roleplay messages displayed on the HUD (oldest at top, newest at bottom).")]
        public int MaxMessages { get; set; } = 6;

        [Description("Horizontal coordinate offset for the bottom-left HUD. Negative values move further toward the left edge.")]
        public float HudX { get; set; } = 0f;

        [Description("Vertical coordinate anchor (bottom-most line) for the HUD. Higher values move closer to the bottom edge.")]
        public float HudY { get; set; } = 860f;

        [Description("Font size of roleplay messages displayed on the HUD (default: 22).")]
        public int FontSize { get; set; } = 22;

        [Description("Extra vertical spacing between lines in the roleplay HUD (default: 8).")]
        public float LineSpacing { get; set; } = 8f;

        [Description("Maximum character length allowed per message before truncation.")]
        public int MaxMessageLength { get; set; } = 160;

        [Description("Maximum characters per visual HUD line before wrapping to a new line to avoid overlap.")]
        public int MaxCharsPerLine { get; set; } = 52;

        [Description("Hex color code for the player name in HUD messages (default: #E9C46A gold).")]
        public string PlayerNameColor { get; set; } = HudStyleOptions.DefaultPlayerNameColor;

        [Description("Hex color code for the ME tag (default: #56B4E9 light blue).")]
        public string MeTagColor { get; set; } = HudStyleOptions.DefaultMeTagColor;

        [Description("Hex color code for the DO tag (default: #B39DDB lavender purple).")]
        public string DoTagColor { get; set; } = HudStyleOptions.DefaultDoTagColor;

        [Description("Hex color code for the OOC tag (default: #C96B72 muted red).")]
        public string OocTagColor { get; set; } = HudStyleOptions.DefaultOocTagColor;

        [Description("Hex color code for the roleplay message text (default: #F1F3F5 off-white).")]
        public string MessageColor { get; set; } = HudStyleOptions.DefaultMessageColor;

        [Description("Whether the ME, DO, and OOC tags should be rendered in bold.")]
        public bool BoldTags { get; set; } = true;

        [Description("Enable or disable the .me command.")]
        public bool EnableMe { get; set; } = true;

        [Description("Enable or disable the .do command.")]
        public bool EnableDo { get; set; } = true;

        [Description("Enable or disable the .ooc command.")]
        public bool EnableOoc { get; set; } = true;

        [Description("Whether ME messages are visible on the HUD.")]
        public bool ShowMeMessages { get; set; } = true;

        [Description("Whether DO messages are visible on the HUD.")]
        public bool ShowDoMessages { get; set; } = true;

        [Description("Whether OOC messages are visible on the HUD.")]
        public bool ShowOocMessages { get; set; } = true;

        [Description("Remove a player's previously sent HUD messages when they become a Spectator mid-round (their own HUD is always cleared immediately).")]
        public bool ClearPlayerMessagesOnSpectator { get; set; } = true;

        [Description("Maximum radius in meters for .me messages (0 = server-wide to all active non-spectator players).")]
        public float MeRange { get; set; } = 0f;

        [Description("Maximum radius in meters for .do messages (0 = server-wide to all active non-spectator players).")]
        public float DoRange { get; set; } = 0f;

        [Description("Maximum radius in meters for .ooc messages (0 = server-wide to all active non-spectator players).")]
        public float OocRange { get; set; } = 0f;

        [Description("Shared cooldown in seconds across .me, .do, and .ooc commands per player (0 = disabled, default: 3).")]
        public float CommandCooldownSeconds { get; set; } = 3f;

        [Description("HUD rendering backend: Auto (uses HintServiceMeow when installed, otherwise NativeHint), HintServiceMeow, or NativeHint.")]
        public HudBackendMode HudBackend { get; set; } = HudBackendMode.Auto;

        /// <summary>
        /// Converts and validates user configuration values into normalized runtime style options.
        /// </summary>
        public HudStyleOptions ToHudStyleOptions()
        {
            return new HudStyleOptions
            {
                IsEnabled = IsEnabled,
                MessageDurationSeconds = MessageDuration < 0.5f ? 0.5f : MessageDuration,
                MaxMessages = MaxMessages < 1 ? 1 : MaxMessages,
                HudX = HudX,
                HudY = HudY,
                FontSize = FontSize < 8 ? 8 : FontSize,
                LineSpacing = LineSpacing < 0f ? 0f : LineSpacing,
                MaxMessageLength = MaxMessageLength < 16 ? 16 : MaxMessageLength,
                MaxCharsPerLine = MaxCharsPerLine < 20 ? 20 : MaxCharsPerLine,
                PlayerNameColor = TextSanitizer.NormalizeHexColor(PlayerNameColor, HudStyleOptions.DefaultPlayerNameColor),
                MeTagColor = TextSanitizer.NormalizeHexColor(MeTagColor, HudStyleOptions.DefaultMeTagColor),
                DoTagColor = TextSanitizer.NormalizeHexColor(DoTagColor, HudStyleOptions.DefaultDoTagColor),
                OocTagColor = TextSanitizer.NormalizeHexColor(OocTagColor, HudStyleOptions.DefaultOocTagColor),
                MessageColor = TextSanitizer.NormalizeHexColor(MessageColor, HudStyleOptions.DefaultMessageColor),
                BoldTags = BoldTags,
                EnableMe = EnableMe,
                EnableDo = EnableDo,
                EnableOoc = EnableOoc,
                ShowMeMessages = ShowMeMessages,
                ShowDoMessages = ShowDoMessages,
                ShowOocMessages = ShowOocMessages,
                ClearPlayerMessagesOnSpectator = ClearPlayerMessagesOnSpectator,
                MeRange = MeRange < 0f ? 0f : MeRange,
                DoRange = DoRange < 0f ? 0f : DoRange,
                OocRange = OocRange < 0f ? 0f : OocRange,
                CommandCooldownSeconds = CommandCooldownSeconds < 0f ? 0f : CommandCooldownSeconds
            };
        }
    }
}
