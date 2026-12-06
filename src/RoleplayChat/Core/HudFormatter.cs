using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Represents a single positioned HUD line with its exact screen coordinates.
    /// </summary>
    public sealed class HudLineSlot
    {
        public HudLineSlot(int lineIndex, int yCoordinate, string richText)
        {
            LineIndex = lineIndex;
            YCoordinate = yCoordinate;
            RichText = richText ?? string.Empty;
        }

        public int LineIndex { get; }
        public int YCoordinate { get; }
        public string RichText { get; }
    }

    /// <summary>
    /// Builds non-overlapping, color-isolated rich-text HUD payloads from ordered roleplay messages.
    /// Oldest messages appear at the top; newest messages appear at the bottom.
    /// </summary>
    public static class HudFormatter
    {
        private const float NativeCanvasBaselineY = 700f;

        /// <summary>
        /// Computes a guaranteed integer vertical step per visual line so consecutive lines
        /// never overlap in SCP:SL TextMeshPro and fractional decimals never trigger culture bugs.
        /// </summary>
        public static int ComputeLineStep(HudStyleOptions style)
        {
            if (style == null)
                return 35;

            int fontSize = Math.Max(8, style.FontSize);
            float spacing = Math.Max(0f, style.LineSpacing);
            return Math.Max(14, (int)Math.Ceiling((fontSize * 1.2f) + spacing));
        }

        /// <summary>
        /// Computes the HintServiceMeow <c>LineHeight</c> needed on a single centralized multi-line
        /// Hint so consecutive lines maintain the exact vertical pitch of <see cref="ComputeLineStep"/>.
        /// </summary>
        public static float ComputeHintServiceMeowLineHeight(HudStyleOptions style)
        {
            int fontSize = style != null ? Math.Max(8, style.FontSize) : 22;
            int lineStep = ComputeLineStep(style);
            return Math.Max(6f, lineStep - fontSize);
        }

        /// <summary>
        /// Builds all visual lines across all visible messages in top-to-bottom order
        /// (oldest message first, newest message last).
        /// </summary>
        public static IReadOnlyList<string> BuildVisualLines(
            IReadOnlyList<RoleplayMessage> orderedMessages,
            HudStyleOptions style)
        {
            var visualLines = new List<string>();
            if (orderedMessages == null || orderedMessages.Count == 0 || style == null)
                return visualLines;

            string nameColor = TextSanitizer.NormalizeHexColor(style.PlayerNameColor, HudStyleOptions.DefaultPlayerNameColor);
            string textColor = TextSanitizer.NormalizeHexColor(style.MessageColor, HudStyleOptions.DefaultMessageColor);
            int maxCharsPerLine = Math.Max(20, style.MaxCharsPerLine);

            for (int i = 0; i < orderedMessages.Count; i++)
            {
                RoleplayMessage message = orderedMessages[i];
                if (message == null || string.IsNullOrWhiteSpace(message.SanitizedText))
                    continue;

                string tagLabel = HudStyleOptions.GetTagLabel(message.Type);
                string tagColor = TextSanitizer.NormalizeHexColor(
                    style.GetTagColor(message.Type),
                    HudStyleOptions.DefaultMessageColor);

                string safeName = TextSanitizer.SanitizePlayerName(message.SenderDisplayName);
                int prefixPlainLength = safeName.Length + 2 + tagLabel.Length + 2;
                int firstLineTextBudget = Math.Max(20, maxCharsPerLine - prefixPlainLength);
                int continuationBudget = Math.Max(20, maxCharsPerLine - 4);

                IReadOnlyList<string> wrappedSegments = TextSanitizer.WordWrap(
                    message.SanitizedText,
                    firstLineTextBudget,
                    continuationBudget);

                if (wrappedSegments.Count == 0)
                    continue;

                string formattedTag = style.BoldTags
                    ? $"<b><color={tagColor}>{tagLabel}</color></b>"
                    : $"<color={tagColor}>{tagLabel}</color>";

                string firstLine = string.Format(
                    CultureInfo.InvariantCulture,
                    "<color={0}>{1}</color>  {2}  <color={3}>{4}</color>",
                    nameColor,
                    safeName,
                    formattedTag,
                    textColor,
                    wrappedSegments[0]);

                visualLines.Add(firstLine);

                for (int lineIdx = 1; lineIdx < wrappedSegments.Count; lineIdx++)
                {
                    visualLines.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "    <color={0}>{1}</color>",
                        textColor,
                        wrappedSegments[lineIdx]));
                }
            }

            return visualLines;
        }

        /// <summary>
        /// Assigns each visual line a strictly distinct integer Y coordinate anchored at <see cref="HudStyleOptions.HudY"/>
        /// (oldest at top with lowest Y, newest at bottom at HudY).
        /// </summary>
        public static IReadOnlyList<HudLineSlot> BuildPositionedSlots(
            IReadOnlyList<RoleplayMessage> orderedMessages,
            HudStyleOptions style)
        {
            IReadOnlyList<string> lines = BuildVisualLines(orderedMessages, style);
            if (lines.Count == 0 || style == null)
                return Array.Empty<HudLineSlot>();

            int bottomY = (int)Math.Round(style.HudY);
            int lineStep = ComputeLineStep(style);
            var slots = new List<HudLineSlot>(lines.Count);

            for (int i = 0; i < lines.Count; i++)
            {
                int linesFromBottom = lines.Count - 1 - i;
                int y = bottomY - (linesFromBottom * lineStep);
                slots.Add(new HudLineSlot(i, y, lines[i]));
            }

            return slots;
        }

        /// <summary>
        /// Combines all active visible messages for a player into a single centralized multi-line
        /// rich-text HUD content block separated by real newlines (oldest at top, newest at bottom).
        /// </summary>
        public static string BuildCentralHudContent(
            IReadOnlyList<RoleplayMessage> orderedMessages,
            HudStyleOptions style)
        {
            IReadOnlyList<string> lines = BuildVisualLines(orderedMessages, style);
            return lines.Count == 0 ? string.Empty : string.Join("\n", lines);
        }

        /// <summary>
        /// Builds the HintServiceMeow text content for a player's single centralized multi-line HUD hint.
        /// </summary>
        public static string BuildHintServiceMeowText(
            IReadOnlyList<RoleplayMessage> orderedMessages,
            HudStyleOptions style)
        {
            return BuildCentralHudContent(orderedMessages, style);
        }

        /// <summary>
        /// Builds a standalone TextMeshPro rich-text hint payload for vanilla EXILED Player.ShowHint
        /// when HintServiceMeow is not installed.
        /// </summary>
        public static string BuildNativeHintPayload(
            IReadOnlyList<RoleplayMessage> orderedMessages,
            HudStyleOptions style)
        {
            IReadOnlyList<HudLineSlot> slots = BuildPositionedSlots(orderedMessages, style);
            if (slots.Count == 0 || style == null)
                return string.Empty;

            var sb = new StringBuilder(slots.Count * 128);

            // Invisible edge anchors keep TextMeshPro's vertical origin consistent across messages.
            sb.Append("<line-height=0><voffset=9999><color=#00000000>.</color></voffset>\n");
            sb.AppendFormat(CultureInfo.InvariantCulture, "<size={0}><align=left>", Math.Max(8, style.FontSize));

            for (int i = 0; i < slots.Count; i++)
            {
                HudLineSlot slot = slots[i];
                float vOffset = NativeCanvasBaselineY - slot.YCoordinate;

                if (Math.Abs(style.HudX) > 0.05f)
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "<pos={0:0.#}>", style.HudX);
                }

                sb.Append("<line-height=0>");
                sb.AppendFormat(CultureInfo.InvariantCulture, "<voffset={0:0.#}>{1}</voffset>\n", vOffset, slot.RichText);
            }

            sb.Append("</align></size>\n");
            sb.Append("<line-height=0><voffset=-9999><color=#00000000>.</color></voffset>");
            return sb.ToString();
        }
    }
}
