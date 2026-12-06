using System.Globalization;
using System.Threading;
using RoleplayChat.Core;
using Xunit;

namespace RoleplayChat.Tests
{
    public sealed class TextSanitizerTests
    {
        [Fact]
        public void SanitizeMessage_PreservesTurkishCharacters()
        {
            const string input = "Kapıya yumruk atar ve ağır eşyaları çeker: ĞÜŞİÖÇ ğüşıöç!";
            string result = TextSanitizer.SanitizeMessage(input, 160);
            Assert.Equal(input, result);
        }

        [Fact]
        public void SanitizeMessage_NeutralizesRichTextTagsAndBraces()
        {
            const string input = "<size=999><voffset=500><b>HACK</b></voffset></size>{0} normal";
            string result = TextSanitizer.SanitizeMessage(input, 160);

            Assert.DoesNotContain("<", result);
            Assert.DoesNotContain(">", result);
            Assert.DoesNotContain("{", result);
            Assert.DoesNotContain("}", result);
            Assert.Contains("‹size=999›", result);
            Assert.Contains("(0)", result);
            Assert.Contains("normal", result);
        }

        [Fact]
        public void SanitizeMessage_StripsControlCharactersAndNewlines()
        {
            string input = "Satır1\r\nSatır2\tTest\u200B\u0007";
            string result = TextSanitizer.SanitizeMessage(input, 160);
            Assert.Equal("Satır1 Satır2 Test", result);
        }

        [Fact]
        public void SanitizeMessage_TruncatesLongTextCleanly()
        {
            string input = new string('a', 40) + " " + new string('b', 40) + " " + new string('c', 40);
            string result = TextSanitizer.SanitizeMessage(input, 50);

            Assert.True(result.Length <= 50);
            Assert.EndsWith("...", result);
        }

        [Fact]
        public void NormalizeHexColor_IsCultureSafeUnderTurkishLocale()
        {
            CultureInfo original = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("tr-TR");
                Assert.Equal("#3B82F6", TextSanitizer.NormalizeHexColor("3b82f6", "#FFFFFF"));
                Assert.Equal("#ABCDEF", TextSanitizer.NormalizeHexColor("#abcdef", "#FFFFFF"));
                Assert.Equal("#FFFFFF", TextSanitizer.NormalizeHexColor("invalid", "#FFFFFF"));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = original;
            }
        }

        [Fact]
        public void WordWrap_BreaksLongTextWithoutExceedingLineLimits()
        {
            const string longSentence = "Bu çok uzun bir rol yapma mesajıdır ve HUD düzenini bozmadan alt satırlara düzgün biçimde bölünmelidir.";
            var lines = TextSanitizer.WordWrap(longSentence, 35, 40);

            Assert.True(lines.Count >= 3);
            Assert.True(lines[0].Length <= 35);
            for (int i = 1; i < lines.Count; i++)
            {
                Assert.True(lines[i].Length <= 40);
            }
        }
    }
}
