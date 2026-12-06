using System;
using System.Collections.Generic;

namespace RoleplayChat.Core
{
    /// <summary>
    /// Represents a single active roleplay HUD message with an independent expiration lifetime
    /// and a frozen set of eligible non-spectator recipients.
    /// </summary>
    public sealed class RoleplayMessage
    {
        public RoleplayMessage(
            long sequenceId,
            string senderUserId,
            string senderDisplayName,
            RoleplayMessageType type,
            string sanitizedText,
            DateTime createdAtUtc,
            DateTime expiresAtUtc,
            IEnumerable<string> eligibleRecipientUserIds)
        {
            SequenceId = sequenceId;
            SenderUserId = senderUserId ?? string.Empty;
            SenderDisplayName = senderDisplayName ?? "Unknown";
            Type = type;
            SanitizedText = sanitizedText ?? string.Empty;
            CreatedAtUtc = createdAtUtc;
            ExpiresAtUtc = expiresAtUtc;
            EligibleRecipientUserIds = new HashSet<string>(
                eligibleRecipientUserIds ?? Array.Empty<string>(),
                StringComparer.Ordinal);
        }

        public long SequenceId { get; }
        public string SenderUserId { get; }
        public string SenderDisplayName { get; }
        public RoleplayMessageType Type { get; }
        public string SanitizedText { get; }
        public DateTime CreatedAtUtc { get; }
        public DateTime ExpiresAtUtc { get; }
        public HashSet<string> EligibleRecipientUserIds { get; }
    }
}
