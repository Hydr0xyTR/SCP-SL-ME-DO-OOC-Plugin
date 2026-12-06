using System;
using System.Collections.Generic;
using RoleplayChat.Core;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class HudFormatterTests
    {
        [Fact]
        public void BuildVisualLines_UsesDistinctColorsForNameTagAndMessage()
        {
            var style = new HudStyleOptions();
            var now = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var messages = new List<RoleplayMessage>
            {
                new RoleplayMessage(1, "u1", "Oyuncu1", RoleplayMessageType.Me, "Kapıya yumruk atar.", now, now.AddSeconds(8), new[] { "u1" }),
                new RoleplayMessage(2, "u2", "Oyuncu2", RoleplayMessageType.Do, "Kapı sağlam görünüyor.", now.AddSeconds(1), now.AddSeconds(9), new[] { "u1" }),
                new RoleplayMessage(3, "u3", "Oyuncu3", RoleplayMessageType.Ooc, "Sunucuya hoş geldiniz!", now.AddSeconds(2), now.AddSeconds(10), new[] { "u1" })
            };

            IReadOnlyList<string> lines = HudFormatter.BuildVisualLines(messages, style);

            Assert.Equal(3, lines.Count);
            Assert.Equal("<color=#E9C46A>Oyuncu1</color>  <b><color=#56B4E9>ME</color></b>  <color=#F1F3F5>Kapıya yumruk atar.</color>", lines[0]);
            Assert.Equal("<color=#E9C46A>Oyuncu2</color>  <b><color=#B39DDB>DO</color></b>  <color=#F1F3F5>Kapı sağlam görünüyor.</color>", lines[1]);
            Assert.Equal("<color=#E9C46A>Oyuncu3</color>  <b><color=#C96B72>OOC</color></b>  <color=#F1F3F5>Sunucuya hoş geldiniz!</color>", lines[2]);
        }

        [Fact]
        public void BuildNativeHintPayload_OrdersOldestTopToNewestBottomWithDistinctVerticalOffsets()
        {
            var style = new HudStyleOptions { HudX = -100f, HudY = 860f, FontSize = 18, LineSpacing = 6f };
            var now = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var messages = new List<RoleplayMessage>
            {
                new RoleplayMessage(1, "u1", "Eski", RoleplayMessageType.Me, "Eski mesaj", now, now.AddSeconds(8), new[] { "u1" }),
                new RoleplayMessage(2, "u2", "Yeni", RoleplayMessageType.Ooc, "Yeni mesaj", now.AddSeconds(1), now.AddSeconds(9), new[] { "u1" })
            };

            string payload = HudFormatter.BuildNativeHintPayload(messages, style);

            Assert.Contains("<align=left>", payload);
            Assert.Contains("<pos=-100>", payload);

            int olderIdx = payload.IndexOf("Eski mesaj", StringComparison.Ordinal);
            int newerIdx = payload.IndexOf("Yeni mesaj", StringComparison.Ordinal);
            Assert.True(olderIdx >= 0 && newerIdx > olderIdx);

            // Older message must have higher voffset (closer to top) than newer bottom-anchored message (-160).
            Assert.Contains("<voffset=-160>", payload);
            Assert.DoesNotContain("<voffset=-160><color=#E9C46A>Eski", payload);
        }

        [Fact]
        public void BuildHintServiceMeowText_WrapsLongMessagesIntoBalancedColorClosedLines()
        {
            var style = new HudStyleOptions { MaxCharsPerLine = 45, BoldTags = false };
            var now = DateTime.UtcNow;
            var msg = new RoleplayMessage(
                1,
                "u1",
                "Ahmet",
                RoleplayMessageType.Me,
                "Hızlı adımlarla kapının önüne gelir ve kilit mekanizmasını dikkatlice kontrol eder.",
                now,
                now.AddSeconds(8),
                new[] { "u1" });

            string rendered = HudFormatter.BuildHintServiceMeowText(new[] { msg }, style);
            string[] lines = rendered.Split('\n');

            Assert.True(lines.Length >= 2);
            foreach (string line in lines)
            {
                Assert.Contains("<color=#F1F3F5>", line);
                Assert.EndsWith("</color>", line);
            }
        }

        [Fact]
        public void BuildPositionedSlots_AssignsStrictlyDistinctYCoordinatesAcrossTypesAndWrappedLines()
        {
            var style = new HudStyleOptions();
            var now = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
            var messages = new List<RoleplayMessage>
            {
                new RoleplayMessage(1, "u1", "Ahmet", RoleplayMessageType.Do, "Selam", now, now.AddSeconds(5), new[] { "u1" }),
                new RoleplayMessage(2, "u1", "Ahmet", RoleplayMessageType.Me, "Hızlı adımlarla kapının önüne gelir ve kilit mekanizmasını dikkatlice kontrol eder.", now.AddSeconds(3), now.AddSeconds(8), new[] { "u1" }),
                new RoleplayMessage(3, "u2", "Mehmet", RoleplayMessageType.Ooc, "Merhaba!", now.AddSeconds(4), now.AddSeconds(9), new[] { "u1" })
            };

            int expectedStep = HudFormatter.ComputeLineStep(style);
            Assert.Equal(35, expectedStep);
            Assert.Equal(13f, HudFormatter.ComputeHintServiceMeowLineHeight(style));

            IReadOnlyList<HudLineSlot> slots = HudFormatter.BuildPositionedSlots(messages, style);
            Assert.True(slots.Count >= 4);

            // Newest line must sit at bottom HudY (860), and each preceding line must have a unique smaller Y.
            Assert.Equal(860, slots[slots.Count - 1].YCoordinate);
            var seenY = new HashSet<int>();
            for (int i = 0; i < slots.Count; i++)
            {
                Assert.Equal(i, slots[i].LineIndex);
                Assert.True(seenY.Add(slots[i].YCoordinate), "Two HUD lines cannot share a Y coordinate.");
                if (i > 0)
                {
                    Assert.Equal(expectedStep, slots[i].YCoordinate - slots[i - 1].YCoordinate);
                }
            }

            Assert.Contains("<b><color=#B39DDB>DO</color></b>", slots[0].RichText);
            Assert.Contains("<b><color=#56B4E9>ME</color></b>", slots[1].RichText);
            Assert.Contains("<b><color=#C96B72>OOC</color></b>", slots[slots.Count - 1].RichText);

            string centralContent = HudFormatter.BuildCentralHudContent(messages, style);
            string[] centralLines = centralContent.Split('\n');
            Assert.Equal(slots.Count, centralLines.Length);
            Assert.Contains("<b><color=#B39DDB>DO</color></b>", centralLines[0]);
            Assert.Contains("<b><color=#56B4E9>ME</color></b>", centralLines[1]);
            Assert.Contains("<b><color=#C96B72>OOC</color></b>", centralLines[centralLines.Length - 1]);
        }
    }
}
