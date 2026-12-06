namespace RoleplayChat.Core
{
    /// <summary>
    /// Normalized styling, layout, and rule options for the Roleplay Chat system.
    /// </summary>
    public sealed class HudStyleOptions
    {
        public const string DefaultPlayerNameColor = "#E9C46A";
        public const string DefaultMeTagColor = "#56B4E9";
        public const string DefaultDoTagColor = "#B39DDB";
        public const string DefaultOocTagColor = "#C96B72";
        public const string DefaultMessageColor = "#F1F3F5";

        public bool IsEnabled { get; set; } = true;
        public float MessageDurationSeconds { get; set; } = 5f;
        public int MaxMessages { get; set; } = 6;
        public float HudX { get; set; } = 0f;
        public float HudY { get; set; } = 860f;
        public int FontSize { get; set; } = 22;
        public float LineSpacing { get; set; } = 8f;
        public int MaxMessageLength { get; set; } = 160;
        public int MaxCharsPerLine { get; set; } = 52;

        public string PlayerNameColor { get; set; } = DefaultPlayerNameColor;
        public string MeTagColor { get; set; } = DefaultMeTagColor;
        public string DoTagColor { get; set; } = DefaultDoTagColor;
        public string OocTagColor { get; set; } = DefaultOocTagColor;
        public string MessageColor { get; set; } = DefaultMessageColor;
        public bool BoldTags { get; set; } = true;

        public bool EnableMe { get; set; } = true;
        public bool EnableDo { get; set; } = true;
        public bool EnableOoc { get; set; } = true;

        public bool ShowMeMessages { get; set; } = true;
        public bool ShowDoMessages { get; set; } = true;
        public bool ShowOocMessages { get; set; } = true;

        public bool ClearPlayerMessagesOnSpectator { get; set; } = true;
        public float MeRange { get; set; } = 0f;
        public float DoRange { get; set; } = 0f;
        public float OocRange { get; set; } = 0f;
        public float CommandCooldownSeconds { get; set; } = 3f;

        public bool IsCommandEnabled(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return EnableMe;
                case RoleplayMessageType.Do:
                    return EnableDo;
                case RoleplayMessageType.Ooc:
                    return EnableOoc;
                default:
                    return false;
            }
        }

        public bool IsMessageVisible(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return ShowMeMessages;
                case RoleplayMessageType.Do:
                    return ShowDoMessages;
                case RoleplayMessageType.Ooc:
                    return ShowOocMessages;
                default:
                    return false;
            }
        }

        public float GetRange(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return MeRange;
                case RoleplayMessageType.Do:
                    return DoRange;
                case RoleplayMessageType.Ooc:
                    return OocRange;
                default:
                    return 0f;
            }
        }

        public string GetTagColor(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return MeTagColor;
                case RoleplayMessageType.Do:
                    return DoTagColor;
                case RoleplayMessageType.Ooc:
                    return OocTagColor;
                default:
                    return DefaultMessageColor;
            }
        }

        public static string GetTagLabel(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return "ME";
                case RoleplayMessageType.Do:
                    return "DO";
                case RoleplayMessageType.Ooc:
                    return "OOC";
                default:
                    return "RP";
            }
        }

        public static string GetUsageMessage(RoleplayMessageType type)
        {
            switch (type)
            {
                case RoleplayMessageType.Me:
                    return "Kullanım: .me Kapıya Yumruk Atar.";
                case RoleplayMessageType.Do:
                    return "Kullanım: .do Kapı Sağlam Görünüyor.";
                case RoleplayMessageType.Ooc:
                    return "Kullanım: .ooc Sunucuya Hoş Geldiniz!";
                default:
                    return "Kullanım: .me Mesaj";
            }
        }
    }
}
