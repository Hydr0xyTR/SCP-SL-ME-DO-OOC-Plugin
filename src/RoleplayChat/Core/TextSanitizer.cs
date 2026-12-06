using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Sanitizes player names and roleplay messages against rich-text injection, control characters,
    /// and oversized lines while preserving Turkish characters and readable punctuation.
    /// </summary>
    public static class TextSanitizer
    {
        public const string DefaultWhiteHex = "#FFFFFF";

        /// <summary>
        /// Sanitizes a message body for safe HUD rendering.
        /// </summary>
        public static string SanitizeMessage(string rawText, int maxLength)
        {
            string cleaned = StripUnsafeMarkupAndControls(rawText);
            if (string.IsNullOrWhiteSpace(cleaned))
                return string.Empty;

            int effectiveLimit = Math.Max(16, maxLength);
            if (cleaned.Length <= effectiveLimit)
                return cleaned;

            int cutLength = Math.Max(1, effectiveLimit - 3);
            int lastSpace = cleaned.LastIndexOf(' ', cutLength);
            if (lastSpace > cutLength / 2)
                cutLength = lastSpace;

            return cleaned.Substring(0, cutLength).TrimEnd() + "...";
        }

        /// <summary>
        /// Sanitizes a player's display name for safe HUD rendering.
        /// </summary>
        public static string SanitizePlayerName(string rawName, int maxLength = 32)
        {
            string cleaned = StripUnsafeMarkupAndControls(rawName);
            if (string.IsNullOrWhiteSpace(cleaned))
                return "Unknown";

            int effectiveLimit = Math.Max(4, maxLength);
            if (cleaned.Length <= effectiveLimit)
                return cleaned;

            return cleaned.Substring(0, effectiveLimit - 3).TrimEnd() + "...";
        }

        /// <summary>
        /// Validates and normalizes a CSS/Unity hex color string (#RGB, #RRGGBB, or #RRGGBBAA).
        /// Returns <paramref name="fallbackHex"/> if invalid.
        /// </summary>
        public static string NormalizeHexColor(string input, string fallbackHex)
        {
            if (string.IsNullOrWhiteSpace(input))
                return fallbackHex;

            string trimmed = input.Trim();
            if (!trimmed.StartsWith("#", StringComparison.Ordinal))
                trimmed = "#" + trimmed;

            string hexDigits = trimmed.Substring(1);
            if (hexDigits.Length != 3 && hexDigits.Length != 6 && hexDigits.Length != 8)
                return fallbackHex;

            for (int i = 0; i < hexDigits.Length; i++)
            {
                char c = hexDigits[i];
                bool isHex = (c >= '0' && c <= '9')
                    || (c >= 'a' && c <= 'f')
                    || (c >= 'A' && c <= 'F');
                if (!isHex)
                    return fallbackHex;
            }

            return "#" + hexDigits.ToUpperInvariant();
        }

        /// <summary>
        /// Wraps plain sanitized text into visual lines that never exceed <paramref name="maxCharsPerLine"/>.
        /// </summary>
        public static IReadOnlyList<string> WordWrap(string text, int maxFirstLineChars, int maxContinuationLineChars)
        {
            var lines = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
                return lines;

            int firstLimit = Math.Max(12, maxFirstLineChars);
            int contLimit = Math.Max(12, maxContinuationLineChars);

            string remaining = text.Trim();
            bool isFirstLine = true;

            while (remaining.Length > 0)
            {
                int limit = isFirstLine ? firstLimit : contLimit;
                if (remaining.Length <= limit)
                {
                    lines.Add(remaining);
                    break;
                }

                int splitIndex = remaining.LastIndexOf(' ', limit);
                if (splitIndex <= 0)
                {
                    // Word itself exceeds line limit; split cleanly at limit boundary.
                    lines.Add(remaining.Substring(0, limit));
                    remaining = remaining.Substring(limit).TrimStart();
                }
                else
                {
                    lines.Add(remaining.Substring(0, splitIndex).TrimEnd());
                    remaining = remaining.Substring(splitIndex + 1).TrimStart();
                }

                isFirstLine = false;
            }

            return lines;
        }

        private static string StripUnsafeMarkupAndControls(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var sb = new StringBuilder(raw.Length);
            bool previousWasSpace = false;

            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];

                if (c == '\r' || c == '\n' || c == '\t')
                {
                    if (!previousWasSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        previousWasSpace = true;
                    }
                    continue;
                }

                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (category == UnicodeCategory.Control ||
                    category == UnicodeCategory.Format ||
                    category == UnicodeCategory.Surrogate ||
                    category == UnicodeCategory.PrivateUse)
                {
                    continue;
                }

                // Neutralize Unity TextMeshPro rich-text tags and format braces so user text cannot inject HUD tags.
                switch (c)
                {
                    case '<':
                        sb.Append('\u2039'); // ‹
                        previousWasSpace = false;
                        break;
                    case '>':
                        sb.Append('\u203A'); // ›
                        previousWasSpace = false;
                        break;
                    case '{':
                        sb.Append('(');
                        previousWasSpace = false;
                        break;
                    case '}':
                        sb.Append(')');
                        previousWasSpace = false;
                        break;
                    case ' ':
                        if (!previousWasSpace && sb.Length > 0)
                        {
                            sb.Append(' ');
                            previousWasSpace = true;
                        }
                        break;
                    default:
                        sb.Append(c);
                        previousWasSpace = false;
                        break;
                }
            }

            return sb.ToString().Trim();
        }
    }
}
